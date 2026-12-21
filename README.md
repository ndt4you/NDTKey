# NDTKey

Bộ gõ tiếng Việt đơn giản cho Windows:

- **Duy nhất kiểu gõ VNI** (gõ chữ, bỏ dấu bằng số)
- **Duy nhất bảng mã Unicode** (dựng sẵn)
- **Đặt dấu kiểu cũ**: hòa, thúy, khỏe
- Chạy ở **khay hệ thống**, có thể **khởi động cùng Windows với quyền administrator** (không hiện hộp thoại UAC mỗi lần đăng nhập)

## Tải về

Vào mục **Releases** của repo và tải một trong hai file:

| File | Ghi chú |
|------|---------|
| `NDTKey.exe` | Chạy ngay, không cần cài gì thêm (dung lượng lớn hơn) |
| `NDTKey-net8.exe` | Rất nhỏ, cần cài [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |

Đặt file vào một thư mục cố định (ví dụ `C:\Program Files\NDTKey\`) rồi chạy. Windows sẽ hỏi quyền administrator.

## Cách gõ VNI

| Phím | Tác dụng | Ví dụ |
|------|----------|-------|
| 1 | sắc | `a1` → á |
| 2 | huyền | `a2` → à |
| 3 | hỏi | `a3` → ả |
| 4 | ngã | `a4` → ã |
| 5 | nặng | `a5` → ạ |
| 6 | mũ | `a6 e6 o6` → â ê ô |
| 7 | móc | `o7 u7` → ơ ư, `uo7` → ươ |
| 8 | trăng | `a8` → ă |
| 9 | gạch ngang | `d9` → đ |
| 0 | xóa dấu thanh | `a10` → a |

- Có thể gõ số ngay sau nguyên âm hoặc ở cuối từ: `tie6ng1` và `tieng61` đều ra **tiếng**.
- Gõ lại cùng một số để bỏ dấu và giữ chữ số: `a11` → **a1**.
- Gõ dấu được ngay sau chữ số: `10d9` → **10đ**, `5ca1i` → **5cái**.
- Từ không phải tiếng Việt (có f, j, w, z hoặc sai cấu trúc âm tiết) sẽ không bị biến đổi: `win10`, `mp3`.

## Sử dụng

- Icon **V** (đỏ): đang gõ tiếng Việt. Icon **E** (xám): gõ tiếng Anh.
- Nhấn **Ctrl+Shift+Space** hoặc nhấp chuột trái vào icon để bật/tắt.
- Chuột phải vào icon:
  - **Gõ tiếng Việt**: bật/tắt
  - **Khởi động cùng Windows (quyền admin)**: tạo/xóa tác vụ `NDTKey` trong Task Scheduler (trigger *At logon*, *Run with highest privileges*)
  - **Thoát**

> Nếu di chuyển file `NDTKey.exe` sang chỗ khác, hãy tắt rồi bật lại mục *Khởi động cùng Windows* để cập nhật đường dẫn.

## Vì sao cần quyền administrator?

Windows không cho chương trình thường gửi phím vào cửa sổ chạy quyền admin (UIPI). Chạy NDTKey với quyền admin giúp gõ tiếng Việt được ở mọi cửa sổ, kể cả Command Prompt/PowerShell (Admin), Task Manager...

Khóa `Run` trong Registry không chạy được chương trình cần quyền admin khi khởi động, nên NDTKey dùng Task Scheduler.

## Cấu trúc mã nguồn

```
src/NDTKey.Core/   Bộ máy chuyển đổi VNI → Unicode (không phụ thuộc Windows)
src/NDTKey/        Ứng dụng khay hệ thống: keyboard hook, SendInput, Task Scheduler
tests/             Kiểm thử bộ máy chuyển đổi (xUnit)
```

Cách hoạt động: `WH_KEYBOARD_LL` bắt phím toàn hệ thống, bộ máy giữ bộ đệm từ đang gõ. Khi cần đổi chữ, chương trình chặn phím gốc, gửi Backspace để xóa phần chữ cũ và gửi lại chữ có dấu bằng `SendInput` với `KEYEVENTF_UNICODE`.

## Tự build

Cần .NET 8 SDK trên Windows:

```powershell
dotnet test tests/NDTKey.Tests
dotnet publish src/NDTKey -c Release -o publish
```

GitHub Actions tự build mỗi lần đẩy lên `main` và đưa file .exe vào Release mang số phiên bản trong `src/NDTKey/NDTKey.csproj` (ví dụ `v1.0.0`). Muốn ra bản mới thì tăng `<Version>`.
