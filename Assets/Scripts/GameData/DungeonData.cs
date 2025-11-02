using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DungeonData
{
    public string dungeonID;
    public string dungeonName;
    public float stability = 50f; // Başlangıç stability
    public List<int> registeredEntityIDs = new List<int>();
    public List<DailyStabilityRecord> dailyStabilityRecords = new List<DailyStabilityRecord>();
    
    public DungeonData(string id, string name)
    {
        dungeonID = id;
        dungeonName = name;
        stability = 50f;
        registeredEntityIDs = new List<int>();
        dailyStabilityRecords = new List<DailyStabilityRecord>();
    }
}

[System.Serializable]
public class DailyStabilityRecord
{
    public string date;
    public float stability;
    public List<string> events = new List<string>();
    
    public DailyStabilityRecord(string date, float stability)
    {
        this.date = date;
        this.stability = stability;
        this.events = new List<string>();
    }
}

[System.Serializable]
public class DungeonDatabase
{
    public List<DungeonData> dungeons = new List<DungeonData>();
    public string lastUpdateDate;
    
    public DungeonDatabase()
    {
        dungeons = new List<DungeonData>();
        lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
