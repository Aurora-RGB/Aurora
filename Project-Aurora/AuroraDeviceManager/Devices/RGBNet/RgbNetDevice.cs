using System.Collections.Immutable;
using System.ComponentModel;
using Common;
using Common.Devices;
using Common.Devices.RGBNet;
using Microsoft.Win32;
using RGB.NET.Core;

namespace AuroraDeviceManager.Devices.RGBNet;

public abstract class RgbNetDevice : DefaultDevice
{
    private readonly Lock _frameLock = new();
    private RGBSurface? _surface;
    private IRGBDeviceProvider? _provider;
    private ImmutableArray<IRGBDevice> _lastDevices;
    private RgbNetDeviceIdentity[] _identities = [];
    private bool _preview;
    private string? _startProblem;

    protected override bool AppliesOwnCalibration => true;
    protected abstract IRGBDeviceProvider CreateProvider();
    protected virtual Task PrepareProvider(CancellationToken cancellationToken) => Task.CompletedTask;
    protected virtual Dictionary<LedId, LedId>? GetLegacyLedIds(IRGBDevice device) => null;

    protected TimeSpan StartTimeout =>
        TimeSpan.FromSeconds(Math.Max(1, Global.DeviceConfig.VarRegistry.GetVariable<int>($"{DeviceName}_connect_timeout")));

    protected static string NativeLibraryPath(string fileName) =>
        Path.Combine(Global.ExecutingDirectory, "x64", fileName);

    protected virtual DeviceKeys GetDefaultKey(LedId led) =>
        RgbNetKeyMappings.KeyNames.GetValueOrDefault(led, DeviceKeys.NONE);

    internal Dictionary<LedId, DeviceKeys> GetDefaultKeys(LedCollection leds) =>
        leds.ToDictionary(led => led.Id, led => GetDefaultKey(led.Id));

    protected override string DeviceInfo
    {
        get
        {
            var provider = _provider;
            if (provider == null)
                return _startProblem ?? "";

            var devices = GetConnectedDevices();
            if (devices.Length == 0)
                return provider.Problem?.Message ?? _startProblem ?? "Initialized: No devices connected";

            return "Initialized: " + string.Join(", ", devices.Select(entry => entry.Device.DeviceInfo.DeviceName));
        }
    }

    public override string GetDevices() =>
        string.Join(Constants.StringSplit, GetConnectedDevices().Select(entry => entry.Device.DeviceInfo.DeviceName));

    protected override async Task<bool> DoInitialize(CancellationToken cancellationToken)
    {
        _startProblem = null;
        await PrepareProvider(cancellationToken);
        var provider = CreateProvider();
        var surface = new RGBSurface(new SurfaceOptions
        {
            ClearAfterCommit = false,
            CompositeOverBlack = false
        });

        provider.DeviceConnectionChanged += OnDeviceConnectionChanged;
        var started = false;
        try
        {
            var result = await surface.AddProviderAsync(provider, cancellationToken: cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var problem in result.Problems)
            {
                Global.Logger.Warning("{DeviceName}: {ProblemKind}: {Problem}", DeviceName, problem.Kind, problem.Message);
            }

            _startProblem = result.Problems.IsEmpty ? null : result.Problems[0].Message;
            started = result.State is not (ProviderState.Stopped or ProviderState.Stopping);
            if (!started) return started;
            lock (_frameLock)
            {
                _provider = provider;
                _surface = surface;
            }

            SystemEvents.SessionSwitch += OnSessionSwitch;

            return started;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        finally
        {
            if (!started)
            {
                provider.DeviceConnectionChanged -= OnDeviceConnectionChanged;
                await surface.DisposeAsync();
                await provider.DisposeAsync();
            }
        }
    }

    private void OnDeviceConnectionChanged(object? sender, DeviceConnectionChangedEventArgs args)
    {
        Global.Logger.Information("[{Controller}] {DeviceName}: {State}", DeviceName,
            args.Device.DeviceInfo.DeviceName, args.NewState);
    }

    protected override async Task Shutdown()
    {
        RGBSurface? surface;
        lock (_frameLock)
        {
            surface = _surface;
            _surface = null;
            if (_provider != null)
                _provider.DeviceConnectionChanged -= OnDeviceConnectionChanged;

            _provider = null;
            _lastDevices = default;
            _identities = [];
            _preview = false;
            IsInitialized = false;
        }

        SystemEvents.SessionSwitch -= OnSessionSwitch;
        if (surface != null)
            await surface.DisposeAsync();
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs args)
    {
        lock (_frameLock)
        {
            foreach (var entry in GetIdentities())
                entry.Device.RequestFlush();
        }
    }

    private RgbNetDeviceIdentity[] GetIdentities()
    {
        var devices = _surface?.Devices ?? ImmutableArray<IRGBDevice>.Empty;
        if (devices == _lastDevices)
            return _identities;

        _lastDevices = devices;
        _identities = devices.Select(device => new RgbNetDeviceIdentity(device)).ToArray();
        foreach (var group in _identities.GroupBy(entry => entry.LegacyCandidate, StringComparer.Ordinal))
        {
            // Enumeration-order names can't identify two identical units reliably.
            if (group.Skip(1).Any())
                continue;

            var entry = group.First();
            entry.LegacyId = group.Key;
            entry.LegacyLedIds = GetLegacyLedIds(entry.Device);
        }

        return _identities;
    }

    internal RgbNetDeviceIdentity[] GetConnectedDevices()
    {
        lock (_frameLock)
        {
            return GetIdentities().Where(entry => entry.Device.ConnectionState == DeviceConnectionState.Connected).ToArray();
        }
    }

    internal bool WithDevice(string deviceId, Action<RgbNetDeviceIdentity> action, bool render = false)
    {
        lock (_frameLock)
        {
            var entry = GetIdentities().FirstOrDefault(candidate => candidate.Id == deviceId &&
                candidate.Device.ConnectionState == DeviceConnectionState.Connected);
            if (entry == null)
                return false;

            action(entry);
            if (render)
            {
                _preview = true;
                entry.Device.RequestFlush();
                _surface!.Update();
            }

            return true;
        }
    }

    internal void EndPreview()
    {
        lock (_frameLock)
            _preview = false;
    }

    protected override Task<bool> UpdateDevice(Dictionary<DeviceKeys, SimpleColor> keyColors, DoWorkEventArgs e,
        bool forced = false)
    {
        lock (_frameLock)
        {
            if (_surface == null || _preview)
                return Task.FromResult(false);

            var config = Global.DeviceConfig;
            foreach (var entry in GetIdentities())
            {
                if (entry.Device.ConnectionState != DeviceConnectionState.Connected || !IsEnabled(config, entry))
                    continue;

                var mappings = DeviceMappingConfig.Config;
                var remap = mappings.Find(entry.Id);
                if (remap == null && entry.LegacyId is { } legacyId && entry.LegacyLedIds is not { Count: 0 } &&
                    mappings.Find(legacyId) != null)
                {
                    remap = mappings.GetOrMigrate(entry.Id, legacyId, entry.LegacyLedIds);
                }
                var calibration = GetCalibration(config, entry);
                var lookup = calibration.IsIdentity ? null : calibration.GetLookup();
                foreach (var led in entry.Device.Leds)
                {
                    var key = remap?.KeyMapper.TryGetValue(led.Id, out var mapped) == true
                        ? mapped
                        : GetDefaultKey(led.Id);
                    if (key == DeviceKeys.NONE || !keyColors.TryGetValue(key, out var color))
                        continue;

                    var corrected = lookup?.Apply(color) ?? color;
                    led.Color = Color.FromArgb(corrected.A, corrected.R, corrected.G, corrected.B);
                }

                if (forced)
                    entry.Device.RequestFlush();
            }

            _surface.Update();
            return Task.FromResult(true);
        }
    }

    internal static bool IsEnabled(DeviceConfig config, RgbNetDeviceIdentity entry) =>
        !config.DisabledControllerDevices.Contains(entry.Id) &&
        (entry.LegacyId == null || !config.DisabledControllerDevices.Contains(entry.LegacyId));

    internal static DeviceCalibration GetCalibration(DeviceConfig config, RgbNetDeviceIdentity entry) =>
        config.DeviceColorCalibrations.GetValueOrDefault(entry.Id) ??
        (entry.LegacyId == null ? null : config.DeviceColorCalibrations.GetValueOrDefault(entry.LegacyId)) ??
        DeviceCalibration.Identity;

    protected override void RegisterVariables(VariableRegistry variableRegistry)
    {
        base.RegisterVariables(variableRegistry);
        variableRegistry.Register($"{DeviceName}_connect_timeout", 200, "Connection timeout seconds");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Shutdown().GetAwaiter().GetResult();

        base.Dispose(disposing);
    }
}
