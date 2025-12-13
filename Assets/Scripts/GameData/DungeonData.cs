using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EntityDuration
{
    public int entityID;
    public int remainingDays;
    
    public EntityDuration(int id, int days)
    {
        entityID = id;
        remainingDays = days;
    }
}

[System.Serializable]
public class DungeonData
{
    public string dungeonID;
    public string dungeonName;
    public int dungeonSlot;
    public List<int> registeredEntityIDs = new List<int>();
    public List<EntityDuration> entityDurations = new List<EntityDuration>(); // Entity ID -> Kalan gün sayısı
    
    public DungeonData(string id, string name, int slot)
    {
        dungeonID = id;
        dungeonName = name;
        dungeonSlot = slot;
        registeredEntityIDs = new List<int>();
        entityDurations = new List<EntityDuration>();
    }
}

[System.Serializable]
public class DailyChaosRecord
{
    public string date;
    public float chaosValue;
    public float chaosDelta;
    public List<string> events = new List<string>();
    
    public DailyChaosRecord(string date, float chaosValue, float chaosDelta)
    {
        this.date = date;
        this.chaosValue = chaosValue;
        this.chaosDelta = chaosDelta;
        events = new List<string>();
    }
}

[System.Serializable]
public class DungeonDatabase
{
    public List<DungeonData> dungeons = new List<DungeonData>();
    public float globalChaos;
    public float temperature; // Yeni temperature resource
    public List<DailyChaosRecord> chaosHistory = new List<DailyChaosRecord>();
    public List<string> pendingChaosEvents = new List<string>();
    public LastPlacementRecord lastPlacement;
    public string lastUpdateDate;
    
    public DungeonDatabase()
    {
        dungeons = new List<DungeonData>();
        globalChaos = 0f;
        temperature = 0f;
        chaosHistory = new List<DailyChaosRecord>();
        pendingChaosEvents = new List<string>();
        lastPlacement = null;
        lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}

[System.Serializable]
public class LastPlacementRecord
{
    public string dungeonID;
    public int entityID;
    public float chaosDelta;
    public string reason;
    public string timestamp;
    
    public LastPlacementRecord() {}
    
    public LastPlacementRecord(string dungeonID, int entityID, float chaosDelta, string reason)
    {
        this.dungeonID = dungeonID;
        this.entityID = entityID;
        this.chaosDelta = chaosDelta;
        this.reason = reason;
        this.timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
