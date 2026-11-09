// 

using NightfarerTool.Memory;

namespace NightfarerTool.Models;

public class ParamFieldDef
{
    public string InternalName { get; set; }
    public string DataType { get; set; }
    public int? ArrayLength { get; set; }
    public int? BitPos { get; set; }
    public int? BitWidth { get; set; }
    public string DisplayName { get; set; }
    public string Description { get; set; }
    
    public double? Minimum { get; set; }
    public double? Maximum { get; set; }
    public int Offset { get; set; }
    
    
}