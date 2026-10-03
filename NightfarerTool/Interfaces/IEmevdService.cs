// 

using NightfarerTool.GameIds;
using static NightfarerTool.GameIds.Emevd;

namespace NightfarerTool.Interfaces;

public interface IEmevdService
{
    void ExecuteEmevdCommand(Emevd.EmevdCommand command);
}