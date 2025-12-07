using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    [SerializeField] private Entity entityData; // Inspector'dan Entity ScriptableObject atanacak

    [SerializeField] private GameObject EntityImage; // Test etmek istediğimiz varlık ismi

    [SerializeField] private GameObject EntityInfoImage; // Test etmek istediğimiz varlık ismi
    
    [SerializeField] private Text entityNameUi;
    
    [SerializeField] private Text NameOrigin; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text Element; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text DangerLevel; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text Dialogue; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Image AverageStabilityFill; // Eski stability slider referansı (şimdilik kullanılmıyor)
    [SerializeField] private Text AverageStabilityText; // Eski stability metni (şimdilik kullanılmıyor)

    [SerializeField] private Text DayText; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private GameObject EndOfDayObj; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Button NextDayButton; // Inspector'dan atayın
    [SerializeField] private Button SaveExitButton; // Inspector'dan atayın

    
    [SerializeField] private Button RejectButton; // Reject button
    [SerializeField] private Button AcceptButton; // Accept button
    [SerializeField] private Button WaitlistButton; // Waitlist button
    [SerializeField] private Button NextEntityButton; // Next Entity button
    
    [SerializeField] private GameObject DungeonMapObj; // Dungeon haritası (Accept'ten sonra açılır)
    
    [Header("Daily Routine Schedule")]
    [SerializeField] private bool useDailyRoutineQueue = true;
    [SerializeField] private DailyRout dailyRoutineSource;
    
    // Entity görünürlük kontrolü
    private bool isEntityVisible = false;
    private const float FINAL_DIALOGUE_DURATION = 3f; // Son dialogue gösterilme süresi (saniye)


    
    private GameState gameState;
    private EntityPool entityPool; // Entity havuzu
    private const string GAME_STATE_FILE = "GameState.json"; // ESKİ - Geriye dönük uyumluluk için
    private const string ENTITY_POOL_FILE = "EntityPool.json"; // Entity havuzu
    private EntityData currentEntity; // Şu an gösterilen entity
    private Queue<EntityData> dailyEntityQueue = new Queue<EntityData>(); // Runtime entity queue
    private List<DailyEvent> currentDailyEvents = new List<DailyEvent>();
    
    public event Action<DailyChaosRecord> OnChaosReportGenerated;
    private DailyChaosRecord latestChaosReport;
    
    // Dialogue sistemi için
    private int currentDialogueIndex = 0; // Şu anki dialogue index'i
    
    // Günlük entity sayısı (3-5 arası)
    private const int MIN_DAILY_ENTITIES = 3;
    private const int MAX_DAILY_ENTITIES = 5;

    [SerializeField] private GameObject selectedMinimap;


    
    
    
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
    
    void Start()
    {
        // Tüm başlatma işlemlerini coroutine'de yap (doğru sıralama için)
        StartCoroutine(InitializeWithDelay());
    }
    
    /// <summary>
    /// Button event'lerini ayarla
    /// </summary>
    private void SetupButtons()
    {
        if (EndOfDayObj != null)
        {
            Button endOfDayButton = EndOfDayObj.GetComponent<Button>();
            if (endOfDayButton == null)
            {
                endOfDayButton = EndOfDayObj.AddComponent<Button>();
            }
            endOfDayButton.onClick.RemoveAllListeners();
            endOfDayButton.onClick.AddListener(OnEndOfDayButtonClicked);
        }
        
        if (RejectButton != null)
        {
            RejectButton.onClick.RemoveAllListeners();
            RejectButton.onClick.AddListener(OnRejectButtonClicked);
        }
        
        if (AcceptButton != null)
        {
            AcceptButton.onClick.RemoveAllListeners();
            AcceptButton.onClick.AddListener(OnAcceptButtonClicked);
        }
        
        if (WaitlistButton != null)
        {
            WaitlistButton.onClick.RemoveAllListeners();
            WaitlistButton.onClick.AddListener(OnWaitlistButtonClicked);
        }
        
        if (NextEntityButton != null)
        {
            NextEntityButton.onClick.RemoveAllListeners();
            NextEntityButton.onClick.AddListener(OnNextEntityButtonClicked);
        }
        
        // Next Day Button
        if (NextDayButton != null)
        {
            NextDayButton.onClick.RemoveAllListeners();
            NextDayButton.onClick.AddListener(OnNextDayButtonClicked);
        }
        
        // Save & Exit Button
        if (SaveExitButton != null)
        {
            SaveExitButton.onClick.RemoveAllListeners();
            SaveExitButton.onClick.AddListener(OnSaveExitClicked);
        }
        
        // İlk durumu ayarla (entity gizli, buttonlar disabled)
        SetEntityVisibility(false);
    }

    // Next Day button
    private void OnNextDayButtonClicked()
    {
        EndOfDayObj.SetActive(false);
        EndDay();
    }

    // Save & Exit button
    private void OnSaveExitClicked()
    {
        // Kayıt yap
        SaveGameState();
        
        // DungeonManager'ı da kaydet
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.SaveDungeonDatabase();
        }
        
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }
    
    /// <summary>
    /// EndOfDay button tıklandığında
    /// </summary>
    private void OnEndOfDayButtonClicked()
    {
        // Günlük entity kuyruğu boşsa gün sonu geç
        if (dailyEntityQueue.Count == 0)
        {
            EndDay();
        }
        else
        {
            Debug.LogWarning($"⚠️ Hala bekleyen entity'ler var! ({dailyEntityQueue.Count} kalan) Önce tüm entity'leri işleyin.");
        }
    }
    
    /// <summary>
    /// Next Entity button tıklandığında - Entity'yi göster
    /// </summary>
    private void OnNextEntityButtonClicked()
    {
        if (currentEntity == null)
        {
            Debug.LogWarning("⚠️ Gösterilecek entity yok!");
            return;
        }
        
        // Entity'yi görünür yap
        SetEntityVisibility(true);
        
        // İlk dialogue'ları göster (son dialogue hariç)
        UpdateEntityUI(currentEntity);
        
        Debug.Log($"👁️ Entity gösterildi: {GetEntityDisplayName(currentEntity)}");
    }
    
    /// <summary>
    /// Accept button tıklandığında - Dungeon haritasını aç
    /// </summary>
    private void OnAcceptButtonClicked()
    {
        if (currentEntity == null)
        {
            Debug.LogWarning("⚠️ Kabul edilecek entity yok!");
            return;
        }
        
        Debug.Log($"✅ Entity kabul edildi: {GetEntityDisplayName(currentEntity)} - Dungeon haritası açılıyor");
        
        // Dungeon haritasını aç
        if (DungeonMapObj != null)
        {
            DungeonMapObj.SetActive(true);
        }
    }
    
    /// <summary>
    /// Reject button tıklandığında
    /// </summary>
    private void OnRejectButtonClicked()
    {
        if (currentEntity == null)
        {
            Debug.LogWarning("⚠️ Reddedilecek entity yok!");
            return;
        }
        
        Debug.Log($"❌ Entity reddedildi: {GetEntityDisplayName(currentEntity)}");
        
        // Son dialogue'u göster ve sonra temizle
        ShowFinalDialogueAndClear();
    }
    
    /// <summary>
    /// Waitlist button tıklandığında
    /// </summary>
    private void OnWaitlistButtonClicked()
    {
        if (currentEntity == null)
        {
            Debug.LogWarning("⚠️ Waitlist'e eklenecek entity yok!");
            return;
        }
        
        // Entity'yi waitlist'e ekle (ID olarak)
        if (!gameState.waitlistIDs.Contains(currentEntity.ID))
        {
            gameState.waitlistIDs.Add(currentEntity.ID);
            SaveGameState();
        }
        
        Debug.Log($"📋 Entity waitlist'e eklendi: {GetEntityDisplayName(currentEntity)} (Waitlist: {gameState.waitlistIDs.Count})");
        
        // Son dialogue'u göster ve sonra temizle
        ShowFinalDialogueAndClear();
    }
    
    /// <summary>
    /// Son dialogue'u göster ve belli süre sonra temizle
    /// </summary>
    private void ShowFinalDialogueAndClear()
    {
        if (currentEntity == null) return;
        
        // Son dialogue'u göster (3. dialogue - index 2)
        if (Dialogue != null && currentEntity.Dialogue != null && currentEntity.Dialogue.Count > 2)
        {
            Dialogue.text = currentEntity.Dialogue[currentEntity.Dialogue.Count - 1]; // Son dialogue
            Debug.Log($"💬 Son dialogue gösteriliyor: {currentEntity.Dialogue[currentEntity.Dialogue.Count - 1].Substring(0, Mathf.Min(30, currentEntity.Dialogue[currentEntity.Dialogue.Count - 1].Length))}...");
        }
        
        // Buttonları devre dışı bırak
        SetButtonsInteractable(false);
        
        // Belli süre sonra temizle ve bir sonraki entity'ye geç
        StartCoroutine(ClearEntityAfterDelay());
    }
    
    /// <summary>
    /// Belli süre sonra entity'yi temizle ve bir sonraki entity'ye geç
    /// </summary>
    private IEnumerator ClearEntityAfterDelay()
    {
        yield return new WaitForSeconds(FINAL_DIALOGUE_DURATION);
        
        // Entity'yi gizle
        SetEntityVisibility(false);
        
        // Bir sonraki entity'ye geç
        ShowNextEntity();
    }
    
    /// <summary>
    /// Oyun durumunu yükle veya oluştur
    /// TEK SLOT SİSTEMİ - Sadece Saves klasöründen yükler
    /// </summary>
    public void LoadGameState()
    {
        string saveFolderPath = Path.Combine(Application.persistentDataPath, "Saves");
        string gameStatePath = Path.Combine(saveFolderPath, "GameState.json");
        
        if (File.Exists(gameStatePath))
        {
            try
            {
                string jsonData = File.ReadAllText(gameStatePath);
                gameState = JsonUtility.FromJson<GameState>(jsonData);
                
                if (gameState == null)
                {
                    gameState = new GameState();
                }
                
                Debug.Log($"📂 Oyun durumu yüklendi (Saves/GameState.json). Gün: {gameState.currentDay}, Daily Entities: {dailyEntityQueue.Count}, Waitlist: {gameState.waitlistIDs.Count}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ Oyun durumu yüklenirken hata: {e.Message}");
                gameState = new GameState();
            }
        }
        else
        {
            gameState = new GameState();
            Debug.Log("📝 Yeni oyun durumu oluşturuldu");
        }
        
        // Entity Pool'u yükle
        LoadEntityPool();
    }
    
    /// <summary>
    /// Entity Pool'u yükle veya oluştur
    /// </summary>
    private void LoadEntityPool()
    {
        string saveFolderPath = Path.Combine(Application.persistentDataPath, "Saves");
        string entityPoolPath = Path.Combine(saveFolderPath, ENTITY_POOL_FILE);
        
        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
        }
        
        if (File.Exists(entityPoolPath))
        {
            try
            {
                string jsonData = File.ReadAllText(entityPoolPath);
                entityPool = JsonUtility.FromJson<EntityPool>(jsonData);
                
                if (entityPool == null)
                {
                    entityPool = new EntityPool();
                    InitializeEntityPoolFromData();
                }
                
                Debug.Log($"📂 Entity Pool yüklendi: {entityPool.availableEntityIDs.Count} kullanılabilir, {entityPool.usedEntityIDs.Count} kullanılmış");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ Entity Pool yüklenirken hata: {e.Message}");
                entityPool = new EntityPool();
                InitializeEntityPoolFromData();
            }
        }
        else
        {
            entityPool = new EntityPool();
            InitializeEntityPoolFromData();
            SaveEntityPool();
            Debug.Log("📝 Yeni Entity Pool oluşturuldu");
        }
    }
    
    /// <summary>
    /// EntityPool'u entityData'dan başlat - SADECE VAR OLAN ENTITY'LERI EKLE
    /// </summary>
    private void InitializeEntityPoolFromData()
    {
        if (entityData == null || entityData.entityDataList == null)
        {
            Debug.LogError("❌ EntityData ScriptableObject boş! EntityPool başlatılamıyor.");
            return;
        }
        
        entityPool.availableEntityIDs.Clear();
        entityPool.usedEntityIDs.Clear();
        
        // SADECE var olan entity'leri ekle (NPC hariç)
        foreach (var entity in entityData.entityDataList)
        {
            if (entity != null && entity.ID != 18) // 18 = NPC
            {
                entityPool.availableEntityIDs.Add(entity.ID);
            }
        }
        
        entityPool.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        
        Debug.Log($"✅ EntityPool başlatıldı: {entityPool.availableEntityIDs.Count} entity (SADECE var olanlar)");
    }
    
    /// <summary>
    /// Entity Pool'u kaydet
    /// </summary>
    private void SaveEntityPool()
    {
        try
        {
            string saveFolderPath = Path.Combine(Application.persistentDataPath, "Saves");
            
            // Saves klasörü yoksa oluştur
            if (!Directory.Exists(saveFolderPath))
            {
                Directory.CreateDirectory(saveFolderPath);
            }
            
            entityPool.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string jsonData = JsonUtility.ToJson(entityPool, true);
            string entityPoolPath = Path.Combine(saveFolderPath, ENTITY_POOL_FILE);
            File.WriteAllText(entityPoolPath, jsonData);
            
            Debug.Log($"📝 Entity Pool kaydedildi: {entityPool.availableEntityIDs.Count} kullanılabilir, {entityPool.usedEntityIDs.Count} kullanılmış");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Entity Pool kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// Oyun durumunu kaydet - TEK SLOT SİSTEMİ (Saves/GameState.json)
    /// </summary>
    public void SaveGameState()
    {
        try
        {
            string saveFolderPath = Path.Combine(Application.persistentDataPath, "Saves");
            
            // Saves klasörü yoksa oluştur
            if (!Directory.Exists(saveFolderPath))
            {
                Directory.CreateDirectory(saveFolderPath);
                Debug.Log($"📁 Save klasörü oluşturuldu: {saveFolderPath}");
            }
            
            string jsonData = JsonUtility.ToJson(gameState, true);
            string gameStatePath = Path.Combine(saveFolderPath, "GameState.json");
            File.WriteAllText(gameStatePath, jsonData);
            
            Debug.Log($"📝 GameState kaydedildi: {gameStatePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ GameState kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// ID'ye göre entity bul (public - DungeonManager için)
    /// </summary>
    public EntityData GetEntityByID(int entityID)
    {
        if (entityData == null || entityData.entityDataList == null)
            return null;
        
        foreach (var entity in entityData.entityDataList)
        {
            if (entity.ID == entityID)
                return entity;
        }
        return null;
    }
    
    private EntityData GetEntityByName(EntityName entityName)
    {
        if (entityData == null || entityData.entityDataList == null)
            return null;
        
        foreach (var entity in entityData.entityDataList)
        {
            if (entity != null && entity.Name == entityName)
            {
                return entity;
            }
        }
        return null;
    }
    
    /// <summary>
    /// Günlük entity kuyruğunu hazırla
    /// </summary>
    private void PrepareDailyEntities()
    {
        dailyEntityQueue.Clear();
        
        HashSet<int> queuedEntityIds = new HashSet<int>();
        
        int waitlistCount = gameState.waitlistIDs.Count;
        foreach (int entityID in gameState.waitlistIDs)
        {
            TryQueueEntityByID(entityID, queuedEntityIds, "Waitlist");
        }
        gameState.waitlistIDs.Clear();
        
        bool routineEnabled = ShouldUseDailyRoutine();
        bool routineQueued = false;
        
        if (!routineEnabled)
        {
            Debug.LogError("❌ DailyRoutine ScriptableObject atanmamış veya boş. Günlük sıra oluşturulamıyor.");
        }
        else
        {
            routineQueued = TryBuildRoutineQueue(queuedEntityIds);
        }
        
        if (dailyEntityQueue.Count == 0)
        {
            Debug.Log("🏁 Günlük entity kuyruğu oluşturulamadı. Demo sonu olabilir.");
            TriggerGameOver();
            return;
        }
        
        SaveGameState();
        
        Debug.Log($"📋 Günlük entity kuyruğu hazırlandı. Waitlist: {waitlistCount}, Routine: {(routineQueued ? "EVET" : "HAYIR")}, Toplam: {dailyEntityQueue.Count}");
    }
    
    /// <summary>
    /// Oyun sonu tetikle (EntityPool bittiğinde)
    /// </summary>
    private void TriggerGameOver()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.ShowGameOver();
        }
        else
        {
            Debug.LogError("❌ PauseManager bulunamadı! Game Over gösterilemiyor.");
        }
    }
    
    private bool ShouldUseDailyRoutine()
    {
        return useDailyRoutineQueue &&
               dailyRoutineSource != null &&
               dailyRoutineSource.DailyRoutineDatas != null &&
               dailyRoutineSource.DailyRoutineDatas.Count > 0;
    }
    
    private bool TryBuildRoutineQueue(HashSet<int> queuedIds)
    {
        currentDailyEvents.Clear();
        DailyRoutineData routine = GetRoutineForDay(gameState.currentDay);
        if (routine == null)
        {
            Debug.LogWarning($"⚠️ Gün {gameState.currentDay} için DailyRoutine bulunamadı.");
            return false;
        }
        
        if (routine.Events != null)
        {
            currentDailyEvents.AddRange(routine.Events);
        }
        
        int added = 0;
        if (routine.RoutineOrder != null)
        {
            foreach (var entityName in routine.RoutineOrder)
            {
                if (entityName == EntityName.Null) continue;
                if (TryQueueEntityByName(entityName, queuedIds, "DailyRoutine"))
                {
                    added++;
                }
            }
        }
        
        if (added == 0)
        {
            Debug.Log($"ℹ️ Gün {gameState.currentDay} rutininde sıraya alınacak entity yok.");
        }
        
        return added > 0;
    }
    
    private bool TryQueueEntityByID(int entityID, HashSet<int> queuedIds, string source)
    {
        if (entityID < 0)
        {
            return false;
        }
        
        EntityData entity = GetEntityByID(entityID);
        if (entity == null)
        {
            Debug.LogWarning($"⚠️ {source}: Entity ID {entityID} bulunamadı!");
            return false;
        }
        
        return TryQueueEntity(entity, queuedIds, source);
    }
    
    private bool TryQueueEntityByName(EntityName entityName, HashSet<int> queuedIds, string source)
    {
        if (entityName == EntityName.Null)
        {
            return false;
        }
        
        EntityData entity = GetEntityByName(entityName);
        if (entity == null)
        {
            Debug.LogWarning($"⚠️ {source}: EntityName {entityName} için entity bulunamadı!");
            return false;
        }
        
        return TryQueueEntity(entity, queuedIds, source);
    }
    
    private bool TryQueueEntity(EntityData entity, HashSet<int> queuedIds, string source)
    {
        if (entity == null)
        {
            return false;
        }
        
        if (queuedIds.Contains(entity.ID))
        {
            Debug.Log($"ℹ️ {source}: {GetEntityDisplayName(entity)} zaten günlük sırada, atlandı.");
            return false;
        }
        
        dailyEntityQueue.Enqueue(entity);
        queuedIds.Add(entity.ID);
        return true;
    }
    
    private DailyRoutineData GetRoutineForDay(int day)
    {
        if (!ShouldUseDailyRoutine())
        {
            return null;
        }
        
        foreach (var routine in dailyRoutineSource.DailyRoutineDatas)
        {
            if (routine != null && routine.day == day)
            {
                return routine;
            }
        }
        
        return null;
    }
    
    private void RefreshRoutineEventsForCurrentDay()
    {
        currentDailyEvents.Clear();
        DailyRoutineData routine = GetRoutineForDay(gameState.currentDay);
        if (routine != null && routine.Events != null)
        {
            currentDailyEvents.AddRange(routine.Events);
        }
    }
    
    /// <summary>
    /// Bir sonraki entity'yi HAZIRLA (henüz gösterme)
    /// </summary>
    private void ShowNextEntity()
    {
        // Kuyruğa bak
        if (dailyEntityQueue.Count > 0)
        {
            currentEntity = dailyEntityQueue.Dequeue();
            SaveGameState();
            
            // Entity'yi arka planda hazırla ama GİZLE
            Dungeon.SetSelectedEntity(currentEntity);
            ResetDialogueIndex();
            
            // Entity'yi gizle, Next button'u aktif et
            SetEntityVisibility(false);
            
            Debug.Log($"✅ Entity hazırlandı: {GetEntityDisplayName(currentEntity)} - Next button'a basarak gösterebilirsiniz");
        }
        else
        {
            // Kuyruk boş, gün sonu geç
            Debug.Log("📅 Günlük entity kuyruğu boş. Gün sonu geçilebilir.");
            if (EndOfDayObj != null)
            {
                EndOfDayObj.SetActive(true);
            }
            currentEntity = null;
            ClearEntityDisplay();
        }
    }
    
    /// <summary>
    /// Entity'yi ekranda göster (ARTIK KULLANILMIYOR - ShowNextEntity kullanın)
    /// </summary>
    private void DisplayEntity(EntityData entity)
    {
        if (entity == null)
        {
            Debug.LogWarning("⚠️ DisplayEntity: Entity null!");
            return;
        }
        
        // Yeni entity gösterildiğinde dialogue index'ini sıfırla
        ResetDialogueIndex();
        
        // Dungeon.selectedEntity'ye ata
        Dungeon.SetSelectedEntity(entity);
        
        Debug.Log($"👁️ Entity hazırlandı (gizli): {GetEntityDisplayName(entity)} (Kalan: {dailyEntityQueue.Count})");
    }
    
    /// <summary>
    /// Entity görüntüsünü temizle
    /// </summary>
    private void ClearEntityDisplay()
    {
        Dungeon.SetSelectedEntity(null);
        
        if (NameOrigin != null) NameOrigin.text = "";
        if (Element != null) Element.text = "";
        if (DangerLevel != null) DangerLevel.text = "";
        if (Dialogue != null) Dialogue.text = "";
        if (entityNameUi != null) entityNameUi.text = "";
    }
    
    /// <summary>
    /// Gün sonu işlemleri
    /// </summary>
    private void EndDay()
    {
        DailyChaosRecord chaosReport = null;
        if (DungeonManager.Instance != null)
        {
            chaosReport = DungeonManager.Instance.RecordEndOfDayChaos();
        }
        latestChaosReport = chaosReport;
        if (chaosReport != null)
        {
            OnChaosReportGenerated?.Invoke(chaosReport);
        }
        
        // Yeni güne geç
        gameState.currentDay++;
        
        // Yeni günlük entity'leri hazırla
        PrepareDailyEntities();
        
        // ✅ Eğer PrepareDailyEntities game over tetiklediyse, devam etme
        if (dailyEntityQueue.Count == 0)
        {
            Debug.LogWarning("⚠️ Yeni gün entity'leri hazırlanamadı. EntityPool boş olabilir.");
            return; // Daha fazla işlem yapma
        }
        
        // UI güncellemeleri
        UpdateDayUI();
        
        // Kayıt yap
        SaveGameState();
        
        // DungeonManager'ı da kaydet
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.SaveDungeonDatabase();
        }
        
        // İlk entity'yi göster
        ShowNextEntity();
        
        Debug.Log($"🌅 Yeni gün başladı! Gün: {gameState.currentDay}");
    }
    
    /// <summary>
    /// Gün UI'sini güncelle
    /// </summary>
    private void UpdateDayUI()
    {
        if (DayText != null)
        {
            DayText.text = gameState.currentDay.ToString();
        }
    }
    
    /// <summary>
    /// Entity listesinden random bir entity seçer ve selectedEntity olarak ayarlar (Eski metod, geriye dönük uyumluluk için)
    /// </summary>
    public EntityData SelectRandomEntity()
    {
        if (entityData == null || entityData.entityDataList == null || entityData.entityDataList.Count == 0)
        {
            Debug.LogError("❌ Entity ScriptableObject atanmadı veya liste boş! GameManager'da Entity atayın.");
            return null;
        }
        
        // Rastgele bir entity seç
        int randomIndex = UnityEngine.Random.Range(0, entityData.entityDataList.Count);
        EntityData selectedEntity = entityData.entityDataList[randomIndex];
        
        // Dungeon.selectedEntity'ye ata
        Dungeon.SetSelectedEntity(selectedEntity);
        
        Debug.Log($"🎲 Random entity seçildi: {GetEntityDisplayName(selectedEntity)} (ID: {selectedEntity.ID})");

        // Entity görsellerini güncelle
        UpdateEntityVisuals(selectedEntity);
        
        // Entity bilgilerini UI'ye yaz
        UpdateEntityUI(selectedEntity);
        
        return selectedEntity;
    }
    
    /// <summary>
    /// Belirli bir ID'ye sahip entity'yi seçer
    /// </summary>
    public EntityData SelectEntityByID(int entityID)
    {
        if (entityData == null || entityData.entityDataList == null)
        {
            Debug.LogError("❌ Entity ScriptableObject atanmadı!");
            return null;
        }
        
        foreach (var entity in entityData.entityDataList)
        {
            if (entity.ID == entityID)
            {
                Dungeon.SetSelectedEntity(entity);
                Debug.Log($"🎯 Entity seçildi: {GetEntityDisplayName(entity)} (ID: {entity.ID})");
                
                // Entity görsellerini güncelle
                UpdateEntityVisuals(entity);
                
                // Entity bilgilerini UI'ye yaz
                UpdateEntityUI(entity);
                
                return entity;
            }
        }
        
        Debug.LogWarning($"⚠️ Entity ID {entityID} bulunamadı!");
        return null;
    }
    
    /// <summary>
    /// Entity görsellerini güncelle
    /// </summary>
    private void UpdateEntityVisuals(EntityData entity)
    {
        if (EntityImage != null)
        {
            SpriteRenderer spriteRenderer = EntityImage.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = entity.Image;
            }
        }
        
        
        if (EntityInfoImage != null)
        {
            Image image = EntityInfoImage.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = entity.Image;
            }
        }

        if (entityNameUi != null)
        {
            entityNameUi.text = entity != null ? GetEntityDisplayName(entity) : string.Empty;
        }
    }
    
    /// <summary>
    /// Seçili entity bilgilerini UI elementlerine yazar
    /// </summary>
    private void UpdateEntityUI(EntityData entity)
    {
        if (entity == null)
        {
            Debug.LogWarning("⚠️ UpdateEntityUI: Entity null!");
            return;
        }
        
        // Dialogue göster (liste varsa)
        if (Dialogue != null)
        {
            Dialogue.text = GetRandomDialogue(entity);
        }
        
        // Diğer UI elementleri buraya eklenebilir
        // if (NameOrigin != null) NameOrigin.text = ...
        // if (Element != null) Element.text = ...
    }
    
    /// <summary>
    /// Entity'nin ilk dialogue'larını birleştirip döndür (SON DIALOGUE HARİÇ)
    /// </summary>
    private string GetRandomDialogue(EntityData entity)
    {
        if (entity == null)
        {
            return "...";
        }
        
        // Dialogue listesi var mı ve boş değil mi kontrol et
        if (entity.Dialogue != null && entity.Dialogue.Count > 0)
        {
            // ===== İLK DIALOGUE'LARI BİRLEŞTİR (SON HARİÇ) =====
            string allDialogues = "";
            
            // Son dialogue hariç tüm dialogue'ları birleştir
            int dialogueCount = entity.Dialogue.Count - 1; // Son dialogue hariç
            
            for (int i = 0; i < dialogueCount; i++)
            {
                allDialogues += entity.Dialogue[i];
                
                // Son dialogue değilse yeni satır ekle
                if (i < dialogueCount - 1)
                {
                    allDialogues += "\n"; // İki satır boşluk bırak
                }
            }
            
            return allDialogues;
        }
        
        // Dialogue yoksa varsayılan metin
        return $"{entity.Name} stands silently, waiting...";
    }
    
    /// <summary>
    /// Dialogue index'ini sıfırla (yeni entity gösterildiğinde)
    /// </summary>
    private void ResetDialogueIndex()
    {
        currentDialogueIndex = 0;
    }
    
    /// <summary>
    /// Entity görünürlüğünü ayarla
    /// </summary>
    private void SetEntityVisibility(bool visible)
    {
        isEntityVisible = visible;
        
        // Entity görselleri
        if (EntityImage != null)
        {
            EntityImage.SetActive(visible);
        }
        
        if (EntityInfoImage != null)
        {
            EntityInfoImage.SetActive(visible);
        }
        
        // Dialogue
        if (!visible)
        {
            if (Dialogue != null) Dialogue.text = "";
        }
        else
        {
            // Visible olduğunda ilk dialogue'ları göster
            if (currentEntity != null)
            {
                UpdateEntityVisuals(currentEntity);
            }
        }
        
        // Button'ları ayarla
        SetButtonsInteractable(visible);
        
        // Next button tam tersi (entity gizliyken aktif)
        if (NextEntityButton != null)
        {
            NextEntityButton.interactable = !visible;
            NextEntityButton.gameObject.SetActive(!visible);
        }
    }
    
    /// <summary>
    /// Reject/Accept/Waitlist button'larını aktif/pasif yap
    /// </summary>
    private void SetButtonsInteractable(bool interactable)
    {
        if (RejectButton != null)
        {
            RejectButton.interactable = interactable;
            RejectButton.gameObject.SetActive(interactable);
        }
        
        if (AcceptButton != null)
        {
            AcceptButton.interactable = interactable;
            AcceptButton.gameObject.SetActive(interactable);
        }
        
        if (WaitlistButton != null)
        {
            WaitlistButton.interactable = interactable;
            WaitlistButton.gameObject.SetActive(interactable);
        }
    }
    
    void Update()
    {
        // Chaos sadece gün sonu raporlarında gösteriliyor; burada per-frame güncelleme yok.
    }
    
    /// <summary>
    /// Entity dungeon'a yerleştirildiğinde çağrılır
    /// </summary>
    public void OnEntityPlaced()
    {
        // Son dialogue'u göster ve sonra temizle
        ShowFinalDialogueAndClear();
    }
    
    /// <summary>
    /// Şu anki günü al
    /// </summary>
    public int GetCurrentDay()
    {
        return gameState.currentDay;
    }
    
    /// <summary>
    /// Kalan entity sayısını al
    /// </summary>
    public int GetRemainingEntityCount()
    {
        return dailyEntityQueue.Count;
    }
    
    public IReadOnlyList<DailyEvent> GetCurrentDailyEvents()
    {
        return currentDailyEvents;
    }
    
    /// <summary>
    /// Son oluşturulan kaos raporunu al
    /// </summary>
    public DailyChaosRecord GetLatestChaosReport()
    {
        return latestChaosReport;
    }
    
    private string GetEntityDisplayName(EntityData entity)
    {
        if (entity == null)
        {
            return "Unknown";
        }
        
        if (entity.Name != EntityName.Null)
        {
            return entity.Name.ToString();
        }
        
        return $"ID {entity.ID}";
    }
    private IEnumerator InitializeWithDelay()
    {
        // Save lokasyonunu göster (DEBUG)
        string saveLocation = Path.Combine(Application.persistentDataPath, "Saves");
        Debug.Log($"💾 SAVE LOKASYONU: {saveLocation}");
        
        // DungeonManager'ın başlamasını bekle
        while (DungeonManager.Instance == null)
        {
            yield return null;
        }
        
        bool isNewGame = false;
        
        // Bekleyen kayıt verisi varsa yükle (PauseManager'dan geliyorsa)
        if (PendingSaveData.pendingSaveData != null)
        {
            PauseManager.LoadPendingSaveData();
        }
        else if (PendingSaveData.shouldStartNewGame)
        {
            // Yeni oyun başlatılacak (içinde ShowNextEntity() çağrılacak)
            StartNewGame();
            PendingSaveData.shouldStartNewGame = false;
            isNewGame = true;
        }
        else
        {
            // Eski sistem - sadece geriye dönük uyumluluk için
            LoadGameState();
        }
        
        // Eğer yeni oyun DEĞİLSE ve günlük entity kuyruğu boşsa, entity'ler hazırla
        if (!isNewGame)
        {
            // Eğer günlük entity kuyruğu boşsa, yeni entity'ler hazırla
            if (dailyEntityQueue.Count == 0)
            {
                PrepareDailyEntities();
            }
            
            // İlk entity'yi göster (eğer varsa) - Sadece yeni oyun DEĞİLSE
            ShowNextEntity();
        }
        
        // UI güncellemeleri
        UpdateDayUI();
        
        // Button event'lerini bağla
        SetupButtons();
        
        Debug.Log("✅ GameManager başlatıldı - Entity yüklendi");
    }
    
    /// <summary>
    /// Waitlist sayısını al
    /// </summary>
    public int GetWaitlistCount()
    {
        return gameState.waitlistIDs.Count;
    }
    
    /// <summary>
    /// Yeni oyun başlat - Tüm oyun durumunu sıfırla
    /// </summary>
    public void StartNewGame()
    {
        // Oyun durumunu sıfırla
        gameState = new GameState();
        gameState.currentDay = 1;
        gameState.waitlistIDs.Clear();
        
        // Entity Pool'u sıfırla - SADECE VAR OLAN ENTITY'LERI EKLE
        entityPool = new EntityPool();
        InitializeEntityPoolFromData();
        SaveEntityPool();
        
        // Entity kuyruğunu temizle
        dailyEntityQueue.Clear();
        currentEntity = null;
        
        // DungeonManager'ı da sıfırla
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.StartNewGame();
        }
        
        // Yeni günlük entity'leri hazırla
        PrepareDailyEntities();
        
        // İlk entity'yi göster (ÖNEMLİ!)
        ShowNextEntity();
        
        // UI güncellemeleri
        UpdateDayUI();
        
        // Kayıt yap
        SaveGameState();
        
        // DungeonManager'ı da kaydet
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.SaveDungeonDatabase();
        }
        
        Debug.Log($"🆕 Yeni oyun başlatıldı! Entity havuzu: {entityPool.availableEntityIDs.Count} kullanılabilir entity");
    }
    
    /// <summary>
    /// GameState'i al (PauseManager için)
    /// </summary>
    public GameState GetGameState()
    {
        return gameState;
    }
    
    /// <summary>
    /// GameState'i set et (PauseManager için)
    /// </summary>
    public void SetGameState(GameState newGameState)
    {
        if (newGameState == null)
        {
            Debug.LogWarning("⚠️ GameState null!");
            return;
        }
        
        gameState = newGameState;
        
        // UI güncellemeleri
        UpdateDayUI();
        
        PrepareDailyEntities();
        ShowNextEntity();
        
        Debug.Log($"📂 GameState yüklendi. Gün: {gameState.currentDay}, Waitlist: {gameState.waitlistIDs.Count}");
    }
    
    /// <summary>
    /// Entity Pool'u al (PauseManager için)
    /// </summary>
    public EntityPool GetEntityPool()
    {
        return entityPool;
    }
    
    /// <summary>
    /// Entity Pool'u set et (PauseManager için)
    /// </summary>
    public void SetEntityPool(EntityPool newEntityPool)
    {
        if (newEntityPool == null)
        {
            Debug.LogWarning("⚠️ EntityPool null! Yeni pool oluşturuluyor...");
            entityPool = new EntityPool();
            InitializeEntityPoolFromData();
            SaveEntityPool();
            return;
        }
        
        entityPool = newEntityPool;
        
        // ✅ Eğer pool boşsa (ilk yükleme) entityData'dan başlat
        if (entityPool.availableEntityIDs == null || entityPool.availableEntityIDs.Count == 0)
        {
            if (entityPool.usedEntityIDs == null || entityPool.usedEntityIDs.Count == 0)
            {
                Debug.LogWarning("⚠️ EntityPool boş! EntityData'dan başlatılıyor...");
                InitializeEntityPoolFromData();
                SaveEntityPool();
            }
        }
        
        Debug.Log($"📂 EntityPool yüklendi: {entityPool.availableEntityIDs.Count} kullanılabilir, {entityPool.usedEntityIDs.Count} kullanılmış");
    }
    
}