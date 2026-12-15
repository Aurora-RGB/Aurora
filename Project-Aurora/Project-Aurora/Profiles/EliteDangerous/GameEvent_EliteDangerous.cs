using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml;
using AuroraRgb.Modules;
using AuroraRgb.Profiles.EliteDangerous.GSI;
using AuroraRgb.Profiles.EliteDangerous.GSI.Nodes;
using AuroraRgb.Profiles.EliteDangerous.GSI.Nodes.Journal;
using AuroraRgb.Profiles.EliteDangerous.Helpers;
using AuroraRgb.Profiles.Generic;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.EliteDangerous;

public class GameEvent_EliteDangerous : GameEvent_Generic
{
    private readonly DelayedMethodCaller _delayedFileRead = new(1);
    private FileSystemWatcher? _bindWatcher, _newJournalWatcher;

    private string? _currentBindFile, _currentJournalFile;
    private readonly FileWatcher _statusFileWatcher;
    private FileWatcher? _journalFileWatcher;

    private readonly JsonSerializerSettings _journalSerializerSettings = new()
    {
        Converters = [new JournalEventJsonConverter()]
    };

    public GameEvent_EliteDangerous(Application application) : base(application)
    {
        _statusFileWatcher = new FileWatcher(EliteConfig.StatusFile, FileWatcher.ReadMode.FULL, StatusReadCallback);
    }

    private void StatusReadCallback(int lineNumber, string lineValue)
    {
        if (string.IsNullOrEmpty(lineValue)) return;

        var trimmed = lineValue.Split(Environment.NewLine).FirstOrDefault();
        if (trimmed == null) return;
        var status = JsonConvert.DeserializeObject<Status>(trimmed);
        if (status == null) return;

        UpdateStatus(status);
    }

    private void UpdateStatus(Status newStatus)
    {
        if (GameState is not GameState_EliteDangerous state) return;
        var status = state.Status;

        status.timestamp = newStatus.timestamp;
        status.@event = newStatus.@event;
        status.Flags = newStatus.Flags;
        status.Pips = newStatus.Pips;
        status.FireGroup = newStatus.FireGroup;
        status.GuiFocus = newStatus.GuiFocus;
        status.Fuel = newStatus.Fuel;
        status.Cargo = newStatus.Cargo;
    }

    private void JournalReadCallback(int lineNumber, string lineValue)
    {
        try
        {
            var newEvent = JsonConvert.DeserializeObject<JournalEvent>(lineValue, _journalSerializerSettings);
            if (newEvent != null && GameState is GameState_EliteDangerous state)
            {
                //If the event is known, do something with it
                state.Journal.ProcessEvent(newEvent);
            }
        }
        catch (JsonSerializationException e)
        {
            Global.logger.Error(e, "Error deserializing Journal event in {Journal} at line {LineNo}\n{Line}",
                _currentJournalFile, lineNumber, lineValue);
        }
    }

    private void WatchJournalFile()
    {
        StopWatchingJournalFile();
        if (_currentJournalFile == null) return;
        _journalFileWatcher = new FileWatcher(_currentJournalFile, FileWatcher.ReadMode.TAIL_END, JournalReadCallback);
        _journalFileWatcher.Start();
    }

    private void StopWatchingJournalFile()
    {
        if (_journalFileWatcher == null) return;
        _journalFileWatcher.Stop();
        _journalFileWatcher = null;
    }

    private void ReadAllJournalFiles()
    {
        if (!Directory.Exists(EliteConfig.JournalApiDir) || GameState is not GameState_EliteDangerous state)
        {
            return;
        }
            
        var journal = state.Journal;
        journal.initialJournalRead = true;
        try
        {
            foreach (var logFile in Directory.GetFiles(EliteConfig.JournalApiDir, "*.log")
                         .OrderBy(p => new FileInfo(p).CreationTime))
            {
                _currentJournalFile = logFile;
                FileWatcher.ReadFileLines(logFile, JournalReadCallback);
            }
        }
        finally
        {
            journal.initialJournalRead = false;
        }
    }

    private void SwitchToNewJournalFile(object? sender, FileSystemEventArgs e)
    {
        if (_currentJournalFile == null || _currentJournalFile.Equals(e.FullPath))
        {
            return;
        }
            
        var currentInfo = new FileInfo(_currentJournalFile);
        var newInfo = new FileInfo(e.FullPath);

        if (newInfo.LastWriteTime <= currentInfo.LastWriteTime) return;
        Global.logger.Information("A newer journal file was created: {Path}", e.FullPath);
        _currentJournalFile = e.FullPath;
        FileWatcher.ReadFileLines(_currentJournalFile, JournalReadCallback);
        WatchJournalFile();
    }
        
    private void OnNewJournalFile(object? sender, FileSystemEventArgs e)
    {
        /*
         * This event can fire multiple times in a row. We need to make sure to read the file only after
         * the last event is fired to avoid running into a locked file
         */
        _delayedFileRead.CallMethod(() => SwitchToNewJournalFile(sender, e));
    }

    private void WatchNewJournalFiles()
    {
        StopWatchingNewJournalFiles();
        if (!Directory.Exists(EliteConfig.JournalApiDir)) return;
        _newJournalWatcher = new FileSystemWatcher
        {
            Path = EliteConfig.JournalApiDir,
            NotifyFilter = NotifyFilters.LastWrite,
            Filter = "*.log",
            EnableRaisingEvents = true
        };
        _newJournalWatcher.Changed += OnNewJournalFile;
    }

    private void StopWatchingNewJournalFiles()
    {
        if (_newJournalWatcher == null) return;
        _newJournalWatcher.Dispose();
        _newJournalWatcher = null;
    }

    private void WatchBindFiles()
    {
        StopWatchingBindFiles();
        if (!Directory.Exists(EliteConfig.BindingsDir)) return;
        _bindWatcher = new FileSystemWatcher
        {
            Path = EliteConfig.BindingsDir,
            NotifyFilter = NotifyFilters.LastWrite,
            EnableRaisingEvents = true
        };
        _bindWatcher.Changed += OnBindsFileChanged;
    }

    private void StopWatchingBindFiles()
    {
        if (_bindWatcher == null) return;
        _bindWatcher.Dispose();
        _bindWatcher = null;
    }

    private void OnBindsFileChanged(object? sender, FileSystemEventArgs e)
    {
        /*
         * This event can fire multiple times in a row. We need to make sure to read the file only after
         * the last event is fired to avoid running into a locked file
         */
        _delayedFileRead.CallMethod(ReadBindFiles);
    }

    private void ReadBindFiles()
    {
        if (!File.Exists(EliteConfig.BindingsPresetFile)) return;
        var currentBindPrefix = File.ReadAllText(EliteConfig.BindingsPresetFile).Split("\n");
        if (currentBindPrefix.Length < 2) return;
        var bindPrefix = currentBindPrefix[1].Trim();
        _currentBindFile = SearchForBindsFile(EliteConfig.BindingsDir, bindPrefix);

        if (_currentBindFile == null)
        {
            Global.logger.Error("Custom binds not found. Should check default directory");
            var settings = Application.Settings as EliteDangerousSettings;
            var currentGamePath = settings?.GamePath;
            var defaultBindsDirectory = GetDefaultBindsDirectoryFromGamePath(currentGamePath);
            if (defaultBindsDirectory == null)
            {
                using var active = GetActiveProcess();
                currentGamePath = active.MainModule?.FileName;
                defaultBindsDirectory = GetDefaultBindsDirectoryFromGamePath(currentGamePath);

                Global.logger.Information("Game process path: {Path}", currentGamePath);
                Global.logger.Information("Directory from process path: {Directory}", defaultBindsDirectory);
            }

            if (defaultBindsDirectory != null)
            {
                if (settings is not null && currentGamePath is not null)
                    settings.GamePath = currentGamePath;

                _currentBindFile = SearchForBindsFile(defaultBindsDirectory, bindPrefix);
                if (_currentBindFile != null)
                {
                    Global.logger.Information("Found default binds file: {File}", _currentBindFile);
                }
            }
        }

        if (_currentBindFile is { } bindFile)
        {
            ParseBindFile(bindFile);
        }
        else
        {
            Global.logger.Error("Binds not found: {Prefix}", currentBindPrefix);
        }
    }

    private static string? GetDefaultBindsDirectoryFromGamePath(string? gamePath)
    {
        if (!File.Exists(gamePath) || Path.GetDirectoryName(gamePath) is not { } gameDirectory) return null;
        var bindsDirectory = Path.Combine(gameDirectory, "ControlSchemes");
        return Directory.Exists(bindsDirectory) ? bindsDirectory : null;
    }

    private static string? SearchForBindsFile(string directory, string filePrefix)
    {
        return Directory.GetFiles(directory, filePrefix + "*.binds").LastOrDefault()
            ?? Directory.GetFiles(directory, filePrefix + ".binds").LastOrDefault();
    }

    private void ParseBindFile(string bindFile)
    {
        Global.logger.Error("Current bind file: {File}", bindFile);

        HashSet<string> modifierKeys = new();

        Dictionary<string, Bind> commandToBind = new();
        Dictionary<Bind, string> bindToCommand = new();

        var doc = new XmlDocument();
        try
        {
            doc.Load(bindFile);
            if (doc.DocumentElement is not { } root) return;
            var commands = root.ChildNodes;
            foreach (XmlNode command in commands)
            {
                var bind = new Bind(command.Name);
                foreach (XmlNode xmlMapping in command.ChildNodes)
                {
                    if (xmlMapping.Name != "Primary" && xmlMapping.Name != "Secondary") continue;
                    if (xmlMapping.Attributes?["Key"] is not { } key) continue;

                    var mapping = new Bind.Mapping();
                    if (xmlMapping.Attributes?["Device"]?.Value == "Keyboard")
                    {
                        mapping.SetKey(key.Value);
                    }

                    foreach (XmlNode property in xmlMapping.ChildNodes)
                    {
                        if (property.Name != "Modifier") continue;

                        if (property.Attributes?["Device"]?.Value == "Keyboard" &&
                            property.Attributes["Key"]?.Value is { Length: > 0 } modifierKey)
                        {
                            modifierKeys.Add(modifierKey);
                            mapping.AddModifier(modifierKey);
                        }
                    }

                    if (mapping.HasKey())
                    {
                        bind.AddMapping(mapping);
                    }
                }

                if (!bind.mappings.Any()) continue;
                commandToBind[command.Name] = bind;
                bindToCommand[bind] = command.Name;
            }
        }
        catch (FileNotFoundException)
        {
            Global.logger.Error("Error loading binds file: {File}", bindFile);
        }

        if (GameState is not GameState_EliteDangerous state) return;
        var controls = state.Controls;
        controls.modifierKeys = modifierKeys;
        controls.commandToBind = commandToBind;
        controls.bindToCommand = bindToCommand;
    }

    private Process GetActiveProcess()
    {
        return Process.GetProcessById(ProcessesModule.ActiveProcessMonitor.Result.ProcessId);
    }

    public override void OnStart()
    {
        ReadBindFiles();
        WatchBindFiles();
        _statusFileWatcher.Start();
        ReadAllJournalFiles();
        WatchJournalFile();
        WatchNewJournalFiles();
    }

    public override void OnStop()
    {
        StopWatchingNewJournalFiles();
        StopWatchingBindFiles();
        StopWatchingJournalFile();
        _statusFileWatcher.Stop();
    }

    public override void Dispose()
    {
        base.Dispose();

        _statusFileWatcher.Stop();
        _journalFileWatcher?.Stop();
    }
}