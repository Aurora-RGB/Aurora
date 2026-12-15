// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using AuroraRgb.Modules;
using AuroraRgb.Utils;

namespace AuroraRgb.Vorons;

internal sealed class PingEffectRequest(string defaultHost, string perAppHosts)
{
    private readonly Dictionary<string, string> _hostsPerApplication = ParseHosts(perAppHosts);
    private Task<PingReply?>? _request;

    internal long StartedAt { get; private set; }
    internal bool IsComplete => _request?.IsCompleted == true;
    internal PingReply? Reply => _request is { IsCompletedSuccessfully: true } request ? request.Result : null;

    internal void Start()
    {
        StartedAt = Time.GetMillisecondsSinceEpoch();
        _request = Task.Run(SendAsync);
    }

    private async Task<PingReply?> SendAsync()
    {
        try
        {
            var host = ChooseHost();
            if (string.IsNullOrWhiteSpace(host))
            {
                return null;
            }

            using var ping = new Ping();
            return await ping.SendPingAsync(host).ConfigureAwait(false);
        }
        catch (PingException)
        {
            return null;
        }
        catch (Exception exception)
        {
            Global.logger.Error(exception, "Ping effect request failed for default host {DefaultHost}", defaultHost);
            return null;
        }
    }

    private string ChooseHost()
    {
        var monitor = ProcessesModule.ActiveProcessMonitor;
        if (_hostsPerApplication.Count == 0 || !monitor.IsCompletedSuccessfully)
        {
            return defaultHost;
        }

        var activeProcess = monitor.Result;
        var processName = Path.GetFileName(activeProcess.ProcessName);
        if (_hostsPerApplication.TryGetValue(processName, out var host) ||
            _hostsPerApplication.TryGetValue(activeProcess.ProcessTitle, out host))
        {
            return host;
        }

        return defaultHost;
    }

    private static Dictionary<string, string> ParseHosts(string perAppHosts)
    {
        var hosts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in perAppHosts.Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = entry.LastIndexOf('@');
            if (separator <= 0)
            {
                continue;
            }

            var app = entry[..separator].Trim();
            var host = entry[(separator + 1)..].Trim();
            if (app.Length > 0 && host.Length > 0)
            {
                hosts[app] = host;
            }
        }

        return hosts;
    }
}
