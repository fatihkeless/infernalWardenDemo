using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Entity Data", menuName = "ScriptableObjects/Create Entity Data", order = 1)]
public class Entity : ScriptableObject
{
    public List<EntityData> entityDataList = new List<EntityData>();
}

/*

Infernal Being 0

Aqua Entities 1

Aerial Spirits 2

Shadow & Undead 3

Nature Spirits 4

Celestial Beings 5

Earthborn Titans 6

Chaos & Ancient Beasts 7


*/


[System.Serializable]
public class EntityData
{
    [SerializeField] internal int ID; // 🔢 Her varlık için benzersiz kimlik numarası
    [SerializeField] internal Sprite Image;

    [SerializeField] internal EntityName Name;
    [SerializeField] internal string Origin;


     [SerializeField] internal ElementName Element; 

    [SerializeField] internal DangerLevel DangerLevel;
    [SerializeField] internal BehaviorType BehaviorType;



    [SerializeField] internal List<DungeonLocation> DungeonLocation;

    [SerializeField] internal List<string> SinRecords = new List<string>();
    [SerializeField] internal List<string> Dialogue = new List<string>();
    
}
