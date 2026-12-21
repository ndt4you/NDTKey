namespace VNIKey;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\VNIKey.SingleInstance", out bool created);
        if (!created) return; // đã có một VNIKey đang chạy

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
    }
}
