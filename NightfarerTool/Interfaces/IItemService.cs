// 
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface IItemService
{
    void SpawnItem(ItemSpawnRequest request);
    Task SpawnItemsAsync(IEnumerable<ItemSpawnRequest> requests,
        CancellationToken cancellationToken, bool replaceOldWeapons = false);
}