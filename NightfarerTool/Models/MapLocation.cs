// 

using System.Numerics;

namespace NightfarerTool.Models;


public class MapLocation(
    uint blockId,
    Vector3 localCoords,
    Vector3 chunkCoords,
    Vector3 mapCoords,
    float angle)
{
    public uint BlockId { get; } = blockId;

    public Vector3 LocalCoords { get; } = localCoords;
    public Vector3 ChunkCoords { get; } = chunkCoords;
    public Vector3 MapCoords { get; } = mapCoords;

    public Vector3 WorldCoords => LocalCoords - ChunkCoords;

    public float Angle { get; } = angle;

    public byte Area => (byte)((BlockId >> 24) & 0xFF);
    public byte Block => (byte)((BlockId >> 16) & 0xFF);
    public byte Region => (byte)((BlockId >> 8) & 0xFF);
    public byte Index => (byte)(BlockId & 0xFF);
    
    public string FormattedId => $"m{Area:D2}_{Block:D2}_{Region:D2}_{Index:D2}";
}