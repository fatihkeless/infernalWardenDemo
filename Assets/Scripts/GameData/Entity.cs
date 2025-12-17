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

    [SerializeField] internal int dungeonDurationDays = 1;

    [SerializeField] internal Gender Gender;

    [SerializeField] internal List<DungeonLocation> BestZone;
    [SerializeField] internal List<DungeonLocation> AcceptableZones;
    [SerializeField] internal List<DungeonLocation> ForbiddenZones;

    [SerializeField] internal List<EntityName> Friends;
    [SerializeField] internal List<EntityName> Enemies;

    [SerializeField] internal List<string> SinRecord = new List<string>();

    [SerializeField] internal List<string> Connection = new List<string>();
    [SerializeField] internal List<string> BookInfo = new List<string>();
    [SerializeField] internal List<string> Notes = new List<string>();

    [SerializeField] internal List<string> Dialogue = new List<string>();
    [SerializeField] internal string PlacedSuccess;
    [SerializeField] internal string NotPlaced;
    
}
