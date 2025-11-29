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
    
    [SerializeField] private Text NameOrigin; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text Element; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text DangerLevel; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text Dialogue; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Image AverageStabilityFill; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text AverageStabilityText; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Text DayText; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private GameObject EndOfDayObj; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Button NextDayButton; // Inspector'dan atayın
    [SerializeField] private Button SaveExitButton; // Inspector'dan atayın

    
    [SerializeField] private Button RejectButton; // Reject button
    [SerializeField] private Button AcceptButton; // Accept button
    [SerializeField] private Button WaitlistButton; // Waitlist button
    [SerializeField] private Button NextEntityButton; // Next Entity button
    
    [SerializeField] private GameObject DungeonMapObj; // Dungeon haritası (Accept'ten sonra açılır)
    
    // Entity görünürlük kontrolü
    private bool isEntityVisible = false;
    private const float FINAL_DIALOGUE_DURATION = 3f; // Son dialogue gösterilme süresi (saniye)


    
    private GameState gameState;
    private EntityPool entityPool; // Entity havuzu
    private const string GAME_STATE_FILE = "GameState.json"; // ESKİ - Geriye dönük uyumluluk için
    private const string ENTITY_POOL_FILE = "EntityPool.json"; // Entity havuzu
    private EntityData currentEntity; // Şu an gösterilen entity
    private Queue<EntityData> dailyEntityQueue = new Queue<EntityData>(); // Runtime entity queue
    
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
        
        Debug.Log($"👁️ Entity gösterildi: {((EntityName)currentEntity.ID)}");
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
        
        Debug.Log($"✅ Entity kabul edildi: {((EntityName)currentEntity.ID)} - Dungeon haritası açılıyor");
        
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
        
        Debug.Log($"❌ Entity reddedildi: {((EntityName)currentEntity.ID)}");
        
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
        
        Debug.Log($"📋 Entity waitlist'e eklendi: {((EntityName)currentEntity.ID)} (Waitlist: {gameState.waitlistIDs.Count})");
        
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
                
                // Runtime queue'yu ID'lerden oluştur
                RebuildEntityQueueFromIDs();
                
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
        string saveFolderPath = Path.Combine(Application.dataPath, "Saves");
        string entityPoolPath = Path.Combine(saveFolderPath, ENTITY_POOL_FILE);
        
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
            string saveFolderPath = Path.Combine(Application.dataPath, "Saves");
            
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
    /// ID listesinden runtime queue'yu oluştur
    /// </summary>
    private void RebuildEntityQueueFromIDs()
    {
        dailyEntityQueue.Clear();
        
        foreach (int entityID in gameState.dailyEntityIDs)
        {
            EntityData entity = GetEntityByID(entityID);
            if (entity != null)
            {
                dailyEntityQueue.Enqueue(entity);
            }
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
    
    /// <summary>
    /// Günlük entity kuyruğunu hazırla
    /// </summary>
    private void PrepareDailyEntities()
    {
        // Önce mevcut queue'yu temizle
        dailyEntityQueue.Clear();
        gameState.dailyEntityIDs.Clear();
        
        // Waitlist'teki entity ID'lerini kuyruğa ekle
        int waitlistCount = gameState.waitlistIDs.Count;
        foreach (int entityID in gameState.waitlistIDs)
        {
            EntityData entity = GetEntityByID(entityID);
            if (entity != null)
            {
                dailyEntityQueue.Enqueue(entity);
                gameState.dailyEntityIDs.Add(entityID);
            }
        }
        
        // Waitlist'i temizle (bir sonraki gün için)
        gameState.waitlistIDs.Clear();
        
        // Yeni entity'ler spawn et (3-5 arası)
        int newEntityCount = UnityEngine.Random.Range(MIN_DAILY_ENTITIES, MAX_DAILY_ENTITIES + 1);
        int addedEntityCount = 0;
        
        for (int i = 0; i < newEntityCount; i++)
        {
            EntityData randomEntity = GetRandomEntityFromData();
            if (randomEntity != null)
            {
                dailyEntityQueue.Enqueue(randomEntity);
                gameState.dailyEntityIDs.Add(randomEntity.ID);
                addedEntityCount++;
            }
            else
            {
                // EntityPool bitti!
                Debug.LogWarning($"⚠️ EntityPool'da yeterli entity yok! ({i}/{newEntityCount} eklendi)");
                break;
            }
        }
        
        // Hiç entity eklenemedi mi? (Waitlist de boş, Pool da boş)
        if (dailyEntityQueue.Count == 0)
        {
            Debug.Log("🏁 OYUN SONU! Hiç entity kalmadı.");
            TriggerGameOver();
            return;
        }
        
        SaveGameState();
        
        Debug.Log($"📋 Günlük entity kuyruğu hazırlandı: {waitlistCount} waitlist + {addedEntityCount} yeni = {dailyEntityQueue.Count} toplam");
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
    
    /// <summary>
    /// EntityData'dan random bir entity al (SADECE KULLANILMAMIŞ)
    /// </summary>
    private EntityData GetRandomEntityFromData()
    {
        if (entityData == null || entityData.entityDataList == null || entityData.entityDataList.Count == 0)
        {
            Debug.LogError("❌ Entity ScriptableObject boş!");
            return null;
        }
        
        // EntityPool kontrolü - BİTTİYSE NULL DÖN
        if (entityPool == null || !entityPool.HasAvailableEntities())
        {
            Debug.LogWarning("🏁 EntityPool bitti! Kullanılabilir entity kalmadı.");
            return null; // ✅ OYUN SONU - Null dön
        }
        
        // Random kullanılabilir entity ID'si al
        int randomEntityID = entityPool.GetRandomAvailableEntityID();
        
        if (randomEntityID == -1)
        {
            Debug.LogError("❌ Entity ID alınamadı!");
            return null;
        }
        
        // Entity'yi bul
        EntityData selectedEntity = GetEntityByID(randomEntityID);
        
        if (selectedEntity == null)
        {
            Debug.LogError($"❌ Entity bulunamadı: ID {randomEntityID} - EntityPool'dan kaldırılıyor ve tekrar deneniyor...");
            
            // ✅ Bu ID entityData'da yok, EntityPool'dan kaldır
            entityPool.availableEntityIDs.Remove(randomEntityID);
            SaveEntityPool();
            
            // ✅ Tekrar dene (recursive)
            return GetRandomEntityFromData();
        }
        
        // Entity'yi kullanılmış olarak işaretle
        entityPool.MarkEntityAsUsed(randomEntityID);
        SaveEntityPool();
        
        Debug.Log($"🎲 Entity seçildi (havuzdan): {((EntityName)selectedEntity.ID)} - Kalan: {entityPool.availableEntityIDs.Count}");
        
        return selectedEntity;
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
            // ID listesinden de sil
            if (gameState.dailyEntityIDs.Count > 0)
            {
                gameState.dailyEntityIDs.RemoveAt(0);
            }
            SaveGameState();
            
            // Entity'yi arka planda hazırla ama GİZLE
            Dungeon.SetSelectedEntity(currentEntity);
            ResetDialogueIndex();
            
            // Entity'yi gizle, Next button'u aktif et
            SetEntityVisibility(false);
            
            Debug.Log($"✅ Entity hazırlandı: {((EntityName)currentEntity.ID)} - Next button'a basarak gösterebilirsiniz");
        }
        else
        {
            // Kuyruk boş - EntityPool da boş mu kontrol et
            if (entityPool != null && !entityPool.HasAvailableEntities())
            {
                Debug.LogWarning("🏁 Kuyruk boş VE EntityPool boş! Game Over.");
                TriggerGameOver();
                return;
            }
            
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
        
        Debug.Log($"👁️ Entity hazırlandı (gizli): {((EntityName)entity.ID)} (Kalan: {dailyEntityQueue.Count})");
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
    }
    
    /// <summary>
    /// Gün sonu işlemleri
    /// </summary>
    private void EndDay()
    {
        // Gün sonu stability kaydı
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.RecordEndOfDayStability();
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
        
        Debug.Log($"🎲 Random entity seçildi: {((EntityName)selectedEntity.ID)} (ID: {selectedEntity.ID})");

        // Entity görsellerini güncelle
        UpdateEntityVisuals(selectedEntity);
        
        // Entity bilgilerini UI'ye yaz
        UpdateEntityUI(selectedEntity);
        
        // Ortalama stability slider'ını güncelle
        UpdateAverageStabilitySlider();
        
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
                Debug.Log($"🎯 Entity seçildi: {((EntityName)entity.ID)} (ID: {entity.ID})");
                
                // Entity görsellerini güncelle
                UpdateEntityVisuals(entity);
                
                // Entity bilgilerini UI'ye yaz
                UpdateEntityUI(entity);
                
                // Ortalama stability slider'ını güncelle
                UpdateAverageStabilitySlider();
                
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
                    allDialogues += "\n\n"; // İki satır boşluk bırak
                }
            }
            
            return allDialogues;
        }
        
        // Dialogue yoksa varsayılan metin
        return $"{((EntityName)entity.Name)} stands silently, waiting...";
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
        }
        
        if (AcceptButton != null)
        {
            AcceptButton.interactable = interactable;
        }
        
        if (WaitlistButton != null)
        {
            WaitlistButton.interactable = interactable;
        }
    }
    
    void Update()
    {
        // Ortalama stability slider'ını güncelle
        UpdateAverageStabilitySlider();
    }
    
    /// <summary>
    /// Ortalama stability slider'ını günceller
    /// </summary>
    private void UpdateAverageStabilitySlider()
    {
        UpdateAverageStabilityUI();
    }
    
    /// <summary>
    /// Ortalama stability UI'sini günceller (public, dışarıdan çağrılabilir)
    /// </summary>
    public void UpdateAverageStabilityUI()
    {
        if (AverageStabilityFill != null && DungeonManager.Instance != null)
        {
            float averageStability = DungeonManager.Instance.GetAverageStability();
            
            // Image fillAmount kullanarak 0-1 aralığında göster (0-100 stability için)
            AverageStabilityFill.fillAmount = averageStability / 100f;
            
            if (AverageStabilityText != null)
            {
                AverageStabilityText.text = $"{averageStability:F2}%";
            }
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
        
        // ✅ ENTITY POOL KONTROLÜ (OYUN BAŞINDA)
        if (!isNewGame && !CheckEntityPoolAvailability())
        {
            Debug.LogWarning("🏁 EntityPool boş! Oyun başlatılamıyor, Game Over gösteriliyor.");
            yield break; // Daha fazla başlatma yapma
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
        UpdateAverageStabilityUI();
        
        // Button event'lerini bağla
        SetupButtons();
        
        Debug.Log("✅ GameManager başlatıldı - Entity yüklendi");
    }
    
    /// <summary>
    /// EntityPool müsaitlik kontrolü - Boşsa Game Over göster
    /// </summary>
    private bool CheckEntityPoolAvailability()
    {
        // EntityPool null veya boş mu?
        if (entityPool == null || !entityPool.HasAvailableEntities())
        {
            Debug.LogError("❌ ENTITY POOL BOŞ! Oyun başlatılamıyor.");
            
            // PauseManager hazır olana kadar bekle
            StartCoroutine(ShowGameOverWhenReady());
            
            return false; // Pool boş
        }
        
        return true; // Pool dolu, devam edilebilir
    }
    
    /// <summary>
    /// PauseManager hazır olduğunda Game Over göster
    /// </summary>
    private IEnumerator ShowGameOverWhenReady()
    {
        // PauseManager'ın başlamasını bekle
        while (PauseManager.Instance == null)
        {
            yield return null;
        }
        
        // Küçük bir gecikme (UI'nin hazır olması için)
        yield return new WaitForSeconds(0.5f);
        
        // Game Over göster
        TriggerGameOver();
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
        gameState.dailyEntityIDs.Clear();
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
        UpdateAverageStabilityUI();
        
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
        
        // Runtime queue'yu ID'lerden oluştur
        RebuildEntityQueueFromIDs();
        
        // Entity Pool'u yükle
        LoadEntityPool();
        
        // UI güncellemeleri
        UpdateDayUI();
        UpdateAverageStabilityUI();
        
        // İlk entity'yi göster (eğer varsa)
        if (dailyEntityQueue.Count > 0)
        {
            ShowNextEntity();
        }
        
        Debug.Log($"📂 GameState yüklendi. Gün: {gameState.currentDay}, Daily Entities: {dailyEntityQueue.Count}, Waitlist: {gameState.waitlistIDs.Count}");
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