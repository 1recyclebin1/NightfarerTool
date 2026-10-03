// 

using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface ITravelService
{
    void Warp(Grace grace);
    void WarpToBlockId(Position position);
}