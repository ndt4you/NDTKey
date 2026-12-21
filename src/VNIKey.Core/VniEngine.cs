using System.Text;

namespace VNIKey.Core;

/// <summary>
/// Kết quả xử lý một phím: nếu <see cref="Handled"/> là true thì chặn phím gốc,
/// gửi <see cref="Backspaces"/> lần Backspace rồi gõ chuỗi <see cref="Insert"/>.
/// </summary>
public readonly record struct KeyResult(bool Handled, int Backspaces, string Insert)
{
    public static readonly KeyResult PassThrough = new(false, 0, "");
}

/// <summary>
/// Bộ máy chuyển đổi kiểu gõ VNI ra Unicode dựng sẵn, đặt dấu thanh theo kiểu cũ (hòa, thúy).
/// Không phụ thuộc Windows nên kiểm thử được trên mọi nền tảng.
/// </summary>
public sealed class VniEngine
{
    private enum Mark { None, Circumflex, Breve, Horn, Stroke }

    private sealed class Letter
    {
        public char Base;      // chữ thường không dấu: a..z
        public bool Upper;
        public Mark Mark;
        public bool Raw;       // ký tự gõ nguyên văn (chữ số sau khi hoàn tác)
        public Letter Clone() => (Letter)MemberwiseClone();
    }

    // Thứ tự thanh: 0 không dấu, 1 sắc, 2 huyền, 3 hỏi, 4 ngã, 5 nặng
    private static readonly Dictionary<string, string> ToneTable = new()
    {
        ["a"] = "aáàảãạ", ["ă"] = "ăắằẳẵặ", ["â"] = "âấầẩẫậ",
        ["e"] = "eéèẻẽẹ", ["ê"] = "êếềểễệ",
        ["i"] = "iíìỉĩị",
        ["o"] = "oóòỏõọ", ["ô"] = "ôốồổỗộ", ["ơ"] = "ơớờởỡợ",
        ["u"] = "uúùủũụ", ["ư"] = "ưứừửữự",
        ["y"] = "yýỳỷỹỵ",
    };

    private static readonly HashSet<string> ValidInitials = new()
    {
        "", "b", "c", "ch", "d", "g", "gh", "gi", "h", "k", "kh", "l", "m", "n", "ng", "ngh",
        "nh", "p", "ph", "qu", "r", "s", "t", "th", "tr", "v", "x",
    };

    private static readonly HashSet<string> ValidFinals = new()
    {
        "", "c", "ch", "m", "n", "ng", "nh", "p", "t",
    };

    private readonly List<Letter> _letters = new();
    private int _tone;          // 0..5
    private int _toneIndex = -1; // vị trí chữ mang dấu thanh lần gần nhất
    private bool _frozen;       // đã hoàn tác: các phím số sau đó gõ nguyên văn

    /// <summary>Chuỗi đang hiển thị cho từ hiện tại.</summary>
    public string Current => Render();

    /// <summary>Bắt đầu từ mới (khi gõ dấu cách, Enter, di chuyển con trỏ, nhấn chuột...).</summary>
    public void Reset()
    {
        _letters.Clear();
        _tone = 0;
        _toneIndex = -1;
        _frozen = false;
    }

    /// <summary>Người dùng nhấn Backspace: bỏ ký tự cuối khỏi bộ đệm (phím vẫn được gửi đi).</summary>
    public void Backspace()
    {
        if (_letters.Count == 0) return;
        string before = Render();
        // Nếu ký tự cuối đang mang dấu thanh thì xóa cả thanh
        if (_toneIndex == _letters.Count - 1) { _tone = 0; _toneIndex = -1; }
        _letters.RemoveAt(_letters.Count - 1);
        if (_letters.Count == 0) { Reset(); return; }
        if (!_letters.Any(l => l.Raw)) _frozen = false;
        // Bộ đệm phải khớp với màn hình (mất đúng một ký tự cuối). Nếu không khớp thì bắt đầu lại.
        string after = Render();
        if (after.Length != before.Length - 1 || !before.StartsWith(after, StringComparison.Ordinal))
            Reset();
    }

    /// <summary>Xử lý một ký tự gõ vào (chữ cái a-z/A-Z hoặc chữ số 0-9).</summary>
    public KeyResult Process(char c)
    {
        string before = Render();

        if (char.IsAsciiLetter(c))
        {
            // Chữ cái gõ ngay sau chữ số (ví dụ "10d9" -> "10đ", "5kg"): bắt đầu từ mới tại chữ cái này
            if (_letters.Count > 0 && _letters[^1].Raw)
            {
                before = "";
                Reset();
            }
            _letters.Add(new Letter { Base = char.ToLowerInvariant(c), Upper = char.IsUpper(c) });
        }
        else if (char.IsAsciiDigit(c))
        {
            if (_frozen || !ApplyDigit(c))
            {
                _letters.Add(new Letter { Base = c, Raw = true });
            }
        }
        else
        {
            Reset();
            return KeyResult.PassThrough;
        }

        UpdateTonePosition();
        string after = Render();
        return Diff(before, after, c);
    }

    private static KeyResult Diff(string before, string after, char typed)
    {
        int p = 0;
        while (p < before.Length && p < after.Length && before[p] == after[p]) p++;
        int bs = before.Length - p;
        string ins = after.Substring(p);
        if (bs == 0 && ins.Length == 1 && ins[0] == typed) return KeyResult.PassThrough;
        return new KeyResult(true, bs, ins);
    }

    // ---------------- Phân tích âm tiết ----------------

    private static bool IsVowel(char b) => b is 'a' or 'e' or 'i' or 'o' or 'u' or 'y';

    /// <summary>Tách từ thành phụ âm đầu, nguyên âm, phụ âm cuối. Trả về false nếu không phải âm tiết tiếng Việt.</summary>
    private bool Parse(out int vStart, out int vEnd)
    {
        vStart = vEnd = 0;
        int n = _letters.Count;
        if (_letters.Any(l => l.Raw)) return false;

        int i = 0;
        while (i < n && !IsVowel(_letters[i].Base)) i++;
        // "qu": u thuộc phụ âm đầu; "gi" + nguyên âm: i thuộc phụ âm đầu
        if (i == 1 && _letters[0].Base == 'q' && i < n && _letters[i].Base == 'u') i++;
        else if (i == 1 && _letters[0].Base == 'g' && i + 1 < n && _letters[i].Base == 'i' && IsVowel(_letters[i + 1].Base)) i++;

        string initial = BaseString(0, i);
        if (!ValidInitials.Contains(initial)) return false;

        int j = i;
        while (j < n && IsVowel(_letters[j].Base)) j++;
        if (j - i > 3) return false;

        string final = BaseString(j, n);
        if (!ValidFinals.Contains(final)) return false;
        if (j == i && final.Length > 0) return false;

        vStart = i;
        vEnd = j;
        return true;
    }

    private string BaseString(int from, int to)
    {
        var sb = new StringBuilder();
        for (int k = from; k < to; k++) sb.Append(_letters[k].Base);
        return sb.ToString();
    }

    /// <summary>Vị trí đặt dấu thanh theo kiểu cũ.</summary>
    private int TonePosition(int vStart, int vEnd)
    {
        int len = vEnd - vStart;
        if (len <= 0) return -1;
        if (len == 1) return vStart;

        // Ưu tiên nguyên âm có dấu phụ (â ă ê ô ơ ư); nếu nhiều thì lấy cái sau cùng (ươ -> ơ)
        int marked = -1;
        for (int k = vStart; k < vEnd; k++)
            if (_letters[k].Mark != Mark.None) marked = k;
        if (marked >= 0) return marked;

        if (len == 3) return vStart + 1;          // oai, uyu, oay...
        bool hasFinal = vEnd < _letters.Count;
        return hasFinal ? vStart + 1 : vStart;    // hoàn / hòa, thúy
    }

    private void UpdateTonePosition()
    {
        if (_tone == 0) { _toneIndex = -1; return; }
        if (Parse(out int vs, out int ve))
        {
            int pos = TonePosition(vs, ve);
            if (pos >= 0) _toneIndex = pos;
        }
        if (_toneIndex >= _letters.Count) _toneIndex = -1;
    }

    // ---------------- Xử lý phím số ----------------

    private bool ApplyDigit(char d)
    {
        int digit = d - '0';
        bool valid = Parse(out int vs, out int ve);

        switch (digit)
        {
            case >= 1 and <= 5:
                if (!valid || ve == vs) return false;
                if (_tone == digit) { Undo(); _tone = 0; return false; }
                _tone = digit;
                return true;

            case 0:
                if (_tone == 0) return false;
                _tone = 0;
                return true;

            case 6:
                return valid && ApplyCircumflex(vs, ve);

            case 7:
                return valid && ApplyHorn(vs, ve);

            case 8:
                return valid && ApplySimple(vs, ve, 'a', Mark.Breve, rightmost: true);

            case 9:
                if (!valid) return false;
                for (int k = 0; k < vs; k++)
                {
                    if (_letters[k].Base != 'd') continue;
                    if (_letters[k].Mark == Mark.Stroke) { _letters[k].Mark = Mark.None; Undo(); return false; }
                    _letters[k].Mark = Mark.Stroke;
                    return true;
                }
                return false;
        }
        return false;
    }

    /// <summary>Hoàn tác: chữ số sẽ được gõ nguyên văn và từ này không biến đổi nữa.</summary>
    private void Undo() => _frozen = true;

    private bool ApplyCircumflex(int vs, int ve)
    {
        // Đã có mũ -> bỏ mũ (hoàn tác)
        for (int k = ve - 1; k >= vs; k--)
        {
            var l = _letters[k];
            if (l.Mark == Mark.Circumflex) { l.Mark = Mark.None; Undo(); return false; }
        }
        for (int k = ve - 1; k >= vs; k--)
        {
            var l = _letters[k];
            if (l.Base is 'a' or 'e' or 'o')
            {
                // ươ + 6 -> uô
                if (l.Base == 'o' && l.Mark == Mark.Horn && k > vs && _letters[k - 1].Base == 'u')
                    _letters[k - 1].Mark = Mark.None;
                l.Mark = Mark.Circumflex;
                return true;
            }
        }
        return false;
    }

    private bool ApplyHorn(int vs, int ve)
    {
        // Cặp "uo" -> "ươ"
        for (int k = vs; k + 1 < ve; k++)
        {
            var u = _letters[k];
            var o = _letters[k + 1];
            if (u.Base == 'u' && o.Base == 'o')
            {
                if (u.Mark == Mark.Horn && o.Mark == Mark.Horn)
                {
                    u.Mark = Mark.None; o.Mark = Mark.None; Undo(); return false;
                }
                u.Mark = Mark.Horn; o.Mark = Mark.Horn;
                return true;
            }
        }
        for (int k = vs; k < ve; k++)
        {
            var l = _letters[k];
            if (l.Base is 'o' or 'u')
            {
                if (l.Mark == Mark.Horn) { l.Mark = Mark.None; Undo(); return false; }
                l.Mark = Mark.Horn;
                return true;
            }
        }
        return false;
    }

    private bool ApplySimple(int vs, int ve, char target, Mark mark, bool rightmost)
    {
        int start = rightmost ? ve - 1 : vs, end = rightmost ? vs - 1 : ve, step = rightmost ? -1 : 1;
        for (int k = start; k != end; k += step)
        {
            var l = _letters[k];
            if (l.Base != target) continue;
            if (l.Mark == mark) { l.Mark = Mark.None; Undo(); return false; }
            l.Mark = mark;
            return true;
        }
        return false;
    }

    // ---------------- Hiển thị ----------------

    private string Render()
    {
        var sb = new StringBuilder(_letters.Count);
        for (int k = 0; k < _letters.Count; k++)
        {
            var l = _letters[k];
            if (l.Raw) { sb.Append(l.Base); continue; }
            string ch = l.Base.ToString();
            ch = (l.Base, l.Mark) switch
            {
                ('a', Mark.Circumflex) => "â",
                ('a', Mark.Breve) => "ă",
                ('e', Mark.Circumflex) => "ê",
                ('o', Mark.Circumflex) => "ô",
                ('o', Mark.Horn) => "ơ",
                ('u', Mark.Horn) => "ư",
                ('d', Mark.Stroke) => "đ",
                _ => ch,
            };
            if (k == _toneIndex && _tone > 0 && ToneTable.TryGetValue(ch, out var forms))
                ch = forms[_tone].ToString();
            char outc = ch[0];
            sb.Append(l.Upper ? char.ToUpperInvariant(outc) : outc);
        }
        return sb.ToString();
    }
}
