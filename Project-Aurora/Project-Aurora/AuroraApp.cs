using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using AuroraRgb.Controls;
using AuroraRgb.Modules;
using AuroraRgb.Modules.Gamebar;
using AuroraRgb.Modules.ProcessMonitor;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Controls;
using AuroraRgb.Utils;
using LibUsbDotNet;

namespace AuroraRgb;

public sealed class AuroraApp
{
    public AuroraControlInterface ControlInterface { get; }

    private static readonly UpdateModule UpdateModule = new();
    private readonly UpdateCleanup _updateCleanup = new();
    private static readonly PluginsModule PluginsModule = new();
    private readonly IpcListenerModule _ipcListenerModule;

    private readonly HttpListenerModule _httpListenerModule = new();
    private readonly ProcessesModule _processesModule = new();
    private readonly DevicesModule _devicesModule;
    private readonly LayoutsModule _layoutsModule;
    private readonly FirstTimeWizardModule _firstTimeWizardModule = new(ShowFirstTimeSetup);

    private readonly List<AuroraModule> _modules;

    private readonly bool _isSilent;

    public AuroraApp(bool isSilent)
    {
        _isSilent = isSilent;

        ControlInterface = new AuroraControlInterface(this);
        _ipcListenerModule = new IpcListenerModule(ControlInterface.OnAuroraCommandReceived);
        _devicesModule = new DevicesModule(ControlInterface, _updateCleanup.Task);
        var lightingStateManagerModule = new LightingStateManagerModule(
            PluginsModule.PluginManager, _ipcListenerModule.IpcListener, _httpListenerModule.HttpListener,
            _devicesModule.DeviceManager, ProcessesModule.ActiveProcessMonitor, ProcessesModule.RunningProcessMonitor,
            _devicesModule,
            static () => Control_Keybind._ActiveKeybind != null,
            static error => MessageBox.Show("Error while updating light effects: " + error.Message)
        );
        var onlineSettings = new OnlineConfiguration(ProcessesModule.RunningProcessMonitor);
        _layoutsModule = new LayoutsModule(RazerSdkModule.RzSdkManager, onlineSettings.LayoutsUpdate);

        _modules =
        [
            UpdateModule,
            _updateCleanup,
            new PerformanceModeModule(),
            _devicesModule,
            new InputsModule(ProcessesModule.ActiveProcessMonitor),
            new MediaInfoModule(),
            new AudioCaptureModule(),
            new PointerUpdateModule(),
            new HardwareMonitorModule(),
            _ipcListenerModule,
            _httpListenerModule,
            _processesModule,
            new LogitechSdkModule(ProcessesModule.RunningProcessMonitor),
            new RazerSdkModule(),
            new IcueModule(ProcessesModule.RunningProcessMonitor),
            new GamebarGamesModule(),
            PluginsModule,
            lightingStateManagerModule,
            onlineSettings,
            _layoutsModule,
            new PerformanceMonitor(ProcessesModule.RunningProcessMonitor),
            _firstTimeWizardModule,
            new AutomaticGsiPatcher(_firstTimeWizardModule.AutoGsiValueTask),
        ];
    }

    private static Task ShowFirstTimeSetup() => Application.Current.Dispatcher.InvokeAsync(async () =>
    {
        using var window = new WindowFirstTime();
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Closed += (_, _) => closed.TrySetResult();
        window.Show();
        await closed.Task;
    }).Task.Unwrap();

    private static bool ConfirmConfigurationReset(Exception exception)
    {
        var result = MessageBox.Show(
            $"Exception loading configuration. Error: {exception.Message}\r\n\r\n" +
            $" Do you want to reset settings? (this won't reset profiles).",
            "Aurora - Error",
            MessageBoxButton.YesNo
        );

        if (result == MessageBoxResult.Yes)
        {
            return true;
        }

        App.ForceShutdownApp(-1);
        throw new UnreachableException();
    }

    public async Task OnStartup()
    {
        new UserSettingsBackup().BackupIfNew();
        SystemUtils.LogSystemInfo();

        //Load config
        Global.Configuration = await ConfigManager.Load(ConfirmConfigurationReset);
        var startSilently = _isSilent || Global.Configuration.StartSilently;
        Global.SensitiveData = await ConfigManager.LoadSensitiveData();

        WindowListener.Initialize();
        var initModules = _modules.Select(async m => await m.InitializeAsync())
            .Where(t => t != null)
            .ToArray();

        if (!startSilently)
        {
            Application.Current.MainWindow ??= CreateWindow();
        }

        Global.logger.Information("Waiting for modules...");
        await Task.WhenAll(initModules);
        Global.logger.Information("Modules initiated");
        if (!startSilently)
        {
            DisplayWindow();
        }

        var lsm = await LightingStateManagerModule.LightningStateManager;
        lsm.ApplicationManager.InitializeApps();

        //Debug Windows on Startup
        if (Global.Configuration.BitmapWindowOnStartUp)
            Window_BitmapView.Open();
        if (Global.Configuration.HttpWindowOnStartUp)
            Window_GSIHttpDebug.Open(_httpListenerModule.HttpListener);
    }

    public Task Shutdown()
    {
        var tasks = _modules.Select(async m =>
        {
            try
            {
                Global.logger.Debug("Shutting down {Module}", m.GetType().Name);
                await m.DisposeAsync();
                Global.logger.Debug("Shut down {Module}!", m.GetType().Name);
            }
            catch (Exception moduleException)
            {
                Global.logger.Fatal(moduleException, "Failed closing module {@Module}", m);
            }
        });
        UsbDevice.Exit();
        return Task.WhenAll(tasks);
    }

    public void DisplayWindow()
    {
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            if (Application.Current.MainWindow is not ConfigUi mainWindow)
            {
                var configUi = CreateWindow();
                Application.Current.MainWindow = configUi;
                configUi.Display();
                return;
            }

            mainWindow.Display();
        });
    }

    private ConfigUi CreateWindow()
    {
        Global.logger.Information("Loading ConfigUI...");
        var stopwatch = Stopwatch.StartNew();
        var configUi = new ConfigUi(PluginsModule.PluginManager, _layoutsModule.LayoutManager,
            _httpListenerModule.HttpListener, _ipcListenerModule.IpcListener, _devicesModule.DeviceManager,
            LightingStateManagerModule.LightningStateManager, ControlInterface, UpdateModule);
        Global.logger.Debug("new ConfigUI() took {Elapsed}", stopwatch.Elapsed);

        stopwatch.Restart();

        Global.logger.Debug("configUi.Initialize() took {Elapsed}", stopwatch.Elapsed);
        stopwatch.Stop();

        return configUi;
    }
}
