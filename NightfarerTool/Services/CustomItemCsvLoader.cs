using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NightfarerTool.Enums;
using NightfarerTool.Models;
using NightfarerTool.Utilities;

namespace NightfarerTool.Services;

public static class CustomItemCsvLoader
{
    #region Properties

    public static readonly Param[] SupportedParams =
    [
        Param.EquipParamCustomWeapon, Param.EquipParamGoods, Param.EquipParamAccessory,
        Param.Magic, Param.MagicTableParam, Param.AttachEffectParam,
        Param.AttachEffectTableParam, Param.SwordArtsParam, Param.SwordArtsTableParam
    ];

    #endregion

    #region Public Methods

    public static (Dictionary<Param, List<ParamEntry>> Catalogs, List<string> Errors) Load(string folder)
    {
        var catalogs = SupportedParams.ToDictionary(param => param, _ => new List<ParamEntry>());
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return (catalogs, errors);

        foreach (string path in Directory.EnumerateFiles(folder, "*.csv"))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (!Enum.TryParse(name, true, out Param param) || !catalogs.ContainsKey(param) ||
                !name.Equals(param.ToString(), StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                catalogs[param] = ReadRows(path, param);
            }
            catch (Exception exception) when (exception is FormatException ||
                exception is OverflowException || exception is IOException ||
                exception is UnauthorizedAccessException)
            {
                errors.Add($"{Path.GetFileName(path)}: {exception.Message}");
            }
        }
        return (catalogs, errors);
    }

    #endregion

    #region Private Methods

    private static List<ParamEntry> ReadRows(string path, Param param)
    {
        var names = new Dictionary<uint, string>();
        int lineNumber = 0;
        foreach (string line in File.ReadLines(path))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#")) continue;
            string[] fields = DataLoader.ParseCsvLine(line);
            if (fields.Length < 2) continue;
            if (fields[0].Trim().Equals("ID", StringComparison.OrdinalIgnoreCase) &&
                fields[1].Trim().Equals("Name", StringComparison.OrdinalIgnoreCase)) continue;

            string text = fields[0].Trim();
            bool isHex = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
            if (!uint.TryParse(isHex ? text.Substring(2) : text,
                    isHex ? NumberStyles.HexNumber : NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out uint id))
                throw new FormatException($"Line {lineNumber}: invalid ID '{text}'.");
            names[id] = fields[1].Trim();
        }
        return names.OrderBy(row => row.Key)
            .Select(row => new ParamEntry(row.Key, row.Value) { Parent = param }).ToList();
    }

    #endregion
}
