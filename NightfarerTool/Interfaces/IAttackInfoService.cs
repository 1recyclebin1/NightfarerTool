// 

using System.Collections.Generic;
using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface IAttackInfoService
{
    void ToggleAttackInfoHook(bool isEnabled);
    List<AttackInfo> PollAttackInfo();
}