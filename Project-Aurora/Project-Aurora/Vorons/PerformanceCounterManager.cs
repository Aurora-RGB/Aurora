// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace AuroraRgb.Vorons;

internal static class PerformanceCounterManager
{
    private const int SamplingInterval = 1000;
    private const int SamplesBeforeIdle = 3;

    internal readonly record struct CounterKey(string Category, string Counter, string Instance);

    private static readonly Dictionary<CounterKey, Func<float>> InternalCounters = AuroraPerformanceCounters.Create();
    private static readonly Dictionary<CounterKey, Func<float>> WindowsCounters = new();
    private static readonly Lock WindowsCounterLock = new();
    private static readonly ConcurrentDictionary<CounterKey, IntervalPerformanceCounter> Counters = new();
    private static readonly ConcurrentDictionary<string, IntervalPerformanceCounter> ValueSources = new(StringComparer.Ordinal);

    private static readonly Lock SamplingLock = new();
    private static readonly HashSet<IntervalPerformanceCounter> ActiveCounters = [];
    private static readonly List<IntervalPerformanceCounter> CountersToSample = [];
    private static readonly Timer SamplingTimer = new(SampleCounters);
    private static bool _samplingScheduled;

    internal static IEnumerable<CounterKey> InternalRegisteredCounters => InternalCounters.Keys;

    internal static IntervalPerformanceCounter GetCounter(string source) => ValueSources.GetOrAdd(source, static text =>
    {
        if (text.Split('|', StringSplitOptions.TrimEntries) is not [var category, var counter, var instance])
        {
            throw new FormatException("A performance counter must use the format \"Category | Name | Instance\".");
        }

        return Counters.GetOrAdd(new CounterKey(category, counter, instance), static key =>
        {
            var sample = InternalCounters.TryGetValue(key, out var internalSample)
                ? internalSample
                : GetSystemPerformanceCounter(key);
            return new IntervalPerformanceCounter(key, sample);
        });
    });

    internal static Func<float> GetSystemPerformanceCounter(CounterKey key)
    {
        lock (WindowsCounterLock)
        {
            if (WindowsCounters.TryGetValue(key, out var sample))
            {
                return sample;
            }

            var counter = new PerformanceCounter(key.Category, key.Counter, key.Instance);
            sample = counter.NextValue;
            WindowsCounters.Add(key, sample);
            return sample;
        }
    }

    private static void SampleCounters(object? _)
    {
        var started = Environment.TickCount64;
        lock (SamplingLock)
        {
            CountersToSample.AddRange(ActiveCounters);
            ActiveCounters.RemoveWhere(static counter => --counter.SamplesRemaining == 0);
        }

        // A single, one-shot timer owns the sampling list. Reads can keep counters active during sampling.
        foreach (var counter in CountersToSample)
        {
            counter.Sample();
        }

        CountersToSample.Clear();
        lock (SamplingLock)
        {
            _samplingScheduled = ActiveCounters.Count > 0;
            if (!_samplingScheduled)
            {
                return;
            }

            var delay = (int)Math.Max(0, SamplingInterval - (Environment.TickCount64 - started));
            SamplingTimer.Change(delay, Timeout.Infinite);
        }
    }

    internal sealed class IntervalPerformanceCounter(CounterKey key, Func<float> newSample)
    {
        private sealed record CounterFrame(float PreviousValue, float CurrentValue, long Timestamp);
        private CounterFrame _lastFrame = new(0, 0, Environment.TickCount64);

        // Accessed under SamplingLock.
        internal int SamplesRemaining { get; set; }

        internal float GetValue()
        {
            lock (SamplingLock)
            {
                SamplesRemaining = SamplesBeforeIdle;
                ActiveCounters.Add(this);
                if (!_samplingScheduled)
                {
                    _samplingScheduled = true;
                    SamplingTimer.Change(0, Timeout.Infinite);
                }
            }

            var frame = Volatile.Read(ref _lastFrame);
            var elapsed = Math.Min(Environment.TickCount64 - frame.Timestamp, SamplingInterval);
            return frame.PreviousValue + (frame.CurrentValue - frame.PreviousValue) * elapsed / SamplingInterval;
        }

        internal void Sample()
        {
            try
            {
                var value = newSample();
                Volatile.Write(ref _lastFrame, new CounterFrame(_lastFrame.CurrentValue,
                    float.IsFinite(value) ? value : 0, Environment.TickCount64));
            }
            catch (Exception exception)
            {
                Global.logger.Error(exception, "Performance counter sampling failed for {Category}/{Counter}/{Instance}",
                    key.Category, key.Counter, key.Instance);
            }
        }
    }
}
