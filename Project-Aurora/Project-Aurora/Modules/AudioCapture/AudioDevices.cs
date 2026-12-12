using System;
using System.Collections.Generic;
using System.Linq;
using AuroraRgb.Utils;
using NAudio.CoreAudioApi;

namespace AuroraRgb.Modules.AudioCapture;

public sealed class AudioDevices : IDisposable
{
    public const string DefaultDeviceId = ""; // special ID to indicate the default device

    private readonly MMDeviceEnumerator _deviceEnumerator = new();
    private readonly MMDeviceNotificationClient _notifications;

    #region Init

    public AudioDevices()
    {
        _notifications = _deviceEnumerator.CreateNotificationClient();
        _notifications.DeviceAdded += (_, e) => OnDeviceAdded(e.DeviceId);
        _notifications.DeviceRemoved += (_, e) => OnDeviceRemoved(e.DeviceId);
        _notifications.DeviceStateChanged += (_, e) => OnDeviceStateChanged(e.DeviceId, e.NewState);
        RefreshDeviceLists();
    }

    // Refreshes both playback and recording devices lists.
    private void RefreshDeviceLists()
    {
        RefreshDeviceList(AllDevices, DataFlow.All);
        RefreshDeviceList(PlaybackDevices, DataFlow.Render);
        RefreshDeviceList(RecordingDevices, DataFlow.Capture);
    }

    // Updates the target list with the devices of the given dataflow type.
    private void RefreshDeviceList(ObservableConcurrentDictionary<string, string> target, DataFlow flow)
    {
        // Note: clear the target then repopulate it to make it easier for data binding. If we re-created this, we could not use {x:Static}.
        foreach (var key in target.Keys)
        {
            target.Remove(key);
        }
        target.Add(DefaultDeviceId, "Default"); // Add default device to to the top of the list
        foreach (var device in _deviceEnumerator.EnumerateAudioEndPoints(flow, DeviceState.Active)
                     .OrderBy(d => d.DeviceFriendlyName))
            target.Add(device.ID, device.FriendlyName);
    }

    #endregion

    #region Device Enumeration

    public static ObservableConcurrentDictionary<string, string> AllDevices { get; } = new();
    public static ObservableConcurrentDictionary<string, string> PlaybackDevices { get; } = new();
    public static ObservableConcurrentDictionary<string, string> RecordingDevices { get; } = new();

    public void OnDeviceAdded(string pwstrDeviceId)
    {
        var device = _deviceEnumerator.GetDevice(pwstrDeviceId);
        switch (device.DataFlow)
        {
            case DataFlow.Render:
                AddPlaybackDevice(device);
                break;
            case DataFlow.Capture:
                AddRecordingDevice(device);
                break;
        }
    }

    public void OnDeviceRemoved(string deviceId)
    {
        AllDevices.Remove(deviceId);
        PlaybackDevices.Remove(deviceId);
        RecordingDevices.Remove(deviceId);
    }

    public void OnDeviceStateChanged(string deviceId, DeviceState newState)
    {
        switch (newState)
        {
            case DeviceState.Active:
                var addedDevice = _deviceEnumerator.GetDevice(deviceId);
                switch (addedDevice?.DataFlow)
                {
                    case DataFlow.Render:
                        AddPlaybackDevice(addedDevice);
                        break;
                    case DataFlow.Capture:
                        AddRecordingDevice(addedDevice);
                        break;
                }
                addedDevice?.Dispose();
                break;
            case DeviceState.Disabled:
            case DeviceState.Unplugged:
                var removedDevice = _deviceEnumerator.GetDevice(deviceId);
                switch (removedDevice?.DataFlow)
                {
                    case DataFlow.Render:
                        RemovePlaybackDevice(removedDevice);
                        break;
                    case DataFlow.Capture:
                        RemoveRecordingDevice(removedDevice);
                        break;
                }
                removedDevice?.Dispose();
                break;
            case DeviceState.NotPresent:
                AllDevices.Remove(deviceId);
                RecordingDevices.Remove(deviceId);
                PlaybackDevices.Remove(deviceId);
                break;
        }
    }

    #endregion

    #region unused

    public void OnDefaultDeviceChanged(DataFlow flow, Role role, string? defaultDeviceId)
    {
        //unused
    }

    public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
    {
        //unused
    }

    #endregion

    #region List Manipulation

    private void AddPlaybackDevice(MMDevice device)
    {
        AllDevices.TryAdd(device.ID, device.FriendlyName);
        PlaybackDevices.TryAdd(device.ID, device.FriendlyName);
    }

    private void RemovePlaybackDevice(MMDevice device)
    {
        AllDevices.Remove(device.ID);
        PlaybackDevices.Remove(device.ID);
    }

    private void AddRecordingDevice(MMDevice device)
    {
        AllDevices.TryAdd(device.ID, device.FriendlyName);
        RecordingDevices.TryAdd(device.ID, device.FriendlyName);
    }

    private void RemoveRecordingDevice(MMDevice device)
    {
        AllDevices.Remove(device.ID);
        RecordingDevices.Remove(device.ID);
    }

    #endregion

    #region IDisposable Implementation

    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _notifications.Dispose();
        _deviceEnumerator.Dispose();
        _disposed = true;
    }

    #endregion
}
