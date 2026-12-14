using Microsoft.Win32;

namespace NDTKey;

/// <summary>Lưu trạng thái bật/tắt tiếng Việt vào HKCU\Software\NDTKey.</summary>
internal static class Settings
{
    private const string KeyPath = @"Software\NDTKey";

    public static bool VietnameseEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue("Enabled") is not int v || v != 0;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            key.SetValue("Enabled", value ? 1 : 0, RegistryValueKind.DWord);
        }
    }
}
