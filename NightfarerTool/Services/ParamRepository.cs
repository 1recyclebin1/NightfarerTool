using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Models;
using NightfarerTool.Properties;
using NightfarerTool.Utilities;

namespace NightfarerTool.Services;

public class ParamRepository : IParamRepository
{
    private readonly Dictionary<Param, LoadedParam> _cache = new();
    private readonly Lazy<IReadOnlyList<Param>> _availableParams;

    public ParamRepository()
    {
        _availableParams = new Lazy<IReadOnlyList<Param>>(() =>
            EnumUtil.GetValues<Param>()
                .Where(HasFieldDefs)
                .OrderBy(p => p.ToString(), StringComparer.Ordinal)
                .ToList());
    }

    public IReadOnlyList<Param> AvailableParams => _availableParams.Value;

    public (int TableIndex, int SlotIndex) GetLocation(Param param) => ((int)param, 0);

    private static string GetBaseName(Param param) => param.ToString().Split('_')[0];

    private static bool HasFieldDefs(Param param) =>
        Resources.ResourceManager.GetString($"Param_{GetBaseName(param)}") != null;

    public Dictionary<Param, List<ParamEntry>> GetAllEntriesByParam()
    {
        var result = new Dictionary<Param, List<ParamEntry>>();

        foreach (var p in AvailableParams)
        {
            var loaded = GetParam(p);
            foreach (var entry in loaded.Entries)
                entry.Parent = p;
            result[p] = loaded.Entries.ToList();
        }

        return result;
    }

    public LoadedParam GetParam(Param param)
    {
        if (_cache.TryGetValue(param, out var cached))
            return cached;

        var (tableIndex, slotIndex) = GetLocation(param);
        var paramName = param.ToString();
        var fields = LoadFieldDefs(GetBaseName(param));

        var loaded = new LoadedParam
        {
            Name = paramName,
            TableIndex = tableIndex,
            SlotIndex = slotIndex,
            Fields = fields,
            Entries = LoadEntries(paramName),
            RowSize = CalculateRowSize(fields)
        };

        _cache[param] = loaded;
        return loaded;
    }
    
    private List<ParamFieldDef> LoadFieldDefs(string paramName)
    {
        string json = Resources.ResourceManager.GetString($"Param_{paramName}");
        if (json == null) return new List<ParamFieldDef>();

        var fields = JsonSerializer.Deserialize<List<ParamFieldDef>>(json);
        CalculateOffsets(fields);
        return fields;
    }

    private List<ParamEntry> LoadEntries(string paramName)
    {
        string csv = Resources.ResourceManager.GetString($"ParamEntries_{paramName}");
        if (csv == null) return new List<ParamEntry>();

        var entries = new List<ParamEntry>();
        using var reader = new StringReader(csv);

        reader.ReadLine();

        while (reader.ReadLine() is { } line)
        {
            int comma = line.IndexOf(',');
            if (comma < 0) continue;
            if (!uint.TryParse(line.Substring(0, comma), out uint id)) continue;

            string name = comma + 1 < line.Length ? line.Substring(comma + 1) : string.Empty;
            entries.Add(new ParamEntry(id, name));
        }

        return entries;
    }
    
    private int CalculateRowSize(IReadOnlyList<ParamFieldDef> fields)
    {
        if (fields.Count == 0) return 0;
        var lastField = fields[fields.Count - 1];
        return lastField.Offset + GetTypeSize(lastField); 
    }
    

    private void CalculateOffsets(List<ParamFieldDef> fields)
    {
        int offset = 0;
        int bitPos = 0;
        int bitFieldSize = 0; 

        foreach (var field in fields)
        {
            if (field.BitWidth.HasValue)
            {
                int bitLimit = GetBitLimit(field.DataType);
                int typeSize = GetBaseTypeSize(field.DataType);
                
                if (bitPos == 0 || typeSize != bitFieldSize || bitPos + field.BitWidth.Value > bitLimit)
                {
                    if (bitPos > 0)
                    {
                        offset += bitFieldSize;  
                    }
                    bitPos = 0;
                    bitFieldSize = typeSize;
                }

                field.Offset = offset;
                field.BitPos = bitPos;
                bitPos += field.BitWidth.Value;
            }
            else
            {
                if (bitPos > 0)
                {
                    offset += bitFieldSize; 
                    bitPos = 0;
                    bitFieldSize = 0;
                }

                field.Offset = offset;
                field.BitPos = null;
                offset += GetTypeSize(field);
            }
        }
    }

    private int GetBitLimit(string type) => type switch
    {
        "s8" or "u8" or "dummy8" => 8,
        "s16" or "u16" => 16,
        "s32" or "u32" => 32,
        _ => 8
    };

    private int GetBaseTypeSize(string type) => type switch
    {
        "s8" or "u8" or "dummy8" => 1,
        "s16" or "u16" => 2,
        "s32" or "u32" or "f32" => 4,
        _ => 1
    };

    private int GetTypeSize(ParamFieldDef field)
    {
        int baseSize = GetBaseTypeSize(field.DataType);
        return baseSize * (field.ArrayLength ?? 1);
    }
    
    private readonly string _customRowNamesFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NightfarerTool",
        "CustomRowNamesPath.json");
    
    
    
    public Dictionary<string, Dictionary<uint, string>> LoadCustomNames()
    {
        if (File.Exists(_customRowNamesFilePath))
        {
            var json = File.ReadAllText(_customRowNamesFilePath);
            return JsonSerializer.Deserialize<Dictionary<string, Dictionary<uint, string>>>(json);
        }
        return new Dictionary<string, Dictionary<uint, string>>();
    }
    
    public void SaveCustomNames(Dictionary<string, Dictionary<uint, string>> customNames)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_customRowNamesFilePath)!);
        var json = JsonSerializer.Serialize(customNames);
        File.WriteAllText(_customRowNamesFilePath, json);
    }
}