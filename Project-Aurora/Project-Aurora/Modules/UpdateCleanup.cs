using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AuroraRgb.Devices;
using AuroraRgb.Utils;

namespace AuroraRgb.Modules;

public sealed partial class UpdateCleanup : AuroraModule
{
    private readonly TaskCompletionSource _tcs = new();

    public Task Task => _tcs.Task;

    private const string Net10MigrationKey = "net10v1";
    private const string DmSingleFileKey = "DmSingleFile";

    protected override Task Initialize()
    {
        AutoStartUtils.GetAutostartTask(out _);
        if (!Global.Configuration.Migrations.Contains(Net10MigrationKey))
        {
            Net10V1Migration();
            Global.Configuration.Migrations.Add(Net10MigrationKey);
        }

        //TODO wait for RGB.NET v4
        if (false && !Global.Configuration.Migrations.Contains(DmSingleFileKey))
        {
            CleanOldDeviceManagerFiles();
            Global.Configuration.Migrations.Add(DmSingleFileKey);
        }
        CleanOldLogiDll();
        CleanLogs();
        CleanOldExe();
        
        _tcs.TrySetResult();
        return Task.CompletedTask;
    }

    private static void CleanOldLogiDll()
    {
        var logiDll = Path.Combine(Global.ExecutingDirectory, "LogitechLed.dll");
        if (File.Exists(logiDll))
            File.Delete(logiDll);
    }

    private static void CleanLogs()
    {
        var logFolder = Path.Combine(Global.AppDataDirectory, "Logs");

        var logFile = LogFileRegex();
        var files = from file in Directory.EnumerateFiles(logFolder)
            where logFile.IsMatch(Path.GetFileName(file))
            orderby File.GetCreationTime(file) descending
            select file;
        foreach (var file in files.Skip(8))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e)
            {
                Global.logger.Error(e, "Failed to delete log: {File}", file);
            }
        }
    }

    private static void CleanOldExe()
    {
        var oldExe = Path.Combine(Global.ExecutingDirectory, "Aurora.exe");
        if (File.Exists(oldExe))
        {
            File.Delete(oldExe);
        }
    }

    public override ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }

    private static void Net10V1Migration()
    {
        DeleteObsoleteFiles(Global.ExecutingDirectory, EmbeddedResource_Resources.net10_extra_files_txt.ReadAllText());
    }

    private static void CleanOldDeviceManagerFiles()
    {
        // kill DM process
        var process = Process.GetProcessesByName(DeviceManager.DeviceManagerProcess).FirstOrDefault();
        process?.Kill(true);
        process?.WaitForExit();

        DeleteObsoleteFiles(DeviceManager.DeviceManagerFolder, EmbeddedResource_Resources.device_manager_extra_files_txt.ReadAllText());
    }

    private static void DeleteObsoleteFiles(string directory, string fileList)
    {
        var files = from line in fileList.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            let file = line.Trim()
            where !string.IsNullOrEmpty(file)
            select Path.Combine(directory, file);

        foreach (var file in files.Where(File.Exists))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e)
            {
                Global.logger.Error(e, "[UpdateCleanup] Failed to delete file: {File}", file);
            }
        }
    }

    [GeneratedRegex(".*\\.log")]
    private static partial Regex LogFileRegex();
}
