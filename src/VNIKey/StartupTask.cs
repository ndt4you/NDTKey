using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace VNIKey;

/// <summary>
/// Khởi động cùng Windows với quyền administrator thông qua Task Scheduler
/// (trigger "At logon", "Run with highest privileges"). Cách này không hiện UAC khi đăng nhập.
/// </summary>
internal static class StartupTask
{
    private const string TaskName = "VNIKey";

    public static bool IsEnabled() => RunSchtasks($"/Query /TN \"{TaskName}\"", out _) == 0;

    public static bool Enable(out string error)
    {
        string exe = Environment.ProcessPath ?? Application.ExecutablePath;
        string user = WindowsIdentity.GetCurrent().Name;
        string xml = $"""
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <Description>Khởi động bộ gõ VNIKey với quyền administrator khi đăng nhập.</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>{SecurityElement.Escape(user)}</UserId>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author">
      <UserId>{SecurityElement.Escape(user)}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>false</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <IdleSettings>
      <StopOnIdleEnd>false</StopOnIdleEnd>
      <RestartOnIdle>false</RestartOnIdle>
    </IdleSettings>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <WakeToRun>false</WakeToRun>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Actions Context="Author">
    <Exec>
      <Command>{SecurityElement.Escape(exe)}</Command>
    </Exec>
  </Actions>
</Task>
""";
        string tmp = Path.Combine(Path.GetTempPath(), "VNIKey-task.xml");
        try
        {
            File.WriteAllText(tmp, xml, Encoding.Unicode);
            int code = RunSchtasks($"/Create /TN \"{TaskName}\" /XML \"{tmp}\" /F", out error);
            return code == 0;
        }
        finally
        {
            try { File.Delete(tmp); } catch { /* bỏ qua */ }
        }
    }

    /// <summary>
    /// Chuyển từ tên cũ NDTKey: nếu còn tác vụ "NDTKey" thì xóa nó và tạo tác vụ "VNIKey"
    /// trỏ tới file đang chạy, để vẫn khởi động cùng Windows.
    /// </summary>
    public static void MigrateFromOldName()
    {
        const string oldName = "NDTKey";
        if (RunSchtasks($"/Query /TN \"{oldName}\"", out _) != 0) return;
        if (RunSchtasks($"/Delete /TN \"{oldName}\" /F", out _) == 0 && !IsEnabled())
            Enable(out _);
    }

    public static bool Disable(out string error) =>
        RunSchtasks($"/Delete /TN \"{TaskName}\" /F", out error) == 0;

    private static int RunSchtasks(string args, out string output)
    {
        var psi = new ProcessStartInfo("schtasks.exe", args)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var p = Process.Start(psi)!;
        output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode;
    }
}
