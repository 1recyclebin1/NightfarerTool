// 

using NightfarerTool.Enums;

namespace NightfarerTool.Models;

public class Item
{
    public Param SourceParam { get; set; }
    public bool IsDlc { get; set; }
    public int Id { get; set; }
    public string Name { get; set; }
    public int StackSize { get; set; }
    public int MaxStorage { get; set; }
    public string CategoryName { get; set; }
    public int? BagcraftStackSize { get; set; }
    public int? BagcraftMaxStorage { get; set; }
}