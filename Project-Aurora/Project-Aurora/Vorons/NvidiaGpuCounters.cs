// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) 2009-2012 Michael Möller <mmoeller@openhardwaremonitor.org>
// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace AuroraRgb.Vorons;

internal sealed class NvidiaGpuCounters(NvidiaGpuCounters.QueryInterface queryInterface)
{
    private const int Success = 0;
    private const int MaxPhysicalGpus = 64;
    private const int MaxThermalSensors = 3;
    private const int MaxClocks = 0x120;
    private const int MaxPStates = 8;
    private const int MaxUsages = 33;
    private const int MaxCoolers = 20;
    private const int MemoryValueCount = 5;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate nint QueryInterface(uint id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Initialize();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EnumerateGpus([Out] nint[] gpus, out int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EnumerateDisplays(int index, ref nint display);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetGpusFromDisplay(nint display, [Out] nint[] gpus, out uint count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetTachReading(nint gpu, out int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadThermalSettings(nint gpu, int target, ref ThermalSettings settings);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadPStates(nint gpu, ref PStates states);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadUsages(nint gpu, ref Usages usages);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadClocks(nint gpu, ref Clocks clocks);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadCoolerSettings(nint gpu, int index, ref CoolerSettings settings);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadMemoryInfo(nint display, ref MemoryInfo memoryInfo);

    private readonly GetTachReading? _getTachReading = Query<GetTachReading>(queryInterface, 0x5F608315);
    private readonly ReadThermalSettings? _readThermalSettings = Query<ReadThermalSettings>(queryInterface, 0xE3640A56);
    private readonly ReadPStates? _readPStates = Query<ReadPStates>(queryInterface, 0x60DED2ED);
    private readonly ReadUsages? _readUsages = Query<ReadUsages>(queryInterface, 0x189A1FDF);
    private readonly ReadClocks? _readClocks = Query<ReadClocks>(queryInterface, 0x1BD69F49);
    private readonly ReadCoolerSettings? _readCoolerSettings = Query<ReadCoolerSettings>(queryInterface, 0xDA141340);
    private readonly ReadMemoryInfo? _readMemoryInfo = Query<ReadMemoryInfo>(queryInterface, 0x774AA982);

    internal static bool Register(Action<string, string, Func<float>> register)
    {
        var driver = Environment.Is64BitProcess ? "nvapi64.dll" : "nvapi.dll";
        if (!AuroraPerformanceCounters.TryLoadDriver(driver, out var library))
        {
            return false;
        }

        // Registered samples use this driver for the lifetime of the process.
        var initialized = false;
        try
        {
            var query = AuroraPerformanceCounters.GetExport<QueryInterface>(library, "nvapi_QueryInterface");
            if (query is null || Query<Initialize>(query, 0x0150E828)?.Invoke() != Success)
            {
                return false;
            }

            initialized = true;
            var enumerateGpus = Query<EnumerateGpus>(query, 0xE5AC921F);
            var gpus = new nint[MaxPhysicalGpus];
            if (enumerateGpus is null || enumerateGpus(gpus, out var count) != Success || count <= 0)
            {
                return false;
            }

            var displays = GetDisplayHandles(query);
            var counters = new NvidiaGpuCounters(query);
            for (var index = 0; index < count && index < gpus.Length; index++)
            {
                var gpu = gpus[index];
                displays.TryGetValue(gpu, out var display);
                counters.RegisterAdapter(register, gpu, display, $"NvidiaGpu #{index}", false);
            }

            counters.RegisterAdapter(register, gpus[0], 0, "GPU", true);
            return true;
        }
        finally
        {
            if (!initialized)
            {
                NativeLibrary.Free(library);
            }
        }
    }

    private static Dictionary<nint, nint> GetDisplayHandles(QueryInterface query)
    {
        var displays = new Dictionary<nint, nint>();
        var enumerateDisplays = Query<EnumerateDisplays>(query, 0x9ABDD40D);
        var getGpusFromDisplay = Query<GetGpusFromDisplay>(query, 0x34EF9506);
        if (enumerateDisplays is null || getGpusFromDisplay is null)
        {
            return displays;
        }

        var gpus = new nint[MaxPhysicalGpus];
        for (var index = 0; ; index++)
        {
            nint display = 0;
            if (enumerateDisplays(index, ref display) != Success)
            {
                break;
            }

            if (getGpusFromDisplay(display, gpus, out var count) != Success)
            {
                continue;
            }

            for (var gpuIndex = 0; gpuIndex < count && gpuIndex < gpus.Length; gpuIndex++)
            {
                displays.TryAdd(gpus[gpuIndex], display);
            }
        }

        return displays;
    }

    private void RegisterAdapter(Action<string, string, Func<float>> register, nint gpu, nint display, string name, bool isDefault)
    {
        register(name, "FanRpm", () => GetFanRpm(gpu));
        register(name, "% FanUsage", () => GetFanPercent(gpu));

        if (isDefault)
        {
            register(name, "Temperature", () => GetTemperature(gpu, ThermalTarget.Gpu));
            register(name, "Core Clock", () => GetClock(gpu, ClockType.Core));
            register(name, "Memory Clock", () => GetClock(gpu, ClockType.Memory));
            register(name, "% Load", () => GetUsage(gpu, UsageType.Core));
            return;
        }

        register(name, "Temperature Board", () => GetTemperature(gpu, ThermalTarget.Board));
        register(name, "Temperature GPU", () => GetTemperature(gpu, ThermalTarget.Gpu));
        register(name, "Temperature Memory", () => GetTemperature(gpu, ThermalTarget.Memory));
        register(name, "Temperature Power Supply", () => GetTemperature(gpu, ThermalTarget.PowerSupply));

        register(name, "Clock Core", () => GetClock(gpu, ClockType.Core));
        register(name, "Clock Memory", () => GetClock(gpu, ClockType.Memory));
        register(name, "Clock Shader", () => GetClock(gpu, ClockType.Shader));

        register(name, "% Load Core", () => GetUsage(gpu, UsageType.Core));
        register(name, "% Load Memory Controller", () => GetUsage(gpu, UsageType.MemoryController));
        register(name, "% Load Video Engine", () => GetUsage(gpu, UsageType.VideoEngine));

        register(name, "Memory Free", () => ReadMemory(display).Free / 1024f);
        register(name, "Memory Used", () => ReadMemory(display).Used / 1024f);
        register(name, "Memory Total", () => ReadMemory(display).Total / 1024f);
        register(name, "% Memory Usage", () =>
        {
            var memory = ReadMemory(display);
            return memory.Total > 0 ? 100f * memory.Used / memory.Total : 0;
        });
    }

    private int GetFanRpm(nint gpu) =>
        _getTachReading is not null && _getTachReading(gpu, out var value) == Success ? value : 0;

    private int GetFanPercent(nint gpu)
    {
        var settings = new CoolerSettings
        {
            Version = Version<CoolerSettings>(2),
            Coolers = new Cooler[MaxCoolers]
        };
        return _readCoolerSettings?.Invoke(gpu, 0, ref settings) == Success ? settings.Coolers[0].CurrentLevel : 0;
    }

    private uint GetTemperature(nint gpu, ThermalTarget target)
    {
        var settings = new ThermalSettings
        {
            Version = Version<ThermalSettings>(1),
            Count = MaxThermalSensors,
            Sensors = new Sensor[MaxThermalSensors]
        };

        if (_readThermalSettings?.Invoke(gpu, (int)ThermalTarget.All, ref settings) != Success)
        {
            return 0;
        }

        for (var index = 0; index < settings.Count && index < settings.Sensors.Length; index++)
        {
            var sensor = settings.Sensors[index];
            if (sensor.Target == target)
            {
                return sensor.CurrentTemperature;
            }
        }
        return 0;
    }

    private float GetUsage(nint gpu, UsageType type)
    {
        var states = new PStates
        {
            Version = Version<PStates>(1),
            States = new PState[MaxPStates]
        };
        if (_readPStates?.Invoke(gpu, ref states) == Success)
        {
            var state = states.States[(int)type];
            return state.Present != 0 ? state.Percentage : 0;
        }

        var usages = new Usages
        {
            Version = Version<Usages>(1),
            Values = new uint[MaxUsages]
        };
        return _readUsages?.Invoke(gpu, ref usages) == Success ? usages.Values[2 + 4 * (int)type] : 0;
    }

    private float GetClock(nint gpu, ClockType type)
    {
        var clocks = new Clocks
        {
            Version = Version<Clocks>(2),
            Values = new uint[MaxClocks]
        };
        if (_readClocks?.Invoke(gpu, ref clocks) != Success)
        {
            return 0;
        }

        var values = clocks.Values;
        return type switch
        {
            ClockType.Core => values[30] != 0 ? values[30] * 0.0005f : values[0] * 0.001f,
            ClockType.Memory => values[8] * 0.001f,
            ClockType.Shader => (values[30] != 0 ? values[30] : values[14]) * 0.001f,
            _ => 0
        };
    }

    private (uint Free, uint Used, uint Total) ReadMemory(nint display)
    {
        var memory = new MemoryInfo
        {
            Version = Version<MemoryInfo>(2),
            Values = new uint[MemoryValueCount]
        };
        if (_readMemoryInfo?.Invoke(display, ref memory) != Success)
        {
            return default;
        }

        var total = memory.Values[0];
        var free = memory.Values[4];
        return (free, total - Math.Min(total, free), total);
    }

    private static T? Query<T>(QueryInterface query, uint id) where T : Delegate
    {
        var address = query(id);
        return address != 0 ? Marshal.GetDelegateForFunctionPointer<T>(address) : null;
    }

    private static uint Version<T>(uint revision) where T : struct => (revision << 16) | (uint)Marshal.SizeOf<T>();

    private enum ThermalTarget
    {
        Gpu = 1,
        Memory = 2,
        PowerSupply = 4,
        Board = 8,
        All = 15
    }

    private enum UsageType
    {
        Core,
        MemoryController,
        VideoEngine
    }

    private enum ClockType
    {
        Core,
        Memory,
        Shader
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct Sensor
    {
        public int Controller;
        public uint DefaultMinTemperature;
        public uint DefaultMaxTemperature;
        public uint CurrentTemperature;
        public ThermalTarget Target;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct ThermalSettings
    {
        public uint Version;
        public uint Count;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxThermalSensors)]
        public Sensor[] Sensors;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct PState
    {
        public int Present;
        public int Percentage;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct PStates
    {
        public uint Version;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxPStates)]
        public PState[] States;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct Usages
    {
        public uint Version;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxUsages)]
        public uint[] Values;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct Clocks
    {
        public uint Version;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxClocks)]
        public uint[] Values;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct Cooler
    {
        public int Type;
        public int Controller;
        public int DefaultMin;
        public int DefaultMax;
        public int CurrentMin;
        public int CurrentMax;
        public int CurrentLevel;
        public int DefaultPolicy;
        public int CurrentPolicy;
        public int Target;
        public int ControlType;
        public int Active;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct CoolerSettings
    {
        public uint Version;
        public uint Count;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxCoolers)]
        public Cooler[] Coolers;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct MemoryInfo
    {
        public uint Version;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MemoryValueCount)]
        public uint[] Values;
    }
}
