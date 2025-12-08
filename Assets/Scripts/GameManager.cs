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
    [SerializeField] private Text DayEndInfoText; // Inspector'dan Dungeon ScriptableObject atanacak
    

    [SerializeField] private Button NextDayButton; // Inspector'dan atayın
    [SerializeField] private Button SaveExitButton; // Inspector'dan atayın

    
    [SerializeField] private Button RejectButton; // Reject button
    [SerializeField] private Button AcceptButton; // Accept button
    [SerializeField] private Button WaitlistButton; // Waitlist button
    [SerializeField] private Button NextEntityButton; // Next Entity button
    
    [SerializeField] private GameObject DungeonMapObj; // Dungeon haritası (Accept'ten sonra açılır)

    private const string DAY_END_EVENTS_PREFIX = "DayEndEvents_";
    protected const string PLAYER_NAME_PREF_KEY = "PLAYER_NAME";
    protected string playerName;
    
    [Header("Daily Routine Schedule")]
    [SerializeField] private bool useDailyRoutineQueue = true;
    [SerializeField] private DailyRout dailyRoutineSource;
    
    [Header("Dialogue Animation Settings")]
    [SerializeField] [Range(0.001f, 0.3f)] private float dialogueTypewriterSpeed = 0.1f; // Kelime başına süre (saniye)
    [SerializeField] private bool useTypewriterEffect = true; // Typewriter efektini aç/kapat
    [SerializeField] private bool useFadeInEffect = true; // Fade-in efektini kullan (transparanlıktan gelme)
    [SerializeField] [Range(0.05f, 0.5f)] private float wordFadeDuration = 0.2f; // Her kelimenin fade süresi
    private Dictionary<Text, Coroutine> activeTypewriterCoroutines = new Dictionary<Text, Coroutine>();
    
    [Header("Button Animation Settings")]
    [SerializeField] [Range(0.1f, 1f)] private float buttonFadeDuration = 0.3f; // Buton fade süresi
    [SerializeField] private bool useButtonFadeEffect = true; // Buton fade efektini aç/kapat
    private Dictionary<CanvasGroup, Coroutine> activeButtonFadeCoroutines = new Dictionary<CanvasGroup, Coroutine>();
    
    // Entity görünürlük kontrolü
    private bool isEntityVisible = false;
    private const float FINAL_DIALOGUE_DURATION = 0.5f; // Son dialogue gösterilme süresi (saniye)


    
    private GameState gameState;
    private EntityPool entityPool; // Entity havuzu
    private const string GAME_STATE_FILE = "GameState.json"; // ESKİ - Geriye dönük uyumluluk için
    private const string ENTITY_POOL_FILE = "EntityPool.json"; // Entity havuzu
    private EntityData currentEntity; // Şu an gösterilen entity
    private Queue<EntityData> dailyEntityQueue = new Queue<EntityData>(); // Runtime entity queue
    private List<DailyEvent> currentDailyEvents = new List<DailyEvent>();
    private bool isEndingDay = false;
    private bool isDayComplete = false;
    
    public event Action<DailyChaosRecord> OnChaosReportGenerated;
    private DailyChaosRecord latestChaosReport;

    public Image chaosFillImg;
    [SerializeField] private float chaosFillAnimationDuration = 0.75f;
    private Coroutine chaosFillRoutine;
    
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
            playerName = PlayerPrefs.GetString(PLAYER_NAME_PREF_KEY);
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
        TryProceedToNextDay();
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
        TryProceedToNextDay();
    }
    
    private void TryProceedToNextDay()
    {
        if (dailyEntityQueue.Count > 0)
        {
            Debug.LogWarning($"⚠️ Gün henüz bitmedi. Kalan entity sayısı: {dailyEntityQueue.Count}");
            return;
        }
        
        if (isEndingDay)
        {
            Debug.LogWarning("⚠️ Gün sonu işlemi zaten devam ediyor.");
            return;
        }
        
        if (!isDayComplete)
        {
            EndDay();
            if (!isDayComplete)
            {
                Debug.LogWarning("⚠️ Gün sonu raporu oluşturulamadı. Tekrar deneyin.");
                return;
            }
        }
        
        StartNextDay();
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
            string finalLine = currentEntity.Dialogue[currentEntity.Dialogue.Count - 1];
            string processedLine = ReplacePlayerNameTokens(finalLine);
            ShowDialogueWithTypewriter(processedLine); // Typewriter efekti ile göster
            Debug.Log($"💬 Son dialogue gösteriliyor: {finalLine.Substring(0, Mathf.Min(30, finalLine.Length))}...");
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
        isDayComplete = false;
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
            Debug.Log("📅 Günlük entity kuyruğu boş. Gün sonu geçilebilir.");
            currentEntity = null;
            ClearEntityDisplay();
            
            if (EndOfDayObj != null)
            {
                EndOfDayObj.SetActive(true);
            }
            
            EndDay();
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
        
        // Tüm typewriter efektlerini durdur
        StopAllTypewriterEffects();
        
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
        if (isEndingDay)
        {
            Debug.LogWarning("⚠️ Gün sonu işlemi zaten devam ediyor.");
            return;
        }
        
        if (isDayComplete)
        {
            Debug.Log("ℹ️ Gün sonu işlemleri zaten tamamlanmış.");
            return;
        }
        
        isEndingDay = true;
        try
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
                UpdateDayEndInfo(chaosReport);
                UpdateChaosUI(chaosReport);
            }
            
            isDayComplete = true;
        }
        finally
        {
            isEndingDay = false;
        }
    }
    
    private void StartNextDay()
    {
        if (!isDayComplete)
        {
            Debug.LogWarning("⚠️ Gün henüz tamamlanmadı. Önce gün sonu işlemlerini bitirin.");
            return;
        }
        
        // UI: End of day panel gizlensin
        if (EndOfDayObj != null)
        {
            EndOfDayObj.SetActive(false);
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
        
        isDayComplete = false;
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
        
        // Dialogue göster (liste varsa) - Typewriter efekti ile
        if (Dialogue != null)
        {
            string dialogueText = GetRandomDialogue(entity);
            ShowDialogueWithTypewriter(dialogueText);
        }

        // Entity name'i typewriter efekti ile göster
        if(entityNameUi != null)
        {
            ShowTextWithTypewriter(entityNameUi, GetEntityDisplayName(entity));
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
            
            return ReplacePlayerNameTokens(allDialogues);
        }
        
        // Dialogue yoksa varsayılan metin
        return ReplacePlayerNameTokens($"{GetEntityDisplayName(entity)} stands silently, waiting...");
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
            // Tüm typewriter efektlerini durdur
            StopAllTypewriterEffects();
            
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
            
            if (useButtonFadeEffect)
            {
                if (!visible) // NextButton entity gizliyken aktif
                {
                    FadeInButton(NextEntityButton.gameObject);
                }
                else
                {
                    FadeOutButton(NextEntityButton.gameObject);
                }
            }
            else
            {
                NextEntityButton.gameObject.SetActive(!visible);
            }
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
            if (useButtonFadeEffect)
            {
                if (interactable)
                {
                    FadeInButton(RejectButton.gameObject);
                }
                else
                {
                    FadeOutButton(RejectButton.gameObject);
                }
            }
            else
            {
                RejectButton.gameObject.SetActive(interactable);
            }
        }
        
        if (AcceptButton != null)
        {
            AcceptButton.interactable = interactable;
            if (useButtonFadeEffect)
            {
                if (interactable)
                {
                    FadeInButton(AcceptButton.gameObject);
                }
                else
                {
                    FadeOutButton(AcceptButton.gameObject);
                }
            }
            else
            {
                AcceptButton.gameObject.SetActive(interactable);
            }
        }
        
        if (WaitlistButton != null)
        {
            WaitlistButton.interactable = interactable;
            if (useButtonFadeEffect)
            {
                if (interactable)
                {
                    FadeInButton(WaitlistButton.gameObject);
                }
                else
                {
                    FadeOutButton(WaitlistButton.gameObject);
                }
            }
            else
            {
                WaitlistButton.gameObject.SetActive(interactable);
            }
        }

        if(entityNameUi != null)
        {
            entityNameUi.gameObject.SetActive(interactable);
        }
    }
    
    void Update()
    {
        // Chaos sadece gün sonu raporlarında gösteriliyor; burada per-frame güncelleme yok.
    }
    
    /// <summary>
    /// Dialogue textini typewriter efekti ile göster
    /// </summary>
    private void ShowDialogueWithTypewriter(string fullText)
    {
        ShowTextWithTypewriter(Dialogue, fullText);
    }
    
    /// <summary>
    /// Herhangi bir Text component'ine typewriter efekti ile yaz
    /// </summary>
    private void ShowTextWithTypewriter(Text targetText, string fullText)
    {
        if (targetText == null)
        {
            return;
        }
        
        // Bu text için önceki typewriter coroutine'ini durdur
        if (activeTypewriterCoroutines.ContainsKey(targetText) && activeTypewriterCoroutines[targetText] != null)
        {
            StopCoroutine(activeTypewriterCoroutines[targetText]);
            activeTypewriterCoroutines.Remove(targetText);
        }
        
        // Eğer typewriter efekti kapalıysa, direkt göster
        if (!useTypewriterEffect)
        {
            targetText.text = fullText;
            return;
        }
        
        // Yeni typewriter coroutine'ini başlat ve kaydet
        Coroutine newCoroutine = StartCoroutine(TypewriterEffect(targetText, fullText));
        activeTypewriterCoroutines[targetText] = newCoroutine;
    }
    
    /// <summary>
    /// Typewriter efekti coroutine - kelimeleri fade-in ile gösterir
    /// </summary>
    private IEnumerator TypewriterEffect(Text targetText, string fullText)
    {
        if (targetText == null || string.IsNullOrEmpty(fullText))
        {
            if (targetText != null && activeTypewriterCoroutines.ContainsKey(targetText))
            {
                activeTypewriterCoroutines.Remove(targetText);
            }
            yield break;
        }
        
        targetText.text = "";
        targetText.supportRichText = true; // Rich text'i aktif et
        
        // Metni kelimelere ayır
        string[] words = fullText.Split(' ');
        string displayedText = "";
        
        for (int i = 0; i < words.Length; i++)
        {
            string word = words[i];
            
            if (useFadeInEffect)
            {
                // Fade-in animasyonu ile kelimeyi göster
                float elapsed = 0f;
                
                while (elapsed < wordFadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / wordFadeDuration);
                    
                    // Alpha değerini 0'dan 255'e (hex: 00'dan FF'e) lerp
                    byte alpha = (byte)(255 * t);
                    string alphaHex = alpha.ToString("X2"); // Hex formatında (00-FF)
                    
                    // Orijinal text color'ı al
                    Color textColor = targetText.color;
                    string colorHex = ColorUtility.ToHtmlStringRGB(textColor);
                    
                    // Şu ana kadar gösterilen text + yeni kelime (fade-in ile)
                    string currentWord = $"<color=#{colorHex}{alphaHex}>{word}</color>";
                    targetText.text = displayedText + (i > 0 ? " " : "") + currentWord;
                    
                    yield return null;
                }
                
                // Kelimeyi tam opak olarak ekle
                displayedText += (i > 0 ? " " : "") + word;
                targetText.text = displayedText;
                
                // Sonraki kelimeye geçmeden önce bekle (fade süresinden fazla ise)
                if (dialogueTypewriterSpeed > wordFadeDuration)
                {
                    yield return new WaitForSeconds(dialogueTypewriterSpeed - wordFadeDuration);
                }
            }
            else
            {
                // Fade yok, sadece kelime kelime göster
                displayedText += (i > 0 ? " " : "") + word;
                targetText.text = displayedText;
                yield return new WaitForSeconds(dialogueTypewriterSpeed);
            }
        }
        
        // Tamamlandığında dictionary'den sil
        if (activeTypewriterCoroutines.ContainsKey(targetText))
        {
            activeTypewriterCoroutines.Remove(targetText);
        }
    }
    
    /// <summary>
    /// Tüm aktif typewriter animasyonlarını durdur
    /// </summary>
    private void StopAllTypewriterEffects()
    {
        foreach (var kvp in activeTypewriterCoroutines)
        {
            if (kvp.Value != null)
            {
                StopCoroutine(kvp.Value);
            }
        }
        activeTypewriterCoroutines.Clear();
    }
    
    // ========== BUTTON FADE ANIMATION ==========
    
    /// <summary>
    /// Button veya GameObject'i fade-in efekti ile göster
    /// </summary>
    private void FadeInButton(GameObject buttonObj)
    {
        if (buttonObj == null)
        {
            return;
        }
        
        // GameObject'i aktif et
        buttonObj.SetActive(true);
        
        if (!useButtonFadeEffect)
        {
            return;
        }
        
        // CanvasGroup yoksa ekle
        CanvasGroup canvasGroup = buttonObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = buttonObj.AddComponent<CanvasGroup>();
        }
        
        // Önceki fade animasyonunu durdur
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup) && activeButtonFadeCoroutines[canvasGroup] != null)
        {
            StopCoroutine(activeButtonFadeCoroutines[canvasGroup]);
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
        
        // Yeni fade-in animasyonunu başlat
        Coroutine fadeCoroutine = StartCoroutine(FadeInCanvasGroup(canvasGroup));
        activeButtonFadeCoroutines[canvasGroup] = fadeCoroutine;
    }
    
    /// <summary>
    /// Button veya GameObject'i fade-out efekti ile gizle
    /// </summary>
    private void FadeOutButton(GameObject buttonObj)
    {
        if (buttonObj == null)
        {
            return;
        }
        
        // CanvasGroup yoksa direkt gizle
        CanvasGroup canvasGroup = buttonObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            buttonObj.SetActive(false);
            return;
        }
        
        // Önceki fade animasyonunu durdur
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup) && activeButtonFadeCoroutines[canvasGroup] != null)
        {
            StopCoroutine(activeButtonFadeCoroutines[canvasGroup]);
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
        
        // Yeni fade-out animasyonunu başlat
        Coroutine fadeCoroutine = StartCoroutine(FadeOutCanvasGroup(canvasGroup, buttonObj));
        activeButtonFadeCoroutines[canvasGroup] = fadeCoroutine;
    }
    
    /// <summary>
    /// CanvasGroup'u fade-in ile göster
    /// </summary>
    private IEnumerator FadeInCanvasGroup(CanvasGroup canvasGroup)
    {
        if (canvasGroup == null)
        {
            yield break;
        }
        
        canvasGroup.alpha = 0f;
        float elapsed = 0f;
        
        while (elapsed < buttonFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / buttonFadeDuration);
            canvasGroup.alpha = t;
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
        
        // Tamamlandığında dictionary'den sil
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup))
        {
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
    }
    
    /// <summary>
    /// CanvasGroup'u fade-out ile gizle
    /// </summary>
    private IEnumerator FadeOutCanvasGroup(CanvasGroup canvasGroup, GameObject targetObj)
    {
        if (canvasGroup == null)
        {
            if (targetObj != null)
            {
                targetObj.SetActive(false);
            }
            yield break;
        }
        
        float elapsed = 0f;
        float startAlpha = canvasGroup.alpha;
        
        while (elapsed < buttonFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / buttonFadeDuration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }
        
        canvasGroup.alpha = 0f;
        
        // Animasyon bitince GameObject'i deaktive et
        if (targetObj != null)
        {
            targetObj.SetActive(false);
        }
        
        // Tamamlandığında dictionary'den sil
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup))
        {
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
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
    
    private string ReplacePlayerNameTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }
        
        return text.Replace("[PlayerName]", playerName);
    }
    
    private string NormalizeEntityName(string rawName)
    {
        if (string.IsNullOrEmpty(rawName))
        {
            return rawName;
        }
        
        return rawName.Replace("_", "'");
    }

    private void UpdateDayEndInfo(DailyChaosRecord report)
    {
        if (DayEndInfoText == null || report == null)
        {
            return;
        }

        var builder = new System.Text.StringBuilder();
        IReadOnlyList<string> dailyEvents = DungeonManager.Instance != null
            ? DungeonManager.Instance.GetLastDailyChaosEvents()
            : null;

        if (dailyEvents != null && dailyEvents.Count > 0)
        {
            foreach (var entry in dailyEvents)
            {
                builder.AppendLine(entry);
                builder.AppendLine();
            }
        }
        else if (report.events != null)
        {
            foreach (var entry in report.events)
            {
                builder.AppendLine(entry);
                builder.AppendLine();
            }
        }
        else
        {
            builder.AppendLine("Bugün herhangi bir olay kaydedilmedi.");
        }

        builder.AppendLine($"Toplam Kaos {report.chaosValue:F1} (Δ {report.chaosDelta:+0.##;-0.##;0})");
       
        
        DayEndInfoText.text = builder.ToString();
    }
    
    private void UpdateChaosUI(DailyChaosRecord report)
    {
        if (report == null)
        {
            return;
        }
        
        float normalized = Mathf.Clamp01(report.chaosValue / 100f);
        
        if (AverageStabilityFill != null)
        {
            AverageStabilityFill.fillAmount = normalized;
        }
        
        if (chaosFillImg != null)
        {
            chaosFillImg.gameObject.SetActive(true);
            if (chaosFillRoutine != null)
            {
                StopCoroutine(chaosFillRoutine);
            }
            chaosFillRoutine = StartCoroutine(AnimateChaosFill(normalized));
        }
        
        if (AverageStabilityText != null)
        {
            AverageStabilityText.text = $"Chaos Points: {report.chaosValue:F1}";
        }
    }
    
    private IEnumerator AnimateChaosFill(float targetFill)
    {
        if (chaosFillImg == null)
        {
            yield break;
        }
        
        float startFill = chaosFillImg.fillAmount;
        float duration = Mathf.Max(0.01f, chaosFillAnimationDuration);
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            chaosFillImg.fillAmount = Mathf.Lerp(startFill, targetFill, t);
            yield return null;
        }
        
        chaosFillImg.fillAmount = targetFill;
        chaosFillRoutine = null;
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
        
        // Chaos UI'yi güncelle (eğer kayıt yüklenmiş ve chaos raporu varsa)
        if (DungeonManager.Instance != null)
        {
            DailyChaosRecord currentReport = DungeonManager.Instance.GetLatestChaosReport();
            if (currentReport != null)
            {
                // Mevcut chaos değerini göster (animasyonsuz)
                if (chaosFillImg != null)
                {
                    float normalized = Mathf.Clamp01(currentReport.chaosValue / 100f);
                    chaosFillImg.fillAmount = normalized;
                    chaosFillImg.gameObject.SetActive(true);
                }
                
                if (AverageStabilityFill != null)
                {
                    float normalized = Mathf.Clamp01(currentReport.chaosValue / 100f);
                    AverageStabilityFill.fillAmount = normalized;
                }
                
                if (AverageStabilityText != null)
                {
                    AverageStabilityText.text = $"Chaos Points: {currentReport.chaosValue:F1}";
                }
            }
            else
            {
                // Yeni oyun - chaos fill image'i gizle
                if (chaosFillImg != null)
                {
                    chaosFillImg.fillAmount = 0f;
                    chaosFillImg.gameObject.SetActive(false);
                }
            }
        }
        else
        {
            // DungeonManager yok - chaos fill image'i gizle
            if (chaosFillImg != null)
            {
                chaosFillImg.fillAmount = 0f;
                chaosFillImg.gameObject.SetActive(false);
            }
        }
        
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
        
        // Chaos fill image'i sıfırla
        if (chaosFillImg != null)
        {
            chaosFillImg.fillAmount = 0f;
            chaosFillImg.gameObject.SetActive(false);
        }
        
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