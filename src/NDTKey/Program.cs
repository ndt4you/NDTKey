namespace NDTKey;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\NDTKey.SingleInstance", out bool created);
        if (!created) return; // đã có một NDTKey đang chạy

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
    }
}
