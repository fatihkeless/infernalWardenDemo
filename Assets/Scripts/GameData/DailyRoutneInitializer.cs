using System.Collections.Generic;
using UnityEngine;

public class DailyRoutineInitializer : MonoBehaviour
{
    public DailyRout routineSO;

    [ContextMenu("Generate Daily Routine Data")]
    public void GenerateRoutine()
    {
        routineSO.DailyRoutineDatas.Clear();

        // GÜN 1 ----------------------------------------
        routineSO.DailyRoutineDatas.Add(new DailyRoutineData()
        {
            day = 1,
            RoutineOrder = new List<EntityName>()
            {
                EntityName.Murgha,
                EntityName.Serythra,
                EntityName.Abythar,
                EntityName.Pyrrhox
            }
        });

        // GÜN 2 ----------------------------------------
        routineSO.DailyRoutineDatas.Add(new DailyRoutineData()
        {
            day = 2,
            RoutineOrder = new List<EntityName>()
            {
                EntityName.Orithel,
                EntityName.Khruul,
                EntityName.Khor_Vak,
                EntityName.VERAXIL
            }
        });

        // GÜN 3 (EVENT VAR) -----------------------------
        var day3 = new DailyRoutineData()
        {
            day = 3,
            RoutineOrder = new List<EntityName>()
            {
                EntityName.Abythar,
                EntityName.Eldren,
                EntityName.Moric,
                EntityName.Zephra
            }
        };

        day3.Events.Add(new DailyEvent()
        {
            conditionType = EventConditionType.SameDungeon,
            entityA = EntityName.Zephra,
            entityB = EntityName.Khor_Vak,
            eventResult = "Khorvak Ending"
        });

        routineSO.DailyRoutineDatas.Add(day3);

        // GÜN 4 (EVENT VAR) -----------------------------
        var day4 = new DailyRoutineData()
        {
            day = 4,
            RoutineOrder = new List<EntityName>()
            {
                EntityName.Varkhan,
                EntityName.Tharnor,
                EntityName.Rhelia,
                EntityName.CALTRIS
            }
        };

        day4.Events.Add(new DailyEvent()
        {
            conditionType = EventConditionType.SameDungeon,
            entityA = EntityName.Rhelia,
            entityB = EntityName.Moric,
            eventResult = "Rhelia Ending"
        });

        routineSO.DailyRoutineDatas.Add(day4);

        // GÜN 5 (SPECIAL EVENT) -------------------------
        var day5 = new DailyRoutineData()
        {
            day = 5,
            RoutineOrder = new List<EntityName>()
            {
                EntityName.DRASK,
                EntityName.GORUM,
                EntityName.KAL_EN,
                EntityName.Noxus
            }
        };

        day5.Events.Add(new DailyEvent()
        {
            conditionType = EventConditionType.ListGiven,
            entityA = EntityName.KAL_EN,
            entityB = EntityName.Npc,
            eventResult = "Kalen List Given",
            specialList = new List<EntityName>()
            {
                EntityName.DRASK,     // 1. kişi
                EntityName.GORUM,     // 2. kişi
                EntityName.KAL_EN     // 3. kişi - BU İPTAL EDİLİRSE ÖZEL ENDİNG
            },
            listTargetEntity = "KAL_EN",
            specialEndingVideo = "KalenEnding"  // 3. kişi (Kal'en) iptal edilirse oynatılacak
        });

        routineSO.DailyRoutineDatas.Add(day5);

        // GÜN 6 (DEMO END) ------------------------------
        var day6 = new DailyRoutineData()
        {
            day = 6,
            RoutineOrder = new List<EntityName>()
            {
                // Boş olabilir veya özel bir son eklenebilir
            }
        };

        day6.Events.Add(new DailyEvent()
        {
            conditionType = EventConditionType.DemoEnd,
            entityA = EntityName.Null,
            entityB = EntityName.Null,
            eventResult = "Demo End"
        });

        routineSO.DailyRoutineDatas.Add(day6);
    }
}
