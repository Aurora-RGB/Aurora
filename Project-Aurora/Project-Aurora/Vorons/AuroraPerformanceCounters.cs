// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using CounterKey = AuroraRgb.Vorons.PerformanceCounterManager.CounterKey;

namespace AuroraRgb.Vorons;

internal static class AuroraPerformanceCounters
{
    private const string Category = "Aurora Internal";
    private const string Received = "Bytes Received/sec";
    private const string Sent = "Bytes Sent/sec";
    private const string Total = "Bytes Total/sec";
    private const string Bandwidth = "Current Bandwidth";

    internal static Dictionary<CounterKey, Func<float>> Create()
    {
        var counters = new Dictionary<CounterKey, Func<float>>();
        var systemDisk = new Lazy<Func<float>>(() =>
        {
            var root = Path.GetPathRoot(Environment.SystemDirectory);
            return root is { Length: >= 2 }
                ? PerformanceCounterManager.GetSystemPerformanceCounter(new CounterKey("LogicalDisk", "% Disk Time", root[..2]))
                : static () => 0;
        });
        Register("System Disk", "% Usage", () => systemDisk.Value());

        var adapter = new Lazy<string?>(GetDefaultAdapterName);
        var received = GetNetworkCounter(Received);
        var sent = GetNetworkCounter(Sent);
        var total = GetNetworkCounter(Total);
        var bandwidth = GetNetworkCounter(Bandwidth);

        Register("Default Network", Received, () => received.Value());
        Register("Default Network", Sent, () => sent.Value());
        Register("Default Network", Total, () => total.Value());
        Register("Default Network", Bandwidth, () => bandwidth.Value());
        Register("Default Network", "% Network Total Usage", () =>
        {
            var bytes = total.Value();
            var linkSpeed = bandwidth.Value();
            return linkSpeed > 0 ? bytes * 100 / linkSpeed : 0;
        });

        var hasNvidiaGpu = NvidiaGpuCounters.Register(Register);
        AtiGpuCounters.Register(Register, includeDefault: !hasNvidiaGpu);
        return counters;

        void Register(string counter, string instance, Func<float> sample) =>
            counters.Add(new CounterKey(Category, counter, instance), sample);

        Lazy<Func<float>> GetNetworkCounter(string name) => new(() =>
            adapter.Value is { } adapterName
                ? PerformanceCounterManager.GetSystemPerformanceCounter(new CounterKey("Network Adapter", name, adapterName))
                : static () => 0);
    }

    private static string? GetDefaultAdapterName()
    {
        using var client = new UdpClient(Dns.GetHostName(), 1);
        if (client.Client.LocalEndPoint is not IPEndPoint endpoint)
        {
            return null;
        }

        return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(adapter =>
            adapter.OperationalStatus == OperationalStatus.Up &&
            adapter.GetIPProperties().UnicastAddresses.Any(address => address.Address.Equals(endpoint.Address)))?.Name;
    }

    internal static bool TryLoadDriver(string name, out nint library) =>
        NativeLibrary.TryLoad(name, typeof(AuroraPerformanceCounters).Assembly, DllImportSearchPath.System32, out library);

    internal static T? GetExport<T>(nint library, string name) where T : Delegate =>
        NativeLibrary.TryGetExport(library, name, out var address)
            ? Marshal.GetDelegateForFunctionPointer<T>(address)
            : null;
}
