// 

using NightfarerTool.GameIds;
using static NightfarerTool.GameIds.EzState;

namespace NightfarerTool.Interfaces;

public interface IEzStateService
{
    void ExecuteTalkCommand(EzState.TalkCommand command);
    void ExecuteTalkCommand(EzState.TalkCommand command, long chrHandle);
    EzState.EnvQueryResult EnvQuery(int commandId, params EzState.EnvQueryParam[] args);
    void RequestNewNpcTalk();
}