using System;
using System.Collections.Generic;
using AuroraRgb.Utils;
using NAudio.CoreAudioApi;

namespace AuroraRgb.Modules.AudioCapture;

public sealed class AudioDevices : IDisposable
{
    public const string DefaultDeviceId = "";
    internal static readonly object DevicesLock = new();

    public static ObservableConcurrentDictionary<string, string> AllDevices { get; } = new(static notify => notify());
    public static ObservableConcurrentDictionary<string, string> PlaybackDevices { get; } = new(static notify => notify());
    public static ObservableConcurrentDictionary<string, string> RecordingDevices { get; } = new(static notify => notify());

    private MMDeviceEnumerator? _deviceEnumerator;
    private MMDeviceNotificationClient? _notifications;

    public AudioDevices()
    {
        AudioDeviceProxy.InvokeOnAudioThreadAsync(Initialize).GetAwaiter().GetResult();
    }

    private void Initialize()
    {
        _deviceEnumerator = new MMDeviceEnumerator();
        try
        {
            _notifications = _deviceEnumerator.CreateNotificationClient(useSynchronizationContext: false);
            _notifications.DeviceAdded += (_, e) => OnDeviceAdded(e.DeviceId);
            _notifications.DeviceRemoved += (_, e) => OnDeviceRemoved(e.DeviceId);
            _notifications.DeviceStateChanged += (_, e) => OnDeviceStateChanged(e.DeviceId, e.NewState);

            var all = new List<KeyValuePair<string, string>> { new(DefaultDeviceId, "Default") };
            var playback = new List<KeyValuePair<string, string>>(all);
            var recording = new List<KeyValuePair<string, string>>(all);
            foreach (var device in _deviceEnumerator.EnumerateAudioEndPoints(DataFlow.All, DeviceState.Active))
            {
                using (device)
                {
                    var entry = new KeyValuePair<string, string>(device.ID, device.FriendlyName);
                    all.Add(entry);
                    switch (device.DataFlow)
                    {
                        case DataFlow.Render:
                            playback.Add(entry);
                            break;
                        case DataFlow.Capture:
                            recording.Add(entry);
                            break;
                    }
                }
            }

            lock (DevicesLock)
            {
                AllDevices.ReplaceAll(all);
                PlaybackDevices.ReplaceAll(playback);
                RecordingDevices.ReplaceAll(recording);
            }
        }
        catch
        {
            DisposeOnAudioThread();
            throw;
        }
    }

    private void OnDeviceAdded(string deviceId)
    {
        AudioDeviceProxy.QueueOnAudioThread(() => AddDevice(deviceId));
    }

    private void OnDeviceRemoved(string deviceId)
    {
        AudioDeviceProxy.QueueOnAudioThread(() =>
        {
            if (_deviceEnumerator == null)
                return;

            lock (DevicesLock)
            {
                AllDevices.Remove(deviceId);
                PlaybackDevices.Remove(deviceId);
                RecordingDevices.Remove(deviceId);
            }
        });
    }

    private void OnDeviceStateChanged(string deviceId, DeviceState newState)
    {
        if (newState == DeviceState.Active)
            OnDeviceAdded(deviceId);
        else
            OnDeviceRemoved(deviceId);
    }

    private void AddDevice(string deviceId)
    {
        if (_deviceEnumerator == null)
            return;

        try
        {
            using var device = _deviceEnumerator.GetDevice(deviceId);
            if (device.State != DeviceState.Active)
                return;

            var name = device.FriendlyName;
            var devices = device.DataFlow == DataFlow.Render ? PlaybackDevices : RecordingDevices;
            lock (DevicesLock)
            {
                AllDevices.TryAdd(deviceId, name);
                devices.TryAdd(deviceId, name);
            }
        }
        catch (Exception e) when (e.HResult == unchecked((int)0x80070490))
        {
            // The endpoint may have disappeared while its notification was queued.
        }
    }

    public void Dispose()
    {
        AudioDeviceProxy.InvokeOnAudioThreadAsync(DisposeOnAudioThread).GetAwaiter().GetResult();
    }

    private void DisposeOnAudioThread()
    {
        _notifications?.Dispose();
        _notifications = null;
        _deviceEnumerator?.Dispose();
        _deviceEnumerator = null;
    }
}
