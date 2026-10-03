// 

using System.Collections.Generic;

namespace NightfarerTool.Models;

public class GracePresetTemplate
{
    public string Name { get; set; }
    public List<GracePresetEntry> Graces { get; set; } = new();
}