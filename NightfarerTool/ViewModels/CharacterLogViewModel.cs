using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using NightfarerTool.Core;
using NightfarerTool.Interfaces;
using NightfarerTool.Models;
using NightfarerTool.Utilities;

namespace NightfarerTool.ViewModels;

public class CharacterLogViewModel : BaseViewModel
{
    #region Fields

    private readonly IChrInsService _chrInsService;
    private readonly Dictionary<uint, string> _npcParamNames;
    private HashSet<(long Handle, uint MapId, uint EntityId, uint NpcParamId)> _previousCharacters = new();
    private readonly HashSet<uint> _visibleNpcParamIds = new();
    private readonly HashSet<(uint EntityId, uint NpcParamId)> _visibleEntityIds = new();
    private DateTime _nextScan;
    private static readonly TimeSpan ScanInterval = TimeSpan.FromMilliseconds(250);

    #endregion

    #region Constructor

    public CharacterLogViewModel(IChrInsService chrInsService)
    {
        _chrInsService = chrInsService;
        _npcParamNames = DataLoader.GetSimpleDict("ParamEntries_NpcParam",
            value => uint.Parse(value, CultureInfo.InvariantCulture), value => value);
        ClearCommand = new DelegateCommand(ClearLog);
        PauseResumeCommand = new DelegateCommand(() => IsPaused = !IsPaused);
        CopyCommand = new DelegateCommand(CopyLog);
        ExportCommand = new DelegateCommand(ExportLog);
    }

    #endregion

    #region Commands

    public ICommand ClearCommand { get; }
    public ICommand PauseResumeCommand { get; }
    public ICommand CopyCommand { get; }
    public ICommand ExportCommand { get; }

    #endregion

    #region Properties

    public ObservableCollection<CharacterLogEntry> LogEntries { get; } = new();
    public ObservableCollection<CharacterLogEntry> VisibleLogEntries { get; } = new();

    private string _searchText = string.Empty;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                RebuildVisibleEntries();
        }
    }

    private bool _hideDuplicateNpcParamIds;

    public bool HideDuplicateNpcParamIds
    {
        get => _hideDuplicateNpcParamIds;
        set
        {
            if (SetProperty(ref _hideDuplicateNpcParamIds, value))
                RebuildVisibleEntries();
        }
    }

    private bool _hideDuplicateEntityIds;

    public bool HideDuplicateEntityIds
    {
        get => _hideDuplicateEntityIds;
        set
        {
            if (SetProperty(ref _hideDuplicateEntityIds, value))
                RebuildVisibleEntries();
        }
    }

    private bool _isPaused;

    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (!SetProperty(ref _isPaused, value))
                return;
            OnPropertyChanged(nameof(PauseResumeText));
        }
    }

    public string PauseResumeText => IsPaused ? "Resume" : "Pause";

    private int _logLimit = 4000;

    public int LogLimit
    {
        get => _logLimit;
        set
        {
            if (!SetProperty(ref _logLimit, Math.Max(1, value)))
                return;
            TrimLog();
        }
    }

    #endregion

    #region Public Methods

    public void RefreshCharacters()
    {
        if (IsPaused || DateTime.UtcNow < _nextScan)
            return;
        _nextScan = DateTime.UtcNow + ScanInterval;
        var currentCharacters = new HashSet<(long Handle, uint MapId, uint EntityId, uint NpcParamId)>();
        var additions = new List<CharacterLogEntry>();
        foreach (var entry in _chrInsService.GetNearbyChrInsEntries())
        {
            nint chrIns = entry.ChrIns;
            uint mapId = _chrInsService.GetBlockId(chrIns);
            uint entityId = _chrInsService.GetEntityId(chrIns);
            uint npcParamId = _chrInsService.GetNpcParamId(chrIns);
            long handle = _chrInsService.GetHandleByChrIns(chrIns);
            var key = (handle, mapId, entityId, npcParamId);
            if (!currentCharacters.Add(key) || _previousCharacters.Contains(key))
                continue;
            var row = new CharacterLogEntry
            {
                MapId = string.Format(CultureInfo.InvariantCulture, "m{0:D2}_{1:D2}_{2:D2}_{3:D2}", mapId >> 24,
                    (mapId >> 16) & 0xFF, (mapId >> 8) & 0xFF, mapId & 0xFF),
                EntityId = entityId,
                NpcParamId = npcParamId,
                NpcParamName = npcParamId == 0
                    ? "Player"
                    : _npcParamNames.TryGetValue(npcParamId, out string name) 
                        ? name
                        : "Unknown"
            };
            LogEntries.Add(row);
            additions.Add(row);
        }

        _previousCharacters = currentCharacters;
        if (LogEntries.Count > LogLimit)
            TrimLog();
        else
            AppendVisibleEntries(additions);
    }

    public void ResetTracking()
    {
        _previousCharacters.Clear();
        _nextScan = DateTime.MinValue;
    }

    #endregion

    #region Private Methods

    private void RebuildVisibleEntries()
    {
        VisibleLogEntries.Clear();
        _visibleNpcParamIds.Clear();
        _visibleEntityIds.Clear();
        AppendVisibleEntries(LogEntries);
    }

    private void AppendVisibleEntries(IEnumerable<CharacterLogEntry> entries)
    {
        string search = SearchText.Trim();

        foreach (var entry in entries)
        {
            if (!MatchesSearch(entry, search))
                continue;

            if (HideDuplicateNpcParamIds &&
                _visibleNpcParamIds.Contains(entry.NpcParamId))
                continue;

            var entityKey = (entry.EntityId, entry.NpcParamId);

            if (HideDuplicateEntityIds && _visibleEntityIds.Contains(entityKey))
                continue;

            VisibleLogEntries.Add(entry);
            _visibleNpcParamIds.Add(entry.NpcParamId);
            _visibleEntityIds.Add(entityKey);
        }
    }

    private static bool MatchesSearch(CharacterLogEntry entry, string search)
    {
        if (search.Length == 0)
            return true;
        return entry.MapId.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
               entry.NpcParamName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
               entry.EntityId.ToString(CultureInfo.InvariantCulture).IndexOf(search, StringComparison.Ordinal) >= 0 ||
               entry.NpcParamId.ToString(CultureInfo.InvariantCulture).IndexOf(search, StringComparison.Ordinal) >= 0;
    }

    private void ClearLog()
    {
        LogEntries.Clear();
        RebuildVisibleEntries();
        ResetTracking();
    }

    private void TrimLog()
    {
        while (LogEntries.Count > LogLimit)
            LogEntries.RemoveAt(0);
        RebuildVisibleEntries();
    }

    private IEnumerable<string> GetCsvLines()
    {
        yield return "MapID,EntityId,NpcParamId,NpcParamName";
        foreach (var entry in VisibleLogEntries)
        {
            string name = "\"" + entry.NpcParamName.Replace("\"", "\"\"") + "\"";
            yield return string.Join(",", entry.MapId, entry.EntityId.ToString(CultureInfo.InvariantCulture),
                entry.NpcParamId.ToString(CultureInfo.InvariantCulture), name);
        }
    }

    private void CopyLog() => Clipboard.SetText(string.Join(Environment.NewLine, GetCsvLines()));

    private void ExportLog()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export Character Log",
            Filter = "CSV files (*.csv)|*.csv",
            FileName = "character_log.csv"
        };
        if (dialog.ShowDialog() == true)
            File.WriteAllLines(dialog.FileName, GetCsvLines());
    }

    #endregion
}