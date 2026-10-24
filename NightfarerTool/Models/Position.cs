// 

using System.Numerics;

namespace NightfarerTool.Models;

public class Position(uint blockId, Vector3 coords, float angle)
{
    public uint BlockId { get; set; } = blockId;
    public Vector3 Coords { get; set; } = coords;
    public float Angle { get; set; } = angle;
    
    public Vector3 WorldCoords { get; set; } // chunk + local 
    public Vector4 Orientation { get; set; } // physics +0x50
}