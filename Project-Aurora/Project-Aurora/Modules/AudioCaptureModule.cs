using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using AuroraRgb.Modules.AudioCapture;
using AuroraRgb.Settings;
using AuroraRgb.Utils;
using NAudio.CoreAudioApi;

namespace AuroraRgb.Modules;

public sealed class AudioCaptureModule : AuroraModule
{
    private AudioDevices? _audioDevices;
    private AudioDeviceProxy? _renderProxy;
    private AudioDeviceProxy? _captureProxy;
    private readonly Lock _stateLock = new();
    private Configuration? _configuration;

    protected override Task Initialize()
    {
        lock (_stateLock)
        {
            var configuration = Global.Configuration;
            _configuration = configuration;
            configuration.PropertyChanged += ConfigurationOnAudioCaptureChanged;

            RunAudioOperation(() => UpdateEnumerationState(configuration), "Audio device enumeration could not start");
            RunAudioOperation(() =>
            {
                _renderProxy = new AudioDeviceProxy(configuration.GsiAudioRenderDevice, DataFlow.Render);
                Global.RenderProxy = _renderProxy;
            }, "Audio playback capture could not start");
            RunAudioOperation(() => UpdateCaptureState(configuration), "Microphone capture could not start");
        }

        return Task.CompletedTask;
    }

    private static void RunAudioOperation(Action action, string errorMessage)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "{AudioError}", errorMessage);
            _ = TrayNotifications.ShowErrorAsync(errorMessage);
        }
    }

    private void ConfigurationOnAudioCaptureChanged(object? sender, PropertyChangedEventArgs e)
    {
        lock (_stateLock)
        {
            if (_configuration is not { } configuration)
                return;

            switch (e.PropertyName)
            {
                case nameof(Configuration.EnableAudioEnumeration):
                    RunAudioOperation(() => UpdateEnumerationState(configuration), "Audio device enumeration could not start");
                    break;
                case nameof(Configuration.EnableAudioCapture2):
                    RunAudioOperation(() => UpdateCaptureState(configuration), "Microphone capture could not start");
                    break;
                case nameof(Configuration.GsiAudioRenderDevice) when _renderProxy != null:
                    _renderProxy.DeviceId = configuration.GsiAudioRenderDevice;
                    break;
                case nameof(Configuration.GsiAudioCaptureDevice) when _captureProxy != null:
                    _captureProxy.DeviceId = configuration.GsiAudioCaptureDevice;
                    break;
            }
        }
    }

    private void UpdateEnumerationState(Configuration configuration)
    {
        if (configuration.EnableAudioEnumeration)
        {
            _audioDevices ??= new AudioDevices();
            return;
        }

        _audioDevices?.Dispose();
        _audioDevices = null;
    }

    private void UpdateCaptureState(Configuration configuration)
    {
        if (!configuration.EnableAudioCapture2)
        {
            DisposeCapture();
            return;
        }

        _captureProxy ??= new AudioDeviceProxy(configuration.GsiAudioCaptureDevice, DataFlow.Capture);
        Global.CaptureProxy = _captureProxy;
    }

    public override ValueTask DisposeAsync()
    {
        lock (_stateLock)
        {
            if (_configuration != null)
                _configuration.PropertyChanged -= ConfigurationOnAudioCaptureChanged;
            _configuration = null;

            DisposeRender();
            DisposeCapture();
            _audioDevices?.Dispose();
            _audioDevices = null;
        }
        AudioDeviceProxy.DisposeStatic();
        return ValueTask.CompletedTask;
    }

    private void DisposeRender()
    {
        _renderProxy?.Dispose();
        _renderProxy = null;
        Global.RenderProxy = null;
    }

    private void DisposeCapture()
    {
        _captureProxy?.Dispose();
        _captureProxy = null;
        Global.CaptureProxy = null;
    }
}
