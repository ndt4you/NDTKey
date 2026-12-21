using VNIKey.Core;
using Xunit;

namespace VNIKey.Tests;

public class VniEngineTests
{
    /// <summary>Giả lập một ô văn bản: áp dụng từng kết quả lên chuỗi trên "màn hình".</summary>
    private static string Type(string keys)
    {
        var engine = new VniEngine();
        var screen = new System.Text.StringBuilder();
        foreach (char c in keys)
        {
            if (c == '\b')
            {
                engine.Backspace();
                if (screen.Length > 0) screen.Length--;
                continue;
            }
            var r = engine.Process(c);
            if (!r.Handled) { screen.Append(c); continue; }
            Assert.True(r.Backspaces <= screen.Length);
            screen.Length -= r.Backspaces;
            screen.Append(r.Insert);
        }
        return screen.ToString();
    }

    private static string TypeText(string text) =>
        string.Join(" ", text.Split(' ').Select(Type));

    [Theory]
    // Dấu thanh cơ bản
    [InlineData("a1", "á")]
    [InlineData("a2", "à")]
    [InlineData("a3", "ả")]
    [InlineData("a4", "ã")]
    [InlineData("a5", "ạ")]
    // Dấu phụ
    [InlineData("a6", "â")]
    [InlineData("e6", "ê")]
    [InlineData("o6", "ô")]
    [InlineData("o7", "ơ")]
    [InlineData("u7", "ư")]
    [InlineData("a8", "ă")]
    [InlineData("d9", "đ")]
    [InlineData("D9", "Đ")]
    // Từ thông dụng
    [InlineData("tie6ng1", "tiếng")]
    [InlineData("tieng61", "tiếng")]
    [InlineData("tieng16", "tiếng")]
    [InlineData("Vie65t", "Việt")]
    [InlineData("viet56", "việt")]
    [InlineData("nguoi72", "người")]
    [InlineData("nguoi27", "người")]
    [InlineData("duoc759", "được")]
    [InlineData("d9uong72", "đường")]
    [InlineData("ruou75", "rượu")]
    [InlineData("cuu71", "cứu")]
    [InlineData("mua72", "mừa")]
    [InlineData("mua2", "mùa")]
    [InlineData("hoac58", "hoặc")]
    [InlineData("khoang3", "khoảng")]
    [InlineData("chuyen6", "chuyên")]
    [InlineData("khuye6n", "khuyên")]
    [InlineData("hieu63", "hiểu")]
    [InlineData("nhieu6", "nhiêu")]
    [InlineData("muon61", "muốn")]
    [InlineData("tuoi63", "tuổi")]
    [InlineData("gia1", "giá")]
    [InlineData("gi2", "gì")]
    [InlineData("gin2", "gìn")]
    [InlineData("giu74", "giữ")]
    [InlineData("gieng61", "giếng")]
    [InlineData("qua1", "quá")]
    [InlineData("quy1", "quý")]
    [InlineData("quoc61", "quốc")]
    [InlineData("quyen62", "quyền")]
    [InlineData("hoai2", "hoài")]
    [InlineData("khuyu3", "khuỷu")]
    [InlineData("khuay61", "khuấy")]
    [InlineData("toan1", "toán")]
    [InlineData("huyt1", "huýt")]
    [InlineData("kia2", "kìa")]
    [InlineData("dau1", "dáu")]
    [InlineData("Nam8", "Năm")]
    [InlineData("NGUOI72", "NGƯỜI")]
    [InlineData("Ddu7ng1", "Ddu7ng1")] // không phải âm tiết hợp lệ
    public void GoTu(string keys, string expected) => Assert.Equal(expected, Type(keys));

    [Theory]
    // Bỏ dấu kiểu cũ: nguyên âm đôi không có phụ âm cuối -> dấu ở nguyên âm đầu
    [InlineData("hoa2", "hòa")]
    [InlineData("thuy1", "thúy")]
    [InlineData("khoe3", "khỏe")]
    [InlineData("hoa1", "hóa")]
    [InlineData("tuy2", "tùy")]
    // Có phụ âm cuối -> dấu ở nguyên âm sau
    [InlineData("hoan2", "hoàn")]
    [InlineData("hoa2n", "hoàn")]
    [InlineData("thuyt1", "thuýt")]
    public void DauKieuCu(string keys, string expected) => Assert.Equal(expected, Type(keys));

    [Theory]
    // Gõ lại cùng số để bỏ dấu và giữ lại chữ số
    [InlineData("a11", "a1")]
    [InlineData("a66", "a6")]
    [InlineData("o77", "o7")]
    [InlineData("a88", "a8")]
    [InlineData("d99", "d9")]
    [InlineData("a111", "a11")]
    [InlineData("nguoi77", "nguoi7")]
    // Số 0 xóa dấu thanh
    [InlineData("tie6ng10", "tiêng")]
    // Đổi dấu thanh
    [InlineData("a12", "à")]
    [InlineData("a6a8", "âă")]
    public void HoanTac(string keys, string expected) => Assert.Equal(expected, Type(keys));

    [Theory]
    // Không biến đổi khi không phải tiếng Việt hoặc không có nguyên âm
    [InlineData("x1", "x1")]
    [InlineData("mp3", "mp3")]
    [InlineData("h2o", "h2o")]
    [InlineData("win10", "win10")]
    [InlineData("2024", "2024")]
    [InlineData("hello1", "hello1")]
    [InlineData("abc1", "abc1")]
    public void KhongBienDoi(string keys, string expected) => Assert.Equal(expected, Type(keys));

    [Theory]
    // Bỏ dấu ngay sau số / đơn vị tính
    [InlineData("10d9", "10đ")]
    [InlineData("100d9", "100đ")]
    [InlineData("10D9", "10Đ")]
    [InlineData("10do6ng2", "10dồng")]
    [InlineData("10d9o6ng2", "10đồng")]
    [InlineData("5ca1i", "5cái")]
    [InlineData("2nguoi72", "2người")]
    [InlineData("a11b9", "a1b9")]
    [InlineData("10m2", "10m2")]
    [InlineData("5kg", "5kg")]
    public void SauChuSo(string keys, string expected) => Assert.Equal(expected, Type(keys));

    [Theory]
    [InlineData("tie6ng1\b\b", "tiế")]
    [InlineData("hoa2\bo", "hòo")]
    [InlineData("a1\ba2", "à")]
    [InlineData("tie\b\be6", "tê")]
    public void XoaLui(string keys, string expected) => Assert.Equal(expected, Type(keys));

    [Fact]
    public void CauHoanChinh()
    {
        Assert.Equal(
            "Tôi yêu tiếng Việt Nam hòa bình thủy",
            TypeText("To6i ye6u tie6ng1 Vie65t Nam hoa2 bi2nh thuy3"));
    }

    [Fact]
    public void KyTuKhacKetThucTu()
    {
        var e = new VniEngine();
        e.Process('a');
        Assert.False(e.Process(' ').Handled);
        Assert.Equal("", e.Current);
        Assert.False(e.Process('1').Handled); // không còn chữ để bỏ dấu
    }
}
