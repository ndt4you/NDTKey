using Microsoft.Win32;

namespace VNIKey;

/// <summary>Lưu trạng thái bật/tắt tiếng Việt vào HKCU\Software\VNIKey.</summary>
internal static class Settings
{
    private const string KeyPath = @"Software\VNIKey";

    public static bool VietnameseEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath)
                ?? Registry.CurrentUser.OpenSubKey(@"Software\NDTKey"); // cài đặt từ tên cũ
            return key?.GetValue("Enabled") is not int v || v != 0;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            key.SetValue("Enabled", value ? 1 : 0, RegistryValueKind.DWord);
        }
    }
}
