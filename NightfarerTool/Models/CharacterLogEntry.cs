namespace NightfarerTool.Models;

public class CharacterLogEntry
{
    public string MapId { get; set; }
    public uint EntityId { get; set; }
    public uint NpcParamId { get; set; }
    public string NpcParamName { get; set; }
}