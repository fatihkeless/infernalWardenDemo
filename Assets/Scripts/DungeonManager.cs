using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class DungeonManager : MonoBehaviour
{
    public static DungeonManager Instance { get; private set; }
    
    public List<GameObject> dungeonList = new List<GameObject>();
    
    public Transform deneme1;

     private UIManager _uiManager;
    
    protected internal DungeonDatabase dungeonDatabase;
    protected internal Dictionary<string, DungeonData> dungeonDataDict = new Dictionary<string, DungeonData>();
    protected internal DailyChaosRecord latestChaosReport;
    protected internal List<string> dailyChaosEvents = new List<string>();
    protected internal List<string> lastDailyChaosEvents = new List<string>();
    protected internal readonly HashSet<string> triggeredDailyEventKeys = new HashSet<string>();
    protected internal int lastEventCheckDay = -1;
    protected internal const string SAVE_FILE_PATH = "DungeonDatabase.json";
    [SerializeField] protected internal DailyRout _dailyRout;

    internal UIManager uiManager
    {
        get
        {
            if (_uiManager == null) _uiManager = UIManager.Instance ?? FindObjectOfType<UIManager>();
            return _uiManager;
        }
    }
   
   
   [ContextMenu("Show Save File Path")]
    private void ShowSaveFilePath()
    {
        // ESKİ:
        // string filePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_PATH);
        
        // YENİ:
        string filePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_PATH);
        
        Debug.Log($"📂 DungeonDatabase.json konumu: {filePath}");
        
        #if UNITY_EDITOR
        UnityEditor.EditorUtility.RevealInFinder(filePath);
        #else
        Application.OpenURL("file://" + Path.GetDirectoryName(filePath));
        #endif
    }
    
    [ContextMenu("Clear DungeonDatabase (Reset All Dungeons)")]
    private void ClearDungeonDatabase()
    {
        // Tüm dungeon verilerini temizle
        dungeonDatabase = new DungeonDatabase();
        latestChaosReport = null;
        dailyChaosEvents.Clear();
        dungeonDataDict.Clear();
        if (dungeonDatabase.pendingChaosEvents == null)
        {
            dungeonDatabase.pendingChaosEvents = new List<string>();
        }
        dungeonDatabase.pendingChaosEvents.Clear();
        dungeonDatabase.lastPlacement = null;
        
        // Yeniden başlat
        InitializeDungeons();
        
        Debug.Log("🗑️ DungeonDatabase temizlendi ve yeniden oluşturuldu!");
        LogDungeonStatus();
    }
    
    [ContextMenu("Remove Old Dungeons (Keep Only Valid DungeonLocations)")]
    private void RemoveOldDungeons()
    {
        if (dungeonDatabase == null || dungeonDatabase.dungeons == null)
        {
            Debug.LogWarning("⚠️ DungeonDatabase boş!");
            return;
        }
        
        // Geçerli DungeonLocation enum değerlerini al
        List<string> validDungeonNames = new List<string>();
        foreach (DungeonLocation location in System.Enum.GetValues(typeof(DungeonLocation)))
        {
            validDungeonNames.Add(location.ToString());
        }
        
        // Eski dungeon'ları bul ve sil (enum'da olmayanlar)
        List<DungeonData> dungeonsToRemove = new List<DungeonData>();
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            // Dungeon ID'si veya ismi geçerli enum değerleri arasında değilse
            bool isValid = false;
            foreach (string validName in validDungeonNames)
            {
                // Boşluksuz karşılaştırma
                string dungeonIDNoSpace = dungeon.dungeonID.Replace(" ", "");
                string dungeonNameNoSpace = dungeon.dungeonName.Replace(" ", "");
                
                if (dungeonIDNoSpace.Equals(validName, System.StringComparison.OrdinalIgnoreCase) ||
                    dungeonNameNoSpace.Equals(validName, System.StringComparison.OrdinalIgnoreCase))
                {
                    isValid = true;
                    break;
                }
            }
            
            if (!isValid)
            {
                dungeonsToRemove.Add(dungeon);
            }
        }
        
        // Eski dungeon'ları kaldır
        int removedCount = 0;
        foreach (var dungeon in dungeonsToRemove)
        {
            dungeonDatabase.dungeons.Remove(dungeon);
            dungeonDataDict.Remove(dungeon.dungeonID);
            Debug.Log($"🗑️ Geçersiz dungeon silindi: {dungeon.dungeonName} ({dungeon.dungeonID})");
            removedCount++;
        }
        
        SaveDungeonDatabase();
        
        if (removedCount > 0)
        {
            Debug.Log($"✅ {removedCount} geçersiz dungeon temizlendi!");
        }
        else
        {
            Debug.Log($"✅ Temizlenecek eski dungeon bulunamadı. Tüm dungeon'lar geçerli!");
        }
        
        LogDungeonStatus();
    }

    
    private void Awake()
    {
    
        

        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log($"📂 Save Path: {Application.persistentDataPath}");
        
        // Eğer PauseManager'dan kayıt yüklenecekse, eski sistemi kullanma
        if (PendingSaveData.pendingSaveData == null && !PendingSaveData.shouldStartNewGame)
        {
            // Eski sistem - sadece geriye dönük uyumluluk için
            LoadDungeonDatabase();
        }
        else
        {
            // PauseManager sistemi kullanılıyor, yeni database oluştur
            dungeonDatabase = new DungeonDatabase();
            dailyChaosEvents = new List<string>();
        }
        
        InitializeDungeons();
        LogDungeonStatus();

        uiManager.UpdateTemperatureUI(dungeonDatabase.temperature, 100f);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    
    /// <summary>
    /// Dungeon'ları başlat - eğer yoksa oluştur, varsa yükle
    /// Sadece geçerli DungeonLocation enum'ına sahip dungeon'ları kabul eder
    /// </summary>
    private void InitializeDungeons()
    {
        foreach (GameObject dungeonObj in dungeonList)
        {
            if (dungeonObj == null) continue;
            
            Dungeon dungeon = dungeonObj.GetComponent<Dungeon>();
            if (dungeon == null) continue;
            
            // GameObject tag'ini veya ismini DungeonLocation enum'ına çevir
            DungeonLocation dungeonLocationType = GetDungeonLocationFromGameObject(dungeonObj);
            
            // Geçerli bir DungeonLocation değilse atla
            if (!IsValidDungeonLocation(dungeonObj.tag, dungeonObj.name))
            {
                Debug.LogWarning($"⚠️ Eski/Geçersiz dungeon atlandı: {dungeonObj.name} (Tag: {dungeonObj.tag})");
                continue;
            }
            
            string dungeonID = dungeonObj.name;
            string dungeonName = dungeon.DungeonName != null ? dungeon.DungeonName : dungeonID;
            int dungeonSlot = dungeon.dungeonSlot;
            
            // Eğer bu dungeon veritabanında yoksa, yeni oluştur
            if (!dungeonDataDict.ContainsKey(dungeonID))
            {
                DungeonData newDungeon = new DungeonData(dungeonID, dungeonName, dungeonSlot);
                dungeonDataDict[dungeonID] = newDungeon;
                dungeonDatabase.dungeons.Add(newDungeon);
                Debug.Log($"✅ Yeni dungeon eklendi: {dungeonName} ({dungeonID})");
            }
            else
            {
                // Mevcut dungeon'ı güncelle
                DungeonData existingDungeon = dungeonDataDict[dungeonID];
                existingDungeon.dungeonName = dungeonName;
                existingDungeon.dungeonSlot = dungeonSlot;
            }
        }
        
        SaveDungeonDatabase();
    }
    
    /// <summary>
    /// GameObject'in geçerli bir DungeonLocation enum'ına sahip olup olmadığını kontrol et
    /// </summary>
    private bool IsValidDungeonLocation(string tag, string objectName)
    {
        // Önce tag'den dene
        if (System.Enum.TryParse<DungeonLocation>(tag, true, out DungeonLocation locationFromTag))
        {
            return true;
        }
        
        // Tag yoksa, GameObject isminden dene (boşluksuz)
        string nameWithoutSpaces = objectName.Replace(" ", "");
        if (System.Enum.TryParse<DungeonLocation>(nameWithoutSpaces, true, out DungeonLocation locationFromName))
        {
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// GameObject'ten DungeonLocation enum değerini al
    /// </summary>
    private DungeonLocation GetDungeonLocationFromGameObject(GameObject dungeonObj)
    {
        string tag = dungeonObj.tag;
        
        // Tag'den parse et
        if (System.Enum.TryParse<DungeonLocation>(tag, true, out DungeonLocation location))
        {
            return location;
        }
        
        // GameObject isminden parse et
        string nameWithoutSpaces = dungeonObj.name.Replace(" ", "");
        if (System.Enum.TryParse<DungeonLocation>(nameWithoutSpaces, true, out DungeonLocation locationFromName))
        {
            return locationFromName;
        }
        
        // Varsayılan değer
        return DungeonLocation.Ashpit;
    }
    
    /// <summary>
    /// selectedEntity ile dungeon'a entity kaydet
    /// </summary>
    public void RegisterEntityToDungeon(string dungeonID, EntityData entityData, DungeonLocation targetDungeonLocation, int durationDays = 1, int selectedDurationDays = 1)
    {
        if (entityData == null)
        {
            Debug.LogWarning("⚠️ RegisterEntityToDungeon: EntityData null!");
            return;
        }
        
        if (!dungeonDataDict.ContainsKey(dungeonID))
        {
            Debug.LogWarning($"⚠️ Dungeon bulunamadı: {dungeonID}");
            return;
        }
        
        DungeonData dungeonData = dungeonDataDict[dungeonID];
        
        if (dungeonData.registeredEntityIDs.Contains(entityData.ID))
        {
            Debug.Log($"ℹ️ Entity {entityData.ID} zaten {dungeonID} dungeon'ında kayıtlı");
            return;
        }
        
        dungeonData.registeredEntityIDs.Add(entityData.ID);
        
        // Entity süresini kaydet
        if (dungeonData.entityDurations == null)
        {
            dungeonData.entityDurations = new List<EntityDuration>();
        }
        
        EntityDuration existingDuration = dungeonData.entityDurations.Find(d => d.entityID == entityData.ID);
        if (existingDuration != null)
        {
            existingDuration.remainingDays = durationDays;
        }
        else
        {
            dungeonData.entityDurations.Add(new EntityDuration(entityData.ID, durationDays));
        }
        
        Debug.Log($"📅 Entity {entityData.ID} için {durationDays} gün süre kaydedildi.");
        
        // Doğru/yanlış gün kontrolü ve temperature güncelleme
        int correctDuration = entityData.dungeonDurationDays;
        bool isCorrectDuration = (selectedDurationDays  == correctDuration);
        
        float temperatureChange = 0f;
        if (isCorrectDuration)
        {
            temperatureChange = _dailyRout.correctTemperatureChange; // Doğru gün seçildiyse -2
            Debug.Log($"✅ Doğru süre seçildi! Temperature:" +  _dailyRout.correctTemperatureChange);
        }
        else
        {
            temperatureChange = _dailyRout.incorrectTemperatureChange; // Yanlış gün seçildiyse +7
            Debug.Log($"❌ Yanlış süre seçildi! Doğru süre: {correctDuration}, Seçilen: {selectedDurationDays}. Temperature: " + _dailyRout.incorrectTemperatureChange);
        }
        
        dungeonDatabase.temperature += temperatureChange;
        
        string chaosReason;
        List<string> chaosDetailEvents;
        float chaosChange = CalculateChaosDelta(dungeonData, entityData, targetDungeonLocation, dungeonID, out chaosReason, out chaosDetailEvents);
        dungeonDatabase.globalChaos += chaosChange;
        
        string chaosChangeText = chaosChange >= 0 ? $"+{chaosChange:F1}" : $"{chaosChange:F1}";
        string entityDisplayName = entityData.Name != EntityName.Null ? entityData.Name.ToString() : $"ID {entityData.ID}";
        Debug.Log($"✅ Entity {entityData.ID} ({entityDisplayName}) {dungeonID} dungeon'ına kaydedildi. Global Chaos: {dungeonDatabase.globalChaos - chaosChange:F1} → {dungeonDatabase.globalChaos:F1} ({chaosChangeText}) [{chaosReason}]");
        
        if (chaosDetailEvents != null && chaosDetailEvents.Count > 0)
        {
            dailyChaosEvents.AddRange(chaosDetailEvents);
        }
        
        dailyChaosEvents.Add($"{entityDisplayName} → {dungeonID} ({chaosReason}): {chaosChangeText}");
        if (dungeonDatabase.pendingChaosEvents == null)
        {
            dungeonDatabase.pendingChaosEvents = new List<string>();
        }
        dungeonDatabase.pendingChaosEvents = new List<string>(dailyChaosEvents);
        dungeonDatabase.lastPlacement = new LastPlacementRecord(dungeonID, entityData.ID, chaosChange, chaosReason);

        CheckDailyEventsForPlacement(dungeonData, entityData, dungeonID);
        uiManager.UpdateTemperatureUI(dungeonDatabase.temperature, 100f);
        SaveDungeonDatabase();
        
        // Chaos veya Temperature 100'e ulaştıysa oyunu sonlandır
        CheckGameOverConditions();
    }
    
    
    
    /// <summary>
    /// ENTITY yerleşimindeki kaos değişimini hesapla
    /// </summary>
    private float CalculateChaosDelta(
        DungeonData dungeonData,
        EntityData newEntity,
        DungeonLocation targetDungeonLocation,
        string dungeonID,
        out string reason,
        out List<string> eventEntries)
    {
        reason = "Bilinmeyen";
        eventEntries = null;
        
        if (newEntity == null)
        {
            Debug.LogWarning("⚠️ CalculateChaosDelta: newEntity null!");
            return 0f;
        }
        
        string entityDisplayName = GetEntityDisplayName(newEntity);
        string locationDisplayName = targetDungeonLocation.ToString();
        
        float chaosDelta = 0f;
        bool isBestZone = newEntity.BestZone != null && newEntity.BestZone.Contains(targetDungeonLocation);
        bool isAcceptableZone = newEntity.AcceptableZones != null && newEntity.AcceptableZones.Contains(targetDungeonLocation);
        bool isForbiddenZone = newEntity.ForbiddenZones != null && newEntity.ForbiddenZones.Contains(targetDungeonLocation);
        
        string baseReason;
        if (isBestZone)
        {
            chaosDelta += _dailyRout.isBestZoneChaos; // -1
            baseReason = "Best zone";
            AppendEventEntry(ref eventEntries, $"[Zone Bonus] {entityDisplayName} → {locationDisplayName} (Best Zone, {_dailyRout.isBestZoneChaos:F1} Chaos)");
        }
        else if (isAcceptableZone)
        {
            chaosDelta += _dailyRout.isAcceptableZoneChaos; // -1
            baseReason = "Acceptable zone";
            AppendEventEntry(ref eventEntries, $"[Zone Neutral] {entityDisplayName} → {locationDisplayName} (Acceptable, {_dailyRout.isAcceptableZoneChaos:F1} Chaos)");
        }
        else if (isForbiddenZone)
        {
            chaosDelta += _dailyRout.isForbiddenZoneChaos;
            baseReason = "Forbidden zone";
            AppendEventEntry(ref eventEntries, $"[Zone Penalty] {entityDisplayName} → {locationDisplayName} (Forbidden, {_dailyRout.isForbiddenZoneChaos:F1} Chaos)");
        }
        else
        {
            chaosDelta += 1f;
            baseReason = "Unlisted zone";
            AppendEventEntry(ref eventEntries, $"[Zone Penalty] {entityDisplayName} → {locationDisplayName} (Unknown, +1 Chaos)");
        }
        
        List<string> modifiers = new List<string>();
        
        if (isForbiddenZone)
        {
            bool hasEnemyInside = false;
            bool hasFriendInside = false;
            EntityData enemyEntityData = null;
            EntityData friendEntityData = null;
            
            foreach (int existingEntityID in dungeonData.registeredEntityIDs)
            {
                if (existingEntityID == newEntity.ID) continue;
                
                EntityData existingEntity = GameManager.Instance != null ? GameManager.Instance.GetEntityByID(existingEntityID) : null;
                if (existingEntity == null)
                {
                    continue;
                }
                
                bool enemy = EntityRelations.AreEnemies(newEntity.ID, existingEntityID, newEntity, existingEntity);
                bool friend = EntityRelations.AreFriends(newEntity.ID, existingEntityID);
                
                if (enemy)
                {
                    hasEnemyInside = true;
                    enemyEntityData = existingEntity;
                    break; // Düşman bulunduğunda öncelik ver
                }
                
                if (friend)
                {
                    hasFriendInside = true;
                    if (friendEntityData == null)
                    {
                        friendEntityData = existingEntity;
                    }
                }
            }
            
            if (hasEnemyInside)
            {
                chaosDelta += _dailyRout.hasEnemyInsideChaos; // +2
                modifiers.Add("Enemy nearby +2");
                string enemyName = GetEntityDisplayName(enemyEntityData);
                AppendEventEntry(
                    ref eventEntries,
                    $"[Düşman Çatışması] {entityDisplayName} × {enemyName} @ {dungeonID} (+2 Chaos)");
            }
            else if (hasFriendInside)
            {
                chaosDelta += _dailyRout.hasFriendInsideChaos; // +1
                modifiers.Add("Friend nearby +1");
                string friendName = GetEntityDisplayName(friendEntityData);
                AppendEventEntry(
                    ref eventEntries,
                    $"[Dost Yakınlığı] {entityDisplayName} + {friendName} @ {dungeonID} (+1 Chaos)");
            }
        }
        
        if (isBestZone)
        {
            modifiers.Add("-1");
        }
        else if (isForbiddenZone)
        {
            modifiers.Add("+1");
        }
        else if (!isAcceptableZone)
        {
            modifiers.Add("+1");
        }
        
        reason = modifiers.Count > 0 ? $"{baseReason} ({string.Join(", ", modifiers)})" : baseReason;
        return chaosDelta;
    }

    private void CheckDailyEventsForPlacement(DungeonData dungeonData, EntityData placedEntity, string dungeonID)
    {
        if (dungeonData == null || placedEntity == null)
        {
            return;
        }
        
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }
        
        IReadOnlyList<DailyEvent> events = gameManager.GetCurrentDailyEvents();
        if (events == null || events.Count == 0)
        {
            return;
        }
        
        int currentDay = gameManager.GetCurrentDay();
        if (currentDay != lastEventCheckDay)
        {
            lastEventCheckDay = currentDay;
            triggeredDailyEventKeys.Clear();
        }
        
        foreach (DailyEvent dailyEvent in events)
        {
            if (dailyEvent == null || dailyEvent.conditionType != EventConditionType.SameDungeon)
            {
                continue;
            }
            
            if (dailyEvent.entityA == EntityName.Null || dailyEvent.entityB == EntityName.Null)
            {
                continue;
            }
            
            bool placedMatchesEvent = placedEntity.Name == dailyEvent.entityA || placedEntity.Name == dailyEvent.entityB;
            if (!placedMatchesEvent)
            {
                continue;
            }
            
            bool hasEntityA = DungeonContainsEntity(dungeonData, dailyEvent.entityA);
            bool hasEntityB = DungeonContainsEntity(dungeonData, dailyEvent.entityB);
            
            if (!hasEntityA || !hasEntityB)
            {
                continue;
            }
            
            string eventKey = $"{currentDay}:{dailyEvent.conditionType}:{dailyEvent.entityA}-{dailyEvent.entityB}:{dungeonID}";
            if (triggeredDailyEventKeys.Contains(eventKey))
            {
                continue;
            }
            
            triggeredDailyEventKeys.Add(eventKey);
            
            string eventName = string.IsNullOrEmpty(dailyEvent.eventResult) ? "Daily Event" : dailyEvent.eventResult;
            string displayA = NormalizeEntityName(dailyEvent.entityA.ToString());
            string displayB = NormalizeEntityName(dailyEvent.entityB.ToString());
            string warningMessage = $"⚠️ Daily event tetiklendi ({eventName}): {displayA} ve {displayB} aynı dungeon'da ({dungeonID}).";
            Debug.LogWarning(warningMessage);
           StartCoroutine( PlayEndingAndForceEnd(VideoManager.Instance.kalenEndingVideo));
            
            dailyChaosEvents.Add($"[Event] {eventName}: {displayA} + {displayB} @ {dungeonID}");
        }
    }

     private IEnumerator PlayEndingAndForceEnd(VideoClip clip)
    {
        // Oyun bitti - Kayıt dosyalarını temizle
        Debug.Log("🗑️ Oyun sonu (DungeonManager) - Kayıt dosyaları temizleniyor...");
        DeleteAllSaveFiles();
        
        if (VideoManager.Instance == null)
        {
            Debug.LogError("❌ VideoManager bulunamadı — direkt olarak MainScene'e dönülüyor.");
            try { UnityEngine.SceneManagement.SceneManager.LoadScene("MainScene"); } catch {}
            yield break;
        }

        yield return StartCoroutine(VideoManager.Instance.PlayAndWait(clip, 8f));

        if (!VideoManager.Instance.lastPlayStarted)
        {
            Debug.LogWarning("Ending video başlamadı — MainScene'e dönülüyor (fallback).");
            try { UnityEngine.SceneManagement.SceneManager.LoadScene("MainScene"); } catch {}
        }
        else
        {
            SceneManager.LoadScene("MainScene");
            Debug.Log("✅ Ending video oynatıldı ve bitti — MainScene'e dönülüyor.");
        }
    }
    
    /// <summary>
    /// Tüm kayıt dosyalarını sil (oyun bitişinde)
    /// </summary>
    private void DeleteAllSaveFiles()
    {
        try
        {
            string saveFolderPath = System.IO.Path.Combine(Application.persistentDataPath, "Saves");
            
            if (System.IO.Directory.Exists(saveFolderPath))
            {
                // GameState.json
                string gameStatePath = System.IO.Path.Combine(saveFolderPath, "GameState.json");
                if (System.IO.File.Exists(gameStatePath))
                {
                    System.IO.File.Delete(gameStatePath);
                    Debug.Log("🗑️ GameState.json silindi");
                }
                
                // DungeonDatabase.json
                string dungeonDatabasePath = System.IO.Path.Combine(saveFolderPath, "DungeonDatabase.json");
                if (System.IO.File.Exists(dungeonDatabasePath))
                {
                    System.IO.File.Delete(dungeonDatabasePath);
                    Debug.Log("🗑️ DungeonDatabase.json silindi");
                }
                
                // EntityPool.json
                string entityPoolPath = System.IO.Path.Combine(saveFolderPath, "EntityPool.json");
                if (System.IO.File.Exists(entityPoolPath))
                {
                    System.IO.File.Delete(entityPoolPath);
                    Debug.Log("🗑️ EntityPool.json silindi");
                }
                
                // PendingSaveData'yı temizle
                PendingSaveData.pendingSaveData = null;
                PendingSaveData.shouldStartNewGame = false;
                Debug.Log("🗑️ PendingSaveData temizlendi");
                
                Debug.Log("✅ Tüm kayıt dosyaları ve pending data temizlendi (DungeonManager)!");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Kayıt dosyaları silinirken hata: {e.Message}");
        }
    }
    
    private bool DungeonContainsEntity(DungeonData dungeonData, EntityName entityName)
    {
        if (dungeonData == null || entityName == EntityName.Null || GameManager.Instance == null)
        {
            return false;
        }
        
        foreach (int entityID in dungeonData.registeredEntityIDs)
        {
            EntityData entity = GameManager.Instance.GetEntityByID(entityID);
            if (entity != null && entity.Name == entityName)
            {
                return true;
            }
        }
        
        return false;
    }

    private static void AppendEventEntry(ref List<string> eventEntries, string entry)
    {
        if (string.IsNullOrEmpty(entry))
        {
            return;
        }
        
        if (eventEntries == null)
        {
            eventEntries = new List<string>();
        }
        
        eventEntries.Add(entry);
    }
    
    /// <summary>
    /// Chaos veya Temperature 100'e ulaştıysa oyunu sonlandır (Chaos Ending)
    /// </summary>
    private void CheckGameOverConditions()
    {
        if (dungeonDatabase == null) return;
        
        bool shouldEndGame = false;
        string endReason = "";
        
        // Temperature kontrolü
        if (dungeonDatabase.temperature >= 100f)
        {
            shouldEndGame = true;
            endReason = $"Temperature 100'e ulaştı! ({dungeonDatabase.temperature:F1})";
            Debug.LogError($"🌡️ ========== TEMPERATURE GAME OVER ==========");
            Debug.LogError($"🌡️ Temperature: {dungeonDatabase.temperature:F1} / 100");
            Debug.LogError($"🌡️ Oyun sonlandırılıyor - Chaos Ending!");
            Debug.LogError($"🌡️ ==========================================");
        }
        
        // Chaos kontrolü
        if (dungeonDatabase.globalChaos >= 100f)
        {
            shouldEndGame = true;
            endReason = $"Chaos 100'e ulaştı! ({dungeonDatabase.globalChaos:F1})";
            Debug.LogError($"⚡ ========== CHAOS GAME OVER ==========");
            Debug.LogError($"⚡ Global Chaos: {dungeonDatabase.globalChaos:F1} / 100");
            Debug.LogError($"⚡ Oyun sonlandırılıyor - Chaos Ending!");
            Debug.LogError($"⚡ =====================================");
        }
        
        if (shouldEndGame)
        {
            // Chaos Ending oynat
            if (VideoManager.Instance != null && VideoManager.Instance.chaosEndingVideo != null)
            {
                Debug.Log($"🎬 Chaos Ending oynatılıyor... Sebep: {endReason}");
                StartCoroutine(PlayEndingAndForceEnd(VideoManager.Instance.chaosEndingVideo));
            }
            else
            {
                Debug.LogError("❌ VideoManager veya chaosEndingVideo bulunamadı!");
            }
        }
    }
    
    
    /// <summary>
    /// Güncel global kaos değerini döndür
    /// </summary>
    public float GetAverageChaos()
    {
        if (dungeonDatabase == null)
        {
            return 0f;
        }
        
        return dungeonDatabase.globalChaos;
    }
    
    /// <summary>
    /// Gün sonu kaos raporu oluştur
    /// </summary>
    public DailyChaosRecord RecordEndOfDayChaos()
    {
        if (dungeonDatabase == null)
        {
            dungeonDatabase = new DungeonDatabase();
        }
        
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        float previousValue = dungeonDatabase.chaosHistory.Count > 0
            ? dungeonDatabase.chaosHistory[dungeonDatabase.chaosHistory.Count - 1].chaosValue
            : 0f;
        float delta = dungeonDatabase.globalChaos - previousValue;
        
        DailyChaosRecord record = new DailyChaosRecord(today, dungeonDatabase.globalChaos, delta);
        
        if (dailyChaosEvents.Count == 0)
        {
            string noEventText = "Bugün herhangi bir yerleştirme yapılmadı.";
            record.events.Add(noEventText);
            lastDailyChaosEvents = new List<string> { noEventText };
        }
        else
        {
            record.events.AddRange(dailyChaosEvents);
            lastDailyChaosEvents = new List<string>(dailyChaosEvents);
        }
        
        record.events.Add($"Gün sonu kaos: {dungeonDatabase.globalChaos:F2} (Delta {delta:+0.##;-0.##;0})");
        
        dungeonDatabase.chaosHistory.Add(record);
        if (dungeonDatabase.chaosHistory.Count > 30)
        {
            dungeonDatabase.chaosHistory.RemoveAt(0);
        }
        
        dungeonDatabase.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        latestChaosReport = record;
        dailyChaosEvents.Clear();
        if (dungeonDatabase.pendingChaosEvents == null)
        {
            dungeonDatabase.pendingChaosEvents = new List<string>();
        }
        dungeonDatabase.pendingChaosEvents.Clear();
        
        SaveDungeonDatabase();
        
        Debug.Log($"📅 Gün sonu kaos kaydı oluşturuldu. Toplam Kaos: {dungeonDatabase.globalChaos:F2}");
        
        return record;
    }
    
    /// <summary>
    /// Son oluşturulan kaos raporunu döndür
    /// </summary>
    public DailyChaosRecord GetLatestChaosReport()
    {
        return latestChaosReport;
    }
    
    /// <summary>
    /// Belirli bir dungeon'ın verisini al
    /// </summary>
    public DungeonData GetDungeonData(string dungeonID)
    {
        if (dungeonDataDict.ContainsKey(dungeonID))
        {
            return dungeonDataDict[dungeonID];
        }
        return null;
    }
    
    /// <summary>
    /// JSON dosyasından veritabanını yükle
    /// TEK SLOT SİSTEMİ - Sadece Saves klasöründen yükler
    /// </summary>
    public void LoadDungeonDatabase()
    {
        string saveFolderPath = Path.Combine(Application.persistentDataPath, "Saves");
        string dungeonDatabasePath = Path.Combine(saveFolderPath, "DungeonDatabase.json");
        
        if (File.Exists(dungeonDatabasePath))
        {
            try
            {
                string jsonData = File.ReadAllText(dungeonDatabasePath);
                dungeonDatabase = JsonUtility.FromJson<DungeonDatabase>(jsonData);
                
                if (dungeonDatabase == null)
                {
                    dungeonDatabase = new DungeonDatabase();
                }
                NormalizeDungeonDatabase(dungeonDatabase);
                
                // Dictionary'yi doldur
                dungeonDataDict.Clear();
                foreach (var dungeon in dungeonDatabase.dungeons)
                {
                    if (dungeon == null) continue;
                    dungeonDataDict[dungeon.dungeonID] = dungeon;
                }
                
                if (dungeonDatabase.pendingChaosEvents == null)
                {
                    dungeonDatabase.pendingChaosEvents = new List<string>();
                }
                dailyChaosEvents = new List<string>(dungeonDatabase.pendingChaosEvents);
                if (dungeonDatabase.chaosHistory == null)
                {
                    dungeonDatabase.chaosHistory = new List<DailyChaosRecord>();
                }
                latestChaosReport = dungeonDatabase.chaosHistory.Count > 0
                    ? dungeonDatabase.chaosHistory[dungeonDatabase.chaosHistory.Count - 1]
                    : null;
                
                Debug.Log($"📂 Dungeon veritabanı yüklendi (Saves/DungeonDatabase.json): {dungeonDatabase.dungeons.Count} dungeon bulundu");
                return;
            }
            catch (Exception e)
            {
                Debug.LogError($"❌ Dungeon veritabanı yüklenirken hata: {e.Message}");
                dungeonDatabase = new DungeonDatabase();
            }
        }
        else
        {
            dungeonDatabase = new DungeonDatabase();
            latestChaosReport = null;
            dailyChaosEvents = new List<string>();
            Debug.Log("📝 Yeni dungeon veritabanı oluşturuldu");
        }
    }
    
    /// <summary>
    /// Veritabanını JSON dosyasına kaydet - TEK SLOT SİSTEMİ (Saves/DungeonDatabase.json)
    /// </summary>
    public void SaveDungeonDatabase()
    {
        try
        {
            string saveFolderPath = Path.Combine(Application.persistentDataPath, "Saves");
            
            // Saves klasörü yoksa oluştur
            if (!Directory.Exists(saveFolderPath))
            {
                Directory.CreateDirectory(saveFolderPath);
            }
            
            dungeonDatabase.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            if (dungeonDatabase.pendingChaosEvents == null)
            {
                dungeonDatabase.pendingChaosEvents = new List<string>();
            }
            dungeonDatabase.pendingChaosEvents = new List<string>(dailyChaosEvents);
            string jsonData = JsonUtility.ToJson(dungeonDatabase, true);
            string dungeonDatabasePath = Path.Combine(saveFolderPath, "DungeonDatabase.json");
            
            File.WriteAllText(dungeonDatabasePath, jsonData);
            Debug.Log("📝 DungeonDatabase kaydedildi: Saves/DungeonDatabase.json");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ DungeonDatabase kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// Kayıt dosyasının tam yolunu al
    /// </summary>
    private string GetSaveFilePath()
    {
          return Path.Combine(Application.persistentDataPath, SAVE_FILE_PATH);
    }
    
    /// <summary>
    /// Tüm dungeon durumunu Debug.Log ile göster
    /// </summary>
    private void LogDungeonStatus()
    {
        Debug.Log("═══════════════════════════════════════════════════");
        Debug.Log("🏛️ DUNGEON VERİTABANI DURUMU");
        Debug.Log("═══════════════════════════════════════════════════");
        
        if (dungeonDatabase.dungeons.Count == 0)
        {
            Debug.Log("⚠️ Henüz dungeon bulunmuyor");
            return;
        }
        
        Debug.Log($"📊 Toplam Dungeon Sayısı: {dungeonDatabase.dungeons.Count}");
        Debug.Log($"📅 Son Güncelleme: {dungeonDatabase.lastUpdateDate}");
        Debug.Log($"🔥 Toplam Kaos: {dungeonDatabase.globalChaos:F2}");
        Debug.Log("");
        
        if (dungeonDatabase.chaosHistory.Count > 0)
        {
            Debug.Log("📅 Son Kaos Kayıtları:");
            int historyCount = Mathf.Min(5, dungeonDatabase.chaosHistory.Count);
            for (int i = dungeonDatabase.chaosHistory.Count - historyCount; i < dungeonDatabase.chaosHistory.Count; i++)
            {
                var record = dungeonDatabase.chaosHistory[i];
                Debug.Log($"   • {record.date}: {record.chaosValue:F2} (Delta {record.chaosDelta:+0.##;-0.##;0})");
            }
            Debug.Log("");
        }
        
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            Debug.Log($"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Debug.Log($"🏛️ Dungeon: {dungeon.dungeonName} ({dungeon.dungeonID})");
            Debug.Log($"👥 Kayıtlı Entity Sayısı: {dungeon.registeredEntityIDs.Count}");
            
            if (dungeon.registeredEntityIDs.Count > 0)
            {
                Debug.Log($"📋 Kayıtlı Entity'ler:");
                foreach (int entityID in dungeon.registeredEntityIDs)
                {
                        Debug.Log($"   • {GetEntityDisplayName(entityID)} (ID: {entityID})");
                }
            }
        }
        
        Debug.Log("═══════════════════════════════════════════════════");
    }
    
    /// <summary>
    /// Yeni oyun başlat - Tüm dungeon verilerini sıfırla
    /// </summary>
    public void StartNewGame()
    {
        // Eğer dungeonDatabase yoksa, yeni oluştur
        if (dungeonDatabase == null)
        {
            dungeonDatabase = new DungeonDatabase();
            Debug.Log("📝 DungeonDatabase oluşturuldu (yeni oyun)");
        }
        
        // DailyRout'tan başlangıç değerlerini al
        DailyRout dailyRout = GetDailyRout();
        if (dailyRout != null)
        {
            dungeonDatabase.globalChaos = dailyRout.chaosStarter;
            dungeonDatabase.temperature = dailyRout.temperatureStarter;
            Debug.Log($"📊 Başlangıç değerleri yüklendi: Chaos={dailyRout.chaosStarter}, Temperature={dailyRout.temperatureStarter}");
        }
        else
        {
            dungeonDatabase.globalChaos = 0f;
            dungeonDatabase.temperature = 0f;
            Debug.LogWarning("⚠️ DailyRout bulunamadı! Varsayılan değerler kullanılıyor.");
        }
        
        dungeonDatabase.chaosHistory.Clear();
        dailyChaosEvents.Clear();
        latestChaosReport = null;
        triggeredDailyEventKeys.Clear();
        lastEventCheckDay = -1;
        if (dungeonDatabase.pendingChaosEvents == null)
        {
            dungeonDatabase.pendingChaosEvents = new List<string>();
        }
        dungeonDatabase.pendingChaosEvents.Clear();
        dungeonDatabase.lastPlacement = null;
        
        if (dungeonDatabase.dungeons != null)
        {
            foreach (var dungeon in dungeonDatabase.dungeons)
            {
                if (dungeon != null)
                {
                    dungeon.registeredEntityIDs.Clear();
                    if (dungeon.entityDurations != null)
                    {
                        dungeon.entityDurations.Clear();
                    }
                }
            }
        }
        
        InitializeDungeons();
        
        Debug.Log("🆕 Dungeon verileri sıfırlandı - Yeni oyun başlatıldı!");
    }
    
    /// <summary>
    /// DungeonDatabase'i al (PauseManager için)
    /// </summary>
    public DungeonDatabase GetDungeonDatabase()
    {
        return dungeonDatabase;
    }
    
    /// <summary>
    /// DungeonDatabase'i set et (PauseManager için)
    /// </summary>
    public void SetDungeonDatabase(DungeonDatabase newDatabase)
    {
        if (newDatabase == null)
        {
            Debug.LogWarning("⚠️ DungeonDatabase null!");
            return;
        }
        
        dungeonDatabase = newDatabase;
        NormalizeDungeonDatabase(dungeonDatabase);
        
        // Dictionary'yi güncelle
        dungeonDataDict.Clear();
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            if (dungeon == null) continue;
            dungeonDataDict[dungeon.dungeonID] = dungeon;
        }
        
        latestChaosReport = dungeonDatabase.chaosHistory.Count > 0
            ? dungeonDatabase.chaosHistory[dungeonDatabase.chaosHistory.Count - 1]
            : null;
        dailyChaosEvents = new List<string>(dungeonDatabase.pendingChaosEvents);
        
        Debug.Log($"📂 DungeonDatabase yüklendi: {dungeonDatabase.dungeons.Count} dungeon bulundu");
    }

    private static void NormalizeDungeonDatabase(DungeonDatabase database)
    {
        if (database == null) return;
        if (database.dungeons == null)
        {
            database.dungeons = new List<DungeonData>();
        }
        if (database.chaosHistory == null)
        {
            database.chaosHistory = new List<DailyChaosRecord>();
        }
        if (database.pendingChaosEvents == null)
        {
            database.pendingChaosEvents = new List<string>();
        }

        foreach (DungeonData dungeon in database.dungeons)
        {
            if (dungeon == null) continue;
            if (dungeon.registeredEntityIDs == null)
            {
                dungeon.registeredEntityIDs = new List<int>();
            }
            if (dungeon.entityDurations == null)
            {
                dungeon.entityDurations = new List<EntityDuration>();
            }
        }
    }
    
    /// <summary>
    /// DailyRout ScriptableObject'ini al
    /// </summary>
    private DailyRout GetDailyRout()
    {
        if (DayManager.Instance != null)
        {
            // DayManager'dan dailyRoutineSource'u al (reflection kullanarak)
            var dayManagerType = typeof(DayManager);
            var field = dayManagerType.GetField("dailyRoutineSource", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                DailyRout routine = field.GetValue(DayManager.Instance) as DailyRout;
                if (routine != null)
                {
                    return routine;
                }
            }
        }
        
        // Fallback: Resources klasöründen yükle
        DailyRout[] routines = Resources.FindObjectsOfTypeAll<DailyRout>();
        if (routines != null && routines.Length > 0)
        {
            return routines[0];
        }
        
        return null;
    }
    
    /// <summary>
    /// Entity çıkışı için DailyEvent oluştur
    /// </summary>
    private void CreateEntityReleasedEvent(int entityID, string dungeonName)
    {
        if (DayManager.Instance == null || GameManager.Instance == null)
        {
            return;
        }
        
        EntityData entity = GameManager.Instance.GetEntityByID(entityID);
        if (entity == null)
        {
            return;
        }
        
        // O günün routine'ini al
        DailyRoutineData routine = DayManager.Instance.GetRoutineForDay(DayManager.Instance.CurrentDay);
        if (routine == null)
        {
            // Eğer o gün için routine yoksa, yeni bir tane oluştur
            routine = new DailyRoutineData();
            routine.day = DayManager.Instance.CurrentDay;
            routine.Events = new List<DailyEvent>();
            
            // DailyRout'a ekle (runtime'da değiştirilebilir)
            DailyRout dailyRout = GetDailyRout();
            if (dailyRout != null)
            {
                dailyRout.DailyRoutineDatas.Add(routine);
            }
        }
        
        if (routine.Events == null)
        {
            routine.Events = new List<DailyEvent>();
        }
        
        // Entity çıkış eventi oluştur
        DailyEvent releaseEvent = new DailyEvent();
        releaseEvent.conditionType = EventConditionType.EntityReleased;
        releaseEvent.entityA = entity.Name;
        releaseEvent.eventResult = $"{GetEntityDisplayName(entityID)} {dungeonName} zindanından çıktı";
        
        routine.Events.Add(releaseEvent);
        
        // DayManager'ın currentDailyEvents listesine de ekle
        DayManager.Instance.currentDailyEvents.Add(releaseEvent);
        
        Debug.Log($"📅 Entity çıkış eventi oluşturuldu: {releaseEvent.eventResult}");
    }
    
    /// <summary>
    /// Gün geçişinde entity sürelerini azalt ve bitenleri tahliye et
    /// </summary>
    public void ProcessEntityDurations()
    {
        if (dungeonDatabase == null || dungeonDatabase.dungeons == null)
        {
            return;
        }
        
        List<int> entitiesToRemove = new List<int>();
        List<string> removalLogs = new List<string>();
        
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            if (dungeon == null)
            {
                continue;
            }
            
            // entityDurations null ise initialize et
            if (dungeon.entityDurations == null)
            {
                dungeon.entityDurations = new List<EntityDuration>();
            }
            
            // Süreleri azalt ve bitenleri işaretle
            for (int i = dungeon.entityDurations.Count - 1; i >= 0; i--)
            {
                EntityDuration duration = dungeon.entityDurations[i];
                duration.remainingDays--;
                
                if (duration.remainingDays <= 0)
                {
                    // Süresi biten entity'yi işaretle
                    if (dungeon.registeredEntityIDs.Contains(duration.entityID))
                    {
                        entitiesToRemove.Add(duration.entityID);
                        dungeon.registeredEntityIDs.Remove(duration.entityID);
                        
                        string entityName = GetEntityDisplayName(duration.entityID);
                        removalLogs.Add($"{entityName} (ID: {duration.entityID}) → {dungeon.dungeonName}");
                        
                        Debug.Log($"🚪 Entity tahliye edildi: {entityName} (ID: {duration.entityID}) → {dungeon.dungeonName} (Süre bitti)");
                        
                        // Entity çıkışı için DailyEvent oluştur
                        CreateEntityReleasedEvent(duration.entityID, dungeon.dungeonName);
                    }
                    
                    // Süre kaydını sil
                    dungeon.entityDurations.RemoveAt(i);
                }
            }
        }
        
        if (removalLogs.Count > 0)
        {
            Debug.Log($"📅 Gün geçişi: {removalLogs.Count} entity tahliye edildi:");
            foreach (string log in removalLogs)
            {
                Debug.Log($"   • {log}");
            }
            
            SaveDungeonDatabase();
        }
    }
    
    public LastPlacementRecord GetLastPlacementRecord()
    {
        return dungeonDatabase != null ? dungeonDatabase.lastPlacement : null;
    }
    
    public IReadOnlyList<string> GetLastDailyChaosEvents()
    {
        return lastDailyChaosEvents;
    }
    
    private string GetEntityDisplayName(EntityData entity)
    {
        if (entity == null)
        {
            return "Unknown";
        }
        
        string rawName = entity.Name != EntityName.Null
            ? entity.Name.ToString()
            : ((EntityName)entity.ID).ToString();
        
        return NormalizeEntityName(rawName);
    }
    
    private string GetEntityDisplayName(int entityID)
    {
        string rawName = null;
        
        if (GameManager.Instance != null)
        {
            EntityData entity = GameManager.Instance.GetEntityByID(entityID);
            if (entity != null)
            {
                return GetEntityDisplayName(entity);
            }
        }
        
        if (string.IsNullOrEmpty(rawName))
        {
            rawName = ((EntityName)entityID).ToString();
        }
        
        return NormalizeEntityName(rawName);
    }
    
    private string NormalizeEntityName(string rawName)
    {
        if (string.IsNullOrEmpty(rawName))
        {
            return rawName;
        }
        
        return rawName.Replace("_", "'");
    }
}