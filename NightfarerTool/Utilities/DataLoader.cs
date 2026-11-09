using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Models;
using NightfarerTool.Properties;

namespace NightfarerTool.Utilities
{
    public static class DataLoader
    {
        
        public static List<Weapon> GetWeapons()
        {
            List<Weapon> weapons = new List<Weapon>();
            string csvData = Resources.Weapons;
            if (string.IsNullOrWhiteSpace(csvData)) return weapons;

            using StringReader reader = new StringReader(csvData);
            reader.ReadLine();

            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] parts = ParseCsvLine(line);

                weapons.Add(new Weapon
                {
                    SourceParam = Param.EquipParamCustomWeapon,
                    Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                    Name = parts[1],
                    UpgradeType = byte.Parse(parts[2], CultureInfo.InvariantCulture),
                    CanCastMagic = bool.Parse(parts[3]),
                    CanCastIncantation = bool.Parse(parts[4]),
                    GroupId = int.Parse(parts[5], CultureInfo.InvariantCulture),
                    Variant = parts[6],

                    CurrentLevel = string.IsNullOrWhiteSpace(parts[7])
                        ? null
                        : int.Parse(parts[7], CultureInfo.InvariantCulture),

                    OverrideLevel = string.IsNullOrWhiteSpace(parts[8])
                        ? null
                        : int.Parse(parts[8], CultureInfo.InvariantCulture),

                    OverrideSwordArt = string.IsNullOrWhiteSpace(parts[9])
                        ? null
                        : int.Parse(parts[9], CultureInfo.InvariantCulture),

                    OverrideEffects = string.IsNullOrWhiteSpace(parts[10])
                        ? null
                        : parts[10].Split('|')
                            .Select(effect => int.Parse(
                                effect, CultureInfo.InvariantCulture))
                            .ToArray(),

                    CategoryName = "Weapons",
                    StackSize = 1,
                    MaxStorage = 1
                });
            }

            return weapons;
        }
        
        public static List<Item> GetItems(string resourceName, string category,
            Param sourceParam = Param.EquipParamGoods)
        {
            List<Item> items = new();
            string csvData = Resources.ResourceManager.GetString(resourceName);
            if (string.IsNullOrWhiteSpace(csvData)) return items;
            using StringReader reader = new(csvData);
            reader.ReadLine();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] parts = ParseCsvLine(line);
                items.Add(new Item
                {
                    SourceParam = sourceParam,
                    IsDlc = parts[0].Trim() == "1",
                    Id = int.Parse(parts[1], CultureInfo.InvariantCulture),
                    Name = parts[2],
                    StackSize = int.Parse(parts[3], CultureInfo.InvariantCulture),
                    MaxStorage = int.Parse(parts[4], CultureInfo.InvariantCulture),
                    CategoryName = category
                });
            }

            return items;
        }

        public static List<Item> GetGoods()
        {
            List<Item> items = new();
            string csvData = Resources.ResourceManager.GetString("Goods");
            if (string.IsNullOrWhiteSpace(csvData)) return items;
            using StringReader reader = new(csvData);
            reader.ReadLine();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] parts = ParseCsvLine(line);
                items.Add(new Item
                {
                    SourceParam = Param.EquipParamGoods,
                    Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                    Name = parts[1],
                    StackSize = int.Parse(parts[2], CultureInfo.InvariantCulture),
                    MaxStorage = int.Parse(parts[3], CultureInfo.InvariantCulture),
                    BagcraftStackSize = string.IsNullOrWhiteSpace(parts[4])
                        ? null
                        : int.Parse(parts[4], CultureInfo.InvariantCulture),
                    BagcraftMaxStorage = string.IsNullOrWhiteSpace(parts[5])
                        ? null
                        : int.Parse(parts[5], CultureInfo.InvariantCulture),
                    CategoryName = "Goods"
                });
            }

            return items;
        }

        public static List<Magic> GetMagic()
        {
            List<Magic> magic = new();
            string csvData = Resources.ResourceManager.GetString("Magic");
            if (string.IsNullOrWhiteSpace(csvData)) return magic;
            using StringReader reader = new(csvData);
            reader.ReadLine(); // Id,Name,MagicType
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] parts = ParseCsvLine(line);
                magic.Add(new Magic
                {
                    Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                    Name = parts[1],
                    MagicType = int.Parse(parts[2], CultureInfo.InvariantCulture)
                });
            }

            return magic;
        }

        public static List<EventItem> GetEventItems(string resourceName, string category)
        {
            List<EventItem> items = new List<EventItem>();

            string csvData = Resources.ResourceManager.GetString(resourceName);

            if (string.IsNullOrEmpty(csvData)) return new List<EventItem>();

            using (StringReader reader = new StringReader(csvData))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] parts = line.Split(',');


                    items.Add(new EventItem
                    {
                        IsDlc = byte.Parse(parts[0], CultureInfo.InvariantCulture) == 1,
                        Id = Convert.ToInt32(parts[1], 16),
                        Name = parts[2],
                        StackSize = int.Parse(parts[3], CultureInfo.InvariantCulture),
                        MaxStorage = int.Parse(parts[4], CultureInfo.InvariantCulture),
                        NeedsEvent = byte.Parse(parts[5], CultureInfo.InvariantCulture) == 1,
                        EventId = int.Parse(parts[6], CultureInfo.InvariantCulture),
                        CategoryName = category
                    });
                }
            }

            return items;
        }

        public static List<SwordArt> GetSwordArts()
        {
            List<SwordArt> swordArts = new();
            string csvData = Resources.SwordArts;
            if (string.IsNullOrWhiteSpace(csvData)) return swordArts;

            using StringReader reader = new(csvData);
            reader.ReadLine();

            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] parts = ParseCsvLine(line);

                swordArts.Add(new SwordArt
                {
                    Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                    Name = parts[1]
                });
            }

            return swordArts;
        }

        public static List<AttachedEffects> GetAttachedEffects()
        {
            List<AttachedEffects> attachedEffectsList = new();
            string csvData = Resources.AttachedEffects;
            if (string.IsNullOrWhiteSpace(csvData)) return attachedEffectsList;
            using StringReader reader = new(csvData);
            reader.ReadLine(); // Id,Name
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] parts = ParseCsvLine(line);
                attachedEffectsList.Add(new AttachedEffects
                {
                    Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                    Name = parts[1]
                });
            }

            return attachedEffectsList;
        }

        private static byte[] HexStringToByteArray(string hex)
        {
            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }

            return bytes;
        }

        internal static string[] ParseCsvLine(string line)
        {
            var parts = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            foreach (char c in line)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            parts.Add(current.ToString());

            return parts.ToArray();
        }
        

        public static List<T> GetSimpleList<T>(string resourceName, Func<string, T> parser)
        {
            List<T> items = new List<T>();
            string csvData = Resources.ResourceManager.GetString(resourceName);

            if (string.IsNullOrWhiteSpace(csvData)) return items;

            using StringReader reader = new StringReader(csvData);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                items.Add(parser(line.Trim()));
            }

            return items;
        }
        

        public static List<Weather> GetWeatherTypes()
        {
            List<Weather> weathers = new List<Weather>();
            string csvData = Resources.WeatherTypes;
            if (string.IsNullOrWhiteSpace(csvData)) return weathers;

            using StringReader reader = new StringReader(csvData);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                string[] parts = line.Split(',');
                sbyte weatherType = sbyte.Parse(parts[0], NumberStyles.Number, CultureInfo.InvariantCulture);
                string name = parts[1];
                weathers.Add(new Weather(weatherType, name));
            }

            return weathers;
        }


        public static List<EquipMtrlUpgrades> GetEquipMtrlUpgrades()
        {
            List<EquipMtrlUpgrades> materials = new List<EquipMtrlUpgrades>();
            string csvData = Resources.EquipMtrlUpgrades;
            if (string.IsNullOrWhiteSpace(csvData)) return materials;

            using StringReader reader = new StringReader(csvData);
            reader.ReadLine();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] parts = line.Split(',');
                materials.Add(new EquipMtrlUpgrades
                {
                    Id = uint.Parse(parts[0], CultureInfo.InvariantCulture),
                    Material = int.Parse(parts[1], CultureInfo.InvariantCulture),
                    ItemNum = int.Parse(parts[2], CultureInfo.InvariantCulture)
                });
            }

            return materials;
        }

        public static Dictionary<int, GoalInfo> LoadGoalInfo()
        {
            Dictionary<int, GoalInfo> goalInfos = new Dictionary<int, GoalInfo>();
            string csvData = Resources.GoalInfo;

            using StringReader reader = new StringReader(csvData);

            reader.ReadLine();

            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

                string[] parts = line.Split(',');

                int goalId = int.Parse(parts[0], CultureInfo.InvariantCulture);
                string name = parts[1];

                List<GoalParamDef> goalParams = new List<GoalParamDef>();

                if (parts.Length > 2 && !string.IsNullOrEmpty(parts[2]))
                {
                    var paramParts = parts[2].Split(';');

                    foreach (var param in paramParts)
                    {
                        var segments = param.Split(':');
                        var paramDef = ParseParamDef(segments);
                        goalParams.Add(paramDef);
                    }
                }

                goalInfos[goalId] = new GoalInfo
                {
                    GoalName = name,
                    ParamNames = goalParams
                };
            }

            return goalInfos;
        }

        private static GoalParamDef ParseParamDef(string[] segments)
        {
            var name = segments[0];

            if (segments.Length == 1)
                return new GoalParamDef(name, ParamType.Float, null);

            var typeName = segments[1].ToLower();

            return typeName switch
            {
                "int" => new GoalParamDef(name, ParamType.Int, null),
                "uint" => new GoalParamDef(name, ParamType.UInt, null),
                "bool" => new GoalParamDef(name, ParamType.Bool, null),
                "float" => new GoalParamDef(name, ParamType.Float, null),
                _ => new GoalParamDef(name, ParamType.Enum, typeName)
            };
        }

        public static Dictionary<TKey, TValue> GetSimpleDict<TKey, TValue>(
            string resourceName,
            Func<string, TKey> keyParser,
            Func<string, TValue> valueParser,
            char delimiter = ',')
        {
            var dict = new Dictionary<TKey, TValue>();
            string csvData = Resources.ResourceManager.GetString(resourceName);

            if (string.IsNullOrWhiteSpace(csvData)) return dict;

            using StringReader reader = new StringReader(csvData);
            reader.ReadLine();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

                string[] parts = line.Split(delimiter);
                dict[keyParser(parts[0])] = valueParser(parts[1]);
            }

            return dict;
        }
    }
}