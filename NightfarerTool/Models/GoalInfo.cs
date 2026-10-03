// 

using System.Collections.Generic;

namespace NightfarerTool.Models;

public class GoalInfo
{
    public string GoalName { get; set; }
    public List<GoalParamDef> ParamNames { get; set; }
}