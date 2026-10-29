// 

using System.Collections.Generic;
using NightfarerTool.Enums;
using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface IParamRepository
{
    IReadOnlyList<Param> AvailableParams { get; }
    (int TableIndex, int SlotIndex) GetLocation(Param param);
    LoadedParam GetParam(Param param);
    Dictionary<Param, List<ParamEntry>> GetAllEntriesByParam();
    public Dictionary<string, Dictionary<uint, string>> LoadCustomNames();
    public void SaveCustomNames(Dictionary<string, Dictionary<uint, string>> customNames);

}