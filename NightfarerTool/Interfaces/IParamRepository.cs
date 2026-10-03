// 

using System.Collections.Generic;
using NightfarerTool.Enums;
using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface IParamRepository
{
    IReadOnlyList<Param> AvailableParams { get; }
    LoadedParam GetParam(Param param);
    (int TableIndex, int SlotIndex) GetLocation(Param paramName);
    public Dictionary<Param, List<ParamEntry>> GetAllEntriesByParam();
    public Dictionary<string, Dictionary<uint, string>> LoadCustomNames();
    public void SaveCustomNames(Dictionary<string, Dictionary<uint, string>> customNames);

}