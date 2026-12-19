using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace AuroraRgb.Modules.AudioCapture;

/// <summary>
/// Utility class to make it easier to manage dealing with audio devices and input.
/// Will handle the creation of devices if required. If another AudioDevice is using that device, they will share the same reference.
/// Can be hot-swapped to a different device, moving all events to the newly selected device.
/// </summary>
public sealed class AudioDeviceProxy : IDisposable
{
    // Windows audio notifications must be able to queue work without blocking.
    private static readonly BlockingCollection<Action> ThreadTasks = new();

    private static readonly Thread NAudioThread = new(() =>
    {
        foreach (var action in ThreadTasks.GetConsumingEnumerable())
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Global.logger.Error(e, "Unexpected error in NAudio thread");
            }
        }

        DisposeInstances();

        _deviceEnumerator?.Dispose();
    })
    {
        Name = "NAudioThread",
        IsBackground = true,
        Priority = ThreadPriority.AboveNormal,
    };

    static AudioDeviceProxy()
    {
        NAudioThread.SetApartmentState(ApartmentState.MTA);
        NAudioThread.Start();
    }

    private static readonly ConcurrentDictionary<AudioDeviceProxy, byte> Instances = new();
    private static MMDeviceEnumerator? _deviceEnumerator;
    private static MMDeviceEnumerator DeviceEnumerator => _deviceEnumerator ??= new();
    private MMDeviceNotificationClient? _notifications;

    public event EventHandler<EventArgs>? DeviceChanged;

    // Stores event handlers added to the proxy, so they can easily be added and removed from the MMDevice when it changes without
    // needing to rely on the consumer manually removing and re-adding the events.
    private CaptureDataAvailableHandler? _waveInDataAvailable;

    // ID of currently selected device.
    private string? _deviceId;
    private bool _defaultDeviceChanged;

    /// <summary>Creates a new reference to the default audio device with the given flow direction.</summary>
    public AudioDeviceProxy(DataFlow flow) : this(AudioDevices.DefaultDeviceId, flow)
    {
    }

    /// <summary>Creates a new reference to the audio device with the given ID with the given flow direction.</summary>
    public AudioDeviceProxy(string? deviceId, DataFlow flow)
    {
        QueueOnAudioThread(() =>
        {
            if (_disposed) return;
            Instances.TryAdd(this, 0);

            // device DCOM objects need to be accessed from the same thread
            _notifications = DeviceEnumerator.CreateNotificationClient(useSynchronizationContext: false);
            _notifications.DeviceAdded += (_, e) => RunOnNaudioThread(() => OnDeviceAdded(e.DeviceId));
            _notifications.DeviceRemoved += (_, e) => RunOnNaudioThread(() => OnDeviceRemoved(e.DeviceId));
            _notifications.DeviceStateChanged += (_, e) => RunOnNaudioThread(() => OnDeviceStateChanged(e.DeviceId, e.NewState));
            _notifications.DefaultDeviceChanged += (_, e) =>
                RunOnNaudioThread(() => OnDefaultDeviceChanged(e.Flow, e.Role, e.DeviceId));
        });
        Flow = flow;
        DeviceId = deviceId ?? AudioDevices.DefaultDeviceId;
    }

    /// <summary>Indicates recorded data is available on the selected device.</summary>
    /// <remarks>This event is automatically reassigned to the new device when it is swapped.</remarks>
    public event CaptureDataAvailableHandler? WaveInDataAvailable
    {
        add
        {
            if (value is null) return;

            RunOnNaudioThread(() =>
            {
                if (_disposed) return;
                var startRecording = _waveInDataAvailable == null;
                _waveInDataAvailable += value;
                if (WaveIn is not { } recorder) return;
                recorder.DataAvailable += value;
                if (startRecording)
                    recorder.StartRecording();
            });
        }
        remove
        {
            if (value is null) return;

            RunOnNaudioThread(() =>
            {
                _waveInDataAvailable -= value;
                if (WaveIn is not { } recorder) return;
                recorder.DataAvailable -= value;
                if (_waveInDataAvailable == null)
                    recorder.StopRecording();
            });
        }
    }

    public MMDevice? Device { get; private set; }
    public WasapiRecorder? WaveIn { get; private set; }
    public string? DeviceName { get; private set; }

    public bool IsMuted { get; private set; }
    public float Volume { get; private set; }

    public float MasterPeakValue
    {
        get
        {
            float peak = 0;
            var read = InvokeOnAudioThreadAsync(() => peak = Device?.AudioMeterInformation.MasterPeakValue ?? 0);
            if (!read.IsCanceled)
                read.GetAwaiter().GetResult();

            return peak;
        }
    }

    /// <summary>Gets the currently assigned direction of this device.</summary>
    public DataFlow Flow { get; set; }

    /// <summary>Gets or sets the ID of the selected device.</summary>
    public string? DeviceId
    {
        get => _deviceId;
        set
        {
            if (_disposed) return;
            value ??= AudioDevices.DefaultDeviceId; // Ensure not-null (if null, assume default device)
            if (_deviceId == value && !(_defaultDeviceChanged && _deviceId == AudioDevices.DefaultDeviceId)) return;
            _defaultDeviceChanged = false;
            _deviceId = value;
            UpdateDevice();
        }
    }

    private static void DisposeInstances()
    {
        foreach (var proxy in Instances.Keys)
        {
            try
            {
                proxy.Dispose();
            }
            catch (Exception e)
            {
                Global.logger.Error(e, "Error disposing audio device");
            }
        }
    }

    private static void RunOnNaudioThread(Action action)
    {
        if (Thread.CurrentThread == NAudioThread)
        {
            action();
            return;
        }

        QueueOnAudioThread(action);
    }

    internal static bool QueueOnAudioThread(Action action)
    {
        if (ThreadTasks.IsAddingCompleted)
            return false;

        try
        {
            return ThreadTasks.TryAdd(action);
        }
        catch (InvalidOperationException) when (ThreadTasks.IsAddingCompleted)
        {
            return false;
        }
    }

    internal static Task InvokeOnAudioThreadAsync(Action action)
    {
        if (Thread.CurrentThread == NAudioThread)
        {
            action();
            return Task.CompletedTask;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queued = QueueOnAudioThread(() =>
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (Exception e)
            {
                completion.SetException(e);
            }
        });
        if (!queued)
            completion.SetCanceled();

        return completion.Task;
    }

    private void UpdateDevice()
    {
        RunOnNaudioThread(() =>
        {
            // Release the current device (if any), removing any events as required
            DisposeCurrentDeviceOnThread();
            if (_disposed) return;

            if (_deviceId == AudioDevices.DefaultDeviceId)
            {
                if (DeviceEnumerator.TryGetDefaultAudioEndpoint(Flow, Role.Multimedia, out var device))
                    OpenDeviceOnThread(device);
            }
            else if (_deviceId is { } deviceId)
            {
                SetDeviceOnThread(deviceId);
            }
        });
    }

    private void SetDevice(string deviceId)
    {
        RunOnNaudioThread(() => SetDeviceOnThread(deviceId));
    }

    private void SetDeviceOnThread(string deviceId)
    {
        if (_disposed) return;
        try
        {
            OpenDeviceOnThread(DeviceEnumerator.GetDevice(deviceId));
        }
        catch (Exception e) when (e.HResult == unchecked((int)0x80070490)) // Endpoint no longer exists.
        {
            DisposeCurrentDeviceOnThread();
        }
    }

    private void OpenDeviceOnThread(MMDevice mmDevice)
    {
        if (mmDevice.State != DeviceState.Active || mmDevice.DataFlow != Flow)
        {
            mmDevice.Dispose();
            return;
        }

        if (Device != null)
            DisposeCurrentDeviceOnThread();

        Device = mmDevice;
        try
        {
            // Get a WaveIn from the device and start it, adding any events as required
            WaveFormat mixFormat;
            using (var audioClient = mmDevice.CreateAudioClient())
                mixFormat = audioClient.MixFormat;
            var builder = new WasapiRecorderBuilder().WithDevice(mmDevice);
            var isFloat = mixFormat.Encoding == WaveFormatEncoding.IeeeFloat ||
                mixFormat is WaveFormatExtensible extensible && extensible.SubFormat == AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT;
            if (!isFloat)
            {
                builder.WithFormat(WaveFormat.CreateIeeeFloatWaveFormat(mixFormat.SampleRate, mixFormat.Channels));
            }
            if (Flow == DataFlow.Render)
                builder.WithLoopbackCapture();
            WaveIn = builder.Build();
            if (_waveInDataAvailable != null)
            {
                WaveIn.DataAvailable += _waveInDataAvailable;
            }
            WaveIn.RecordingStopped += WaveInOnRecordingStopped;

            DeviceName = Device.FriendlyName;

            IsMuted = Device.AudioEndpointVolume.Mute;
            Volume = Device.AudioEndpointVolume.MasterVolumeLevelScalar;
            Device.AudioEndpointVolume.OnVolumeNotification += AudioEndpointVolumeOnOnVolumeNotification;

            DeviceChanged?.Invoke(this, EventArgs.Empty);
            if (_waveInDataAvailable != null)
                WaveIn.StartRecording();
        }
        catch (Exception e)
        {
            DisposeCurrentDeviceOnThread();
            Global.logger.Error(e, "Error while switching sound device");
        }
    }

    private void AudioEndpointVolumeOnOnVolumeNotification(AudioVolumeNotificationData data)
    {
        IsMuted = data.Muted;
        Volume = data.MasterVolume;
    }

    private void WaveInOnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        var audioException = e.Exception;
        if (audioException == null)
        {
            return;
        }

        RunOnNaudioThread(() =>
        {
            if (_disposed || !ReferenceEquals(sender, WaveIn) || Device == null) return;
            if (audioException.HResult == unchecked((int)0x88890004) && Device.State == DeviceState.Active)
            {
                SetDeviceOnThread(Device.ID);
            }
            else
            {
                Global.logger.Error(audioException, "Audio proxy error");
                DisposeCurrentDeviceOnThread();
            }
        });
    }

    private void DisposeCurrentDeviceOnThread()
    {
        if (WaveIn != null)
        {
            WaveIn.DataAvailable -= _waveInDataAvailable;
            WaveIn.RecordingStopped -= WaveInOnRecordingStopped;
            WaveIn.StopRecording();
            WaveIn.Dispose();
        }

        WaveIn = null;

        if (Device != null)
        {
            Device.AudioEndpointVolume.OnVolumeNotification -= AudioEndpointVolumeOnOnVolumeNotification;
            Device.Dispose();
        }
        Device = null;
        DeviceName = string.Empty;

        DeviceChanged?.Invoke(this, EventArgs.Empty);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void OnDeviceStateChanged(string deviceId, DeviceState newState)
    {
        if (DeviceId != deviceId)
            return;

        switch (newState)
        {
            case DeviceState.Active:
                RunOnNaudioThread(DisposeCurrentDeviceOnThread);
                SetDevice(deviceId);
                break;
            case DeviceState.Disabled:
            case DeviceState.Unplugged:
            case DeviceState.NotPresent:
                RunOnNaudioThread(DisposeCurrentDeviceOnThread);
                break;
        }
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void OnDeviceAdded(string pwstrDeviceId)
    {
        if(string.IsNullOrEmpty(pwstrDeviceId)) return;
        if (pwstrDeviceId != DeviceId) return;
        SetDevice(pwstrDeviceId);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void OnDeviceRemoved(string deviceId)
    {
        if (Device?.ID == deviceId)
        {
            RunOnNaudioThread(DisposeCurrentDeviceOnThread);
        }
    }

    /// <summary>
    /// Update the device when changed by the system.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void OnDefaultDeviceChanged(DataFlow flow, Role role, string? defaultDeviceId)
    {
        if (Flow != flow || !AudioDevices.DefaultDeviceId.Equals(DeviceId)) return;
        if (defaultDeviceId == null)
        {
            return;
        }

        SetDevice(defaultDeviceId);
    }

    public static void DisposeStatic()
    {
        ThreadTasks.CompleteAdding();
        if (Thread.CurrentThread != NAudioThread)
            NAudioThread.Join();
    }

    #region IDisposable Implementation

    private volatile bool _disposed;

    public void Dispose()
    {
        RunOnNaudioThread(() =>
        {
            if (_disposed) return;
            _disposed = true;
            Instances.TryRemove(this, out _);
            try
            {
                DisposeCurrentDeviceOnThread();
            }
            finally
            {
                _notifications?.Dispose();
            }
        });
    }

    #endregion
}
