using System.Diagnostics;

namespace Aurora.Ipc;

public static class TrayIntegration
{
    public const string MutexName = @"Local\AuroraRgb.Tray";

    public static int SessionId { get; } = GetSessionId();
    public static string NotificationPipe { get; } = $@"Aurora\TrayNotifications-{SessionId}";

    public static void Start(string installationDirectory)
    {
        var path = Path.Combine(installationDirectory, AuroraProtocol.TrayProcess + ".exe");
        if (File.Exists(path))
        {
            using var process = Process.Start(new ProcessStartInfo(path)
            {
                WorkingDirectory = installationDirectory,
            });
        }
    }

    private static int GetSessionId()
    {
        using var process = Process.GetCurrentProcess();
        return process.SessionId;
    }
}
