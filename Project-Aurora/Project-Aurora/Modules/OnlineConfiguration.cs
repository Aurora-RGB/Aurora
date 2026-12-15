using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AuroraRgb.Modules.OnlineConfigs;
using AuroraRgb.Modules.OnlineConfigs.Model;
using AuroraRgb.Modules.ProcessMonitor;
using AuroraRgb.Utils;
using AuroraRgb.Utils.IpApi;
using ICSharpCode.SharpZipLib.Zip;
using Microsoft.Win32;

namespace AuroraRgb.Modules;

public sealed class OnlineConfiguration(Task<RunningProcessMonitor> runningProcessMonitor)
    : AuroraModule
{
    public static Dictionary<string, DeviceTooltips> DeviceTooltips { get; private set; } = new();

    public static RazerDevices RazerDeviceInfo { get; private set; } = new();

    private Dictionary<string, ShutdownProcess> _shutdownProcesses = new();
    private readonly TaskCompletionSource _layoutUpdateTaskSource = new();
    private bool _initStarted;
    private bool _initCancelled;

    public Task LayoutsUpdate => _layoutUpdateTaskSource.Task;

    protected override async Task Initialize()
    {
        _initStarted = true;
        if (_initCancelled)
        {
            _layoutUpdateTaskSource.TrySetResult();
            return;
        }

        var localSettings = await OnlineConfigsRepository.GetOnlineSettingsLocal();
        var localSettingsDate = localSettings.OnlineSettingsTime;
        if (localSettingsDate > DateTimeOffset.MinValue || _initCancelled)
        {
            // means online settings already exists, loading can continue immediately
            _layoutUpdateTaskSource.TrySetResult();
        }

        await DownloadAndExtract();
        _layoutUpdateTaskSource.TrySetResult();

        //TODO update layouts
        await Refresh();

        // reload settings as user unlocks
        SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
        (await runningProcessMonitor).ProcessStarted += OnRunningProcessesChanged;

        if (Global.SensitiveData.Lat == 0 && Global.SensitiveData.Lon == 0 && !_initCancelled)
        {
            try
            {
                var ipData = await IpApiClient.GetIpData();
                Global.SensitiveData.Lat = ipData.Lat;
                Global.SensitiveData.Lon = ipData.Lon;
            }
            catch (Exception e)
            {
                Global.logger.Error(e, "[OnlineConfiguration] Failed getting geographic data");
            }
        }
    }

    private async Task DownloadAndExtract()
    {
        try
        {
            Global.logger.Information("[OnlineConfiguration] Waiting for internet access...");
            await WaitGithubAccess(TimeSpan.FromSeconds(60));
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "[OnlineConfiguration] Skipped Online Settings update because of internet problem");
            return;
        }

        DateTimeOffset commitDate;
        try
        {
            var settingsMeta = await OnlineConfigsRepository.GetOnlineSettingsOnline();
            commitDate = settingsMeta.OnlineSettingsTime;
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "[OnlineConfiguration] Error fetching online settings");
            return;
        }

        var localSettings = await OnlineConfigsRepository.GetOnlineSettingsLocal();
        var localSettingsDate = localSettings.OnlineSettingsTime;

        if (commitDate <= localSettingsDate)
        {
            // no update required
            return;
        }

        Global.logger.Information("[OnlineConfiguration] Updating Online Settings");

        try
        {
            await DownloadAndExtractRepository();
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "[OnlineConfiguration] Error extracting online settings");
        }
    }

    private async Task Refresh()
    {
        try
        {
            await UpdateConflicts();
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "[OnlineConfiguration] Failed to update conflicts");
        }

        try
        {
            await UpdateDeviceInfos();
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "[OnlineConfiguration] Failed to update device infos");
        }

        try
        {
            await UpdateRazerMiceInfo();
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "[OnlineConfiguration] Failed to update razer mice info");
        }
    }

    private async Task DownloadAndExtractRepository()
    {
        const string zipUrl = "https://github.com/Aurora-RGB/Online-Settings/archive/refs/heads/master.zip";

        var http = HttpUtils.HttpClient;
        var zipBytes = await http.GetByteArrayAsync(zipUrl);

        using var zipStream = new MemoryStream(zipBytes);
        using var zipFile = new ZipFile(zipStream);

        foreach (ZipEntry entry in zipFile)
        {
            if (!entry.IsFile)
                continue;

            // Remove the leading folder ("Online-Settings-master/")
            var trimmedName = TrimRootFolder(entry.Name);
            var fullPath = Path.Combine(".", trimmedName);

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            await ExtractEntryAsync(zipFile, entry, fullPath);
        }
    }

    private static string TrimRootFolder(string path)
    {
        var parts = path.Split('/', 2, StringSplitOptions.RemoveEmptyEntries);

        return parts.Length == 2 ? parts[1] : path;
    }

    private static async Task ExtractEntryAsync(ZipFile zipFile, ZipEntry entry, string destinationPath)
    {
        await using var input = zipFile.GetInputStream(entry);
        await ReplaceCopyTo(input, destinationPath);
    }

    private static async Task ReplaceCopyTo(Stream input, string destinationPath)
    {
        var tempPath = destinationPath + ".temp";

        try
        {
            await using (var tempStream = File.Create(tempPath))
            {
                await input.CopyToAsync(tempStream);
                await tempStream.FlushAsync();
            }

            // Replace original file
            if (File.Exists(destinationPath))
                File.Delete(destinationPath);

            File.Move(tempPath, destinationPath);
        }
        catch (Exception ex)
        {
            Global.logger.Error(ex, "[OnlineConfiguration] Failed to extract file {File}", destinationPath);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }

    private async Task UpdateConflicts()
    {
        var conflictingProcesses = await OnlineConfigsRepository.GetConflictingProcesses();
        if (!Global.Configuration.EnableShutdownOnConflict || conflictingProcesses.ShutdownAurora == null)
        {
            return;
        }

        _shutdownProcesses = conflictingProcesses.ShutdownAurora.ToDictionary(p => p.ProcessName.ToLowerInvariant());
    }

    private async void SystemEvents_SessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason != SessionSwitchReason.SessionUnlock)
        {
            return;
        }

        await DownloadAndExtract();
        await Refresh();
    }

    private void OnRunningProcessesChanged(object? sender, ProcessStarted e)
    {
        if (!_shutdownProcesses.TryGetValue(e.ProcessName, out var shutdownProcess)) return;
        Global.logger.Fatal("Shutting down Aurora because of a conflicted process {Process}. Reason: {Reason}",
            shutdownProcess.ProcessName, shutdownProcess.Reason);
        App.ForceShutdownApp(-1);
    }

    private static async Task UpdateDeviceInfos()
    {
        DeviceTooltips = await OnlineConfigsRepository.GetDeviceTooltips();
    }

    private static async Task UpdateRazerMiceInfo()
    {
        RazerDeviceInfo = await OnlineConfigsRepository.GetRazerDeviceInfo();
    }

    async Task WaitGithubAccess(TimeSpan timeout)
    {
        using var cancelSource = new CancellationTokenSource();

        var resolveTask = WaitUntilResolve("github.com", cancelSource.Token);
        var delayTask = Task.Delay(timeout);

        var completedTask = await Task.WhenAny(resolveTask, delayTask);

        if (completedTask == delayTask)
        {
            await cancelSource.CancelAsync();
            throw new WebException("Failed to get github access");
        }
    }

    private async Task WaitUntilResolve(string domain, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var ips = await Dns.GetHostAddressesAsync(domain, cancellationToken);
                if (ips.Length > 0)
                {
                    return;
                }
            }
            catch
            {
                await Task.Delay(1000, cancellationToken);
            }
        }
    }

    public override async ValueTask DisposeAsync()
    {
        _initCancelled = true;
        if (_initStarted)
        {
            // wait for update to finish to prevent partial updates
            await LayoutsUpdate;
        }
        (await runningProcessMonitor).ProcessStarted -= OnRunningProcessesChanged;
    }
}