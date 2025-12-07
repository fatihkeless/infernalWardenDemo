using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "Daily routine", menuName = "ScriptableObjects/Create Daily routine", order = 2)]
public class DailyRout : ScriptableObject
{
   
 public List<DailyRoutineData> DailyRoutineDatas = new List<DailyRoutineData>();


}

[System.Serializable]
public class DailyRoutineData
{
    public int day;
    public List<EntityName> RoutineOrder = new List<EntityName>();  // O gün sıraya giren 4 kişi
    public List<DailyEvent> Events = new List<DailyEvent>();         // O gün çalışacak eventler
}

[System.Serializable]
public class DailyEvent
{
    public EventConditionType conditionType;
    public EntityName entityA;       // örn: Zephra
    public EntityName entityB;       // örn: Khor'Vak
    public string eventResult;       // örn: "Khorvak Ending"
}

public enum EventConditionType
{
    SameDungeon,    // aynı dungeon’a konursa
    ListGiven,      // oyuncuya özel liste verilecek gün
    DemoEnd,
}
