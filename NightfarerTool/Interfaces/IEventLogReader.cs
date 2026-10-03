// 

using System;
using System.Collections.Generic;
using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface IEventLogReader
{
    event Action<List<EventLogEntry>> EntriesReceived;
    void Start();
    void Stop();
}