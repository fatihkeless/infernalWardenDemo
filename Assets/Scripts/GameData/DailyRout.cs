using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "Daily routine", menuName = "ScriptableObjects/Create Daily routine", order = 2)]
public class DailyRout : ScriptableObject
{
   public int chaosStarter = 10;
   public int temperatureStarter = 10;
   public float isBestZoneChaos = 10;
   public float isAcceptableZoneChaos = 10;
    public float isForbiddenZoneChaos = 10;
    public float hasFriendInsideChaos = 10;
    public float hasEnemyInsideChaos = 10;
   public float correctTemperatureChange = 10;
   public float incorrectTemperatureChange = 10;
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
    
    // ListGiven eventi için özel liste
    public List<EntityName> specialList = new List<EntityName>(); // 3 kişilik özel liste
    public string listTargetEntity;  // Liste hedefi (örn: "KAL_EN")
    public string specialEndingVideo; // 3. kişi iptal edilirse oynatılacak video/ending ismi
    public UnityEngine.GameObject bookPage; // BookScript'e eklenecek sayfa GameObject'i (Unity Editor'da atanacak)
}

public enum EventConditionType
{
    SameDungeon,    // aynı dungeon'a konursa
    ListGiven,      // oyuncuya özel 3 kişilik liste verilecek - bu 3 kişi gelene kadar devam eder
                    // eğer 3. kişi execute edilirse özel ending tetiklenir
    DemoEnd,
    EntityReleased, // Entity zindandan çıktığında
}
