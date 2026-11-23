// 

using System;
using NightfarerTool.ViewModels;

namespace NightfarerTool.Interfaces;

public interface IAiWindowService
{
    void OpenAiWindow(ChrInsEntry entry, Action onClosed = null);
    void UpdateAiWindow(nint oldChrIns, ChrInsEntry newEntry);
    void CloseAllAiWindows();
    void CloseSpecificWindow(nint chrIns);
}