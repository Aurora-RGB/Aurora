// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) 2009-2012 Michael Möller <mmoeller@openhardwaremonitor.org>
// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace AuroraRgb.Vorons;

internal sealed partial class AtiGpuCounters(nint library)
{
    private const int Success = 0;
    private const int AtiVendorId = 0x1002;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint AllocateMemory(int size);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int CreateControl(AllocateMemory allocateMemory, int connectedAdaptersOnly);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int DestroyControl();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetAdapterCount(out int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetAdapterInfo(nint info, int size);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadActivity(int adapter, ref Activity activity);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadTemperature(int adapter, int controller, ref Temperature temperature);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadFanSpeed(int adapter, int controller, ref FanSpeed speed);

    private static readonly AllocateMemory MemoryAllocator = Marshal.AllocHGlobal;

    private readonly ReadActivity? _readActivity =
        AuroraPerformanceCounters.GetExport<ReadActivity>(library, "ADL_Overdrive5_CurrentActivity_Get");

    private readonly ReadTemperature? _readTemperature =
        AuroraPerformanceCounters.GetExport<ReadTemperature>(library, "ADL_Overdrive5_Temperature_Get");

    private readonly ReadFanSpeed? _readFanSpeed =
        AuroraPerformanceCounters.GetExport<ReadFanSpeed>(library, "ADL_Overdrive5_FanSpeed_Get");

    internal static void Register(Action<string, string, Func<float>> register, bool includeDefault)
    {
        if (!TryRegister("atiadlxx.dll", register, includeDefault))
        {
            TryRegister("atiadlxy.dll", register, includeDefault);
        }
    }

    private static bool TryRegister(string driver, Action<string, string, Func<float>> register, bool includeDefault)
    {
        if (!AuroraPerformanceCounters.TryLoadDriver(driver, out var library))
        {
            return false;
        }

        // Registered samples use this driver for the lifetime of the process.
        var keepLoaded = false;
        try
        {
            var create = AuroraPerformanceCounters.GetExport<CreateControl>(library, "ADL_Main_Control_Create");
            var getCount = AuroraPerformanceCounters.GetExport<GetAdapterCount>(library, "ADL_Adapter_NumberOfAdapters_Get");
            var getInfo = AuroraPerformanceCounters.GetExport<GetAdapterInfo>(library, "ADL_Adapter_AdapterInfo_Get");
            if (create is null || getCount is null || getInfo is null || create(MemoryAllocator, 1) != Success)
            {
                return false;
            }

            try
            {
                var adapters = GetAdapters(getCount, getInfo);
                if (adapters.Count == 0)
                {
                    return false;
                }

                var counters = new AtiGpuCounters(library);
                for (var index = 0; index < adapters.Count; index++)
                {
                    counters.RegisterAdapter(register, adapters[index], $"AtiGpu #{index}", false);
                }

                if (includeDefault)
                {
                    counters.RegisterAdapter(register, adapters[0], "GPU", true);
                }

                keepLoaded = true;
                return true;
            }
            finally
            {
                if (!keepLoaded)
                {
                    AuroraPerformanceCounters.GetExport<DestroyControl>(library, "ADL_Main_Control_Destroy")?.Invoke();
                }
            }
        }
        finally
        {
            if (!keepLoaded)
            {
                NativeLibrary.Free(library);
            }
        }
    }

    private static List<int> GetAdapters(GetAdapterCount getCount, GetAdapterInfo getInfo)
    {
        var adapters = new List<int>();
        if (getCount(out var count) != Success || count <= 0)
        {
            return adapters;
        }

        var adapterSize = Marshal.SizeOf<AdapterInfo>();
        var bufferSize = checked(count * adapterSize);
        var buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            if (getInfo(buffer, bufferSize) != Success)
            {
                return adapters;
            }

            var addresses = new HashSet<(int Bus, int Device)>();
            for (var index = 0; index < count; index++)
            {
                var adapter = Marshal.PtrToStructure<AdapterInfo>(buffer + index * adapterSize);
                if (adapter.Udid is { Length: > 0 } udid &&
                    GetVendorId(udid, adapter.VendorId) == AtiVendorId &&
                    addresses.Add((adapter.BusNumber, adapter.DeviceNumber)))
                {
                    adapters.Add(adapter.AdapterIndex);
                }
            }

            return adapters;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static int GetVendorId(string udid, int vendorId)
    {
        // ADL can report an incorrect vendor ID on Windows.
        var match = WindowsVendorId().Match(udid);
        return match.Success ? int.Parse(match.Groups[1].ValueSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture) : vendorId;
    }

    [GeneratedRegex("PCI_VEN_([A-Fa-f0-9]{1,4})&")]
    private static partial Regex WindowsVendorId();

    private void RegisterAdapter(Action<string, string, Func<float>> register, int adapter, string name, bool isDefault)
    {
        register(name, "FanRpm", () => GetFanSpeed(adapter, FanSpeedType.Rpm));
        register(name, "% FanUsage", () => GetFanSpeed(adapter, FanSpeedType.Percent));
        register(name, "Temperature", () => GetTemperature(adapter));
        register(name, "Core Clock", () => Math.Max(0, GetActivity(adapter).EngineClock) * 0.01f);
        register(name, "Memory Clock", () => Math.Max(0, GetActivity(adapter).MemoryClock) * 0.01f);
        register(name, isDefault ? "% Load" : "% Load Core", () => Math.Min(GetActivity(adapter).ActivityPercent, 100));

        if (!isDefault)
        {
            register(name, "Core Voltage", () => Math.Max(0, GetActivity(adapter).Vddc) * 0.001f);
        }
    }

    private Activity GetActivity(int adapter)
    {
        var activity = new Activity { Size = Marshal.SizeOf<Activity>() };
        return _readActivity?.Invoke(adapter, ref activity) == Success ? activity : default;
    }

    private float GetTemperature(int adapter)
    {
        var temperature = new Temperature { Size = Marshal.SizeOf<Temperature>() };
        return _readTemperature?.Invoke(adapter, 0, ref temperature) == Success ? temperature.Value * 0.001f : 0;
    }

    private int GetFanSpeed(int adapter, FanSpeedType speedType)
    {
        var speed = new FanSpeed { Size = Marshal.SizeOf<FanSpeed>(), SpeedType = speedType };
        return _readFanSpeed?.Invoke(adapter, 0, ref speed) == Success ? speed.Value : 0;
    }

    private enum FanSpeedType
    {
        Percent = 1,
        Rpm = 2
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct AdapterInfo
    {
        private const int PathLength = 256;

        public int Size;
        public int AdapterIndex;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = PathLength)]
        public string? Udid;
        public int BusNumber;
        public int DeviceNumber;
        public int FunctionNumber;
        public int VendorId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = PathLength)]
        public string? AdapterName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = PathLength)]
        public string? DisplayName;
        public int Present;
        public int Exists;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = PathLength)]
        public string? DriverPath;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = PathLength)]
        public string? DriverPathExtension;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = PathLength)]
        public string? PnpString;
        public int OsDisplayIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Activity
    {
        public int Size;
        public int EngineClock;
        public int MemoryClock;
        public int Vddc;
        public int ActivityPercent;
        public int CurrentPerformanceLevel;
        public int CurrentBusSpeed;
        public int CurrentBusLanes;
        public int MaximumBusLanes;
        public int Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Temperature
    {
        public int Size;
        public int Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FanSpeed
    {
        public int Size;
        public FanSpeedType SpeedType;
        public int Value;
        public int Flags;
    }
}
