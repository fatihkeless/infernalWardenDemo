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
    [SerializeField] private Text SinRecord; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Image AverageStabilityFill; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private Text AverageStabilityText; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Text DayText; // Inspector'dan Dungeon ScriptableObject atanacak
    [SerializeField] private GameObject EndOfDayObj; // Inspector'dan Dungeon ScriptableObject atanacak

    [SerializeField] private Button NextDayButton; // Inspector'dan atayın
    [SerializeField] private Button SaveExitButton; // Inspector'dan atayın

    
    [SerializeField] private Button RejectButton; // Reject button
    [SerializeField] private Button WaitlistButton; // Waitlist button
    
    private GameState gameState;
    private const string GAME_STATE_FILE = "GameState.json"; // ESKİ - Geriye dönük uyumluluk için
    private EntityData currentEntity; // Şu an gösterilen entity
    private Queue<EntityData> dailyEntityQueue = new Queue<EntityData>(); // Runtime entity queue
    
    // Günlük entity sayısı (3-5 arası)
    private const int MIN_DAILY_ENTITIES = 3;
    private const int MAX_DAILY_ENTITIES = 5;

    
    
    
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
        // Bekleyen kayıt verisi varsa yükle (PauseManager'dan geliyorsa)
        if (PendingSaveData.pendingSaveData != null)
        {
            PauseManager.LoadPendingSaveData();
        }
        else if (PendingSaveData.shouldStartNewGame)
        {
            // Yeni oyun başlatılacak
            StartNewGame();
            PendingSaveData.shouldStartNewGame = false;
        }
        else
        {
            // Eski sistem - sadece geriye dönük uyumluluk için
            // Artık PauseManager sistemi kullanılıyor, bu sadece fallback
            LoadGameState();
        }

        StartCoroutine(InitializeWithDelay());
        
        // Eğer günlük entity kuyruğu boşsa, yeni entity'ler hazırla
        if (dailyEntityQueue.Count == 0)
        {
            PrepareDailyEntities();
        }
        
        // İlk entity'yi göster (eğer varsa)
        ShowNextEntity();
        
        // UI güncellemeleri
        UpdateDayUI();
        UpdateAverageStabilityUI();
        
        // Button event'lerini bağla
        SetupButtons();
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
        
        if (WaitlistButton != null)
        {
            WaitlistButton.onClick.RemoveAllListeners();
            WaitlistButton.onClick.AddListener(OnWaitlistButtonClicked);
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
        // PauseManager'ın kayıt sistemini kullan
        SaveGameToPauseManager();
        
        // Eski kayıt sistemini de koru (geriye dönük uyumluluk için)
        SaveGameState();
        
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
        
        // Bir sonraki entity'ye geç
        ShowNextEntity();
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
        
        // Bir sonraki entity'ye geç
        ShowNextEntity();
    }
    
    /// <summary>
    /// Oyun durumunu yükle veya oluştur
    /// PauseManager sistemi kullanılıyorsa onu kullan, yoksa eski sistemi kullan
    /// </summary>
    public void LoadGameState()
    {
        // PauseManager sistemi kullanılıyorsa, onu kullan
        PauseManager pauseManager = FindObjectOfType<PauseManager>();
        if (pauseManager != null && !string.IsNullOrEmpty(pauseManager.GetCurrentSaveSlot()))
        {
            string saveSlot = pauseManager.GetCurrentSaveSlot();
            string saveFolderPath = Path.Combine(Application.dataPath, "Saves");
            string gameStatePath = Path.Combine(saveFolderPath, $"GameState_{saveSlot}.json");
            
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
                    
                    Debug.Log($"📂 Oyun durumu yüklendi (PauseManager - Slot {saveSlot}). Gün: {gameState.currentDay}, Daily Entities: {dailyEntityQueue.Count}, Waitlist: {gameState.waitlistIDs.Count}");
                    return;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"❌ Oyun durumu yüklenirken hata: {e.Message}");
                }
            }
        }
        
        // Eski sistem - Geriye dönük uyumluluk için
        string filePath = Path.Combine(Application.dataPath, GAME_STATE_FILE);
        
        if (File.Exists(filePath))
        {
            try
            {
                string jsonData = File.ReadAllText(filePath);
                gameState = JsonUtility.FromJson<GameState>(jsonData);
                
                if (gameState == null)
                {
                    gameState = new GameState();
                }
                
                // Runtime queue'yu ID'lerden oluştur
                RebuildEntityQueueFromIDs();
                
                Debug.Log($"📂 Oyun durumu yüklendi (Eski sistem). Gün: {gameState.currentDay}, Daily Entities: {dailyEntityQueue.Count}, Waitlist: {gameState.waitlistIDs.Count}");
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
    }
    
    /// <summary>
    /// Oyun durumunu kaydet
    /// PauseManager sistemi kullanılıyorsa onu kullan, yoksa eski sistemi kullan
    /// </summary>
    public void SaveGameState()
    {
        // PauseManager sistemi kullanılıyorsa, onu kullan
        PauseManager pauseManager = FindObjectOfType<PauseManager>();
        if (pauseManager != null && !string.IsNullOrEmpty(pauseManager.GetCurrentSaveSlot()))
        {
            // PauseManager.SaveGame() çağrılacak, burada sadece eski sistemi koruyoruz
            // PauseManager zaten GameState'i kaydediyor
            Debug.Log("📝 PauseManager sistemi kullanılıyor, SaveGameState atlandı");
            return;
        }
        
        // Eski sistem - Geriye dönük uyumluluk için
        try
        {
            string jsonData = JsonUtility.ToJson(gameState, true);
            string filePath = Path.Combine(Application.dataPath, GAME_STATE_FILE);
            File.WriteAllText(filePath, jsonData);
            Debug.Log("📝 Oyun durumu kaydedildi (Eski sistem)");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Oyun durumu kaydedilirken hata: {e.Message}");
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
    /// ID'ye göre entity bul
    /// </summary>
    private EntityData GetEntityByID(int entityID)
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
        int newEntityCount = Random.Range(MIN_DAILY_ENTITIES, MAX_DAILY_ENTITIES + 1);
        
        for (int i = 0; i < newEntityCount; i++)
        {
            EntityData randomEntity = GetRandomEntityFromData();
            if (randomEntity != null)
            {
                dailyEntityQueue.Enqueue(randomEntity);
                gameState.dailyEntityIDs.Add(randomEntity.ID);
            }
        }
        
        SaveGameState();
        
        Debug.Log($"📋 Günlük entity kuyruğu hazırlandı: {waitlistCount} waitlist + {newEntityCount} yeni = {dailyEntityQueue.Count} toplam");
    }
    
    /// <summary>
    /// EntityData'dan random bir entity al
    /// </summary>
    private EntityData GetRandomEntityFromData()
    {
        if (entityData == null || entityData.entityDataList == null || entityData.entityDataList.Count == 0)
        {
            return null;
        }
        
        int randomIndex = Random.Range(0, entityData.entityDataList.Count);
        return entityData.entityDataList[randomIndex];
    }
    
    /// <summary>
    /// Bir sonraki entity'yi göster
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
            DisplayEntity(currentEntity);
        }
        else
        {
            // Kuyruk boş, gün sonu geç
            Debug.Log("📅 Günlük entity kuyruğu boş. Gün sonu geçilebilir.");
            EndOfDayObj.SetActive(true);
            currentEntity = null;
            ClearEntityDisplay();
        }
    }
    
    /// <summary>
    /// Entity'yi ekranda göster
    /// </summary>
    private void DisplayEntity(EntityData entity)
    {
        if (entity == null) return;
        
        // Dungeon.selectedEntity'ye ata
        Dungeon.SetSelectedEntity(entity);
        
        // Görselleri güncelle
        UpdateEntityVisuals(entity);
        
        // UI'yi güncelle
        UpdateEntityUI(entity);
        
        Debug.Log($"👁️ Entity gösteriliyor: {((EntityName)entity.ID)} ({dailyEntityQueue.Count} kalan)");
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
        if (SinRecord != null) SinRecord.text = "";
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
        
        // UI güncellemeleri
        UpdateDayUI();
        
        // PauseManager'ın kayıt sistemini kullan
        SaveGameToPauseManager();
        
        // Eski kayıt sistemini de koru (geriye dönük uyumluluk için)
        SaveGameState();
        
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
        int randomIndex = Random.Range(0, entityData.entityDataList.Count);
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
        // Name ve Origin - aynı satırda
        if (NameOrigin != null)
        {
            string nameText = entity.Name.ToString();
            string originText = !string.IsNullOrEmpty(entity.Origin) ? entity.Origin : "Unknown";
            NameOrigin.text = $"{nameText} - {originText}";
        }
        
        // Element
        if (Element != null)
        {
            Element.text = entity.Element.ToString();
        }
        
        // DangerLevel
        if (DangerLevel != null)
        {
            DangerLevel.text = entity.DangerLevel.ToString();
        }
        
        // SinRecords - liste halinde, her bir kayıt \n ile ayrılmış
        if (SinRecord != null)
        {
            if (entity.SinRecords != null && entity.SinRecords.Count > 0)
            {
                // Tüm kayıtları \n ile birleştir
                SinRecord.text = string.Join("\n", entity.SinRecords);
            }
            else
            {
                SinRecord.text = "No sin records";
            }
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
        // Bir sonraki entity'ye geç
        ShowNextEntity();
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
        // DungeonManager'ın başlamasını bekle
        while (DungeonManager.Instance == null)
        {
            yield return null;
        }
        
        // Oyun durumunu yükle veya oluştur
        LoadGameState();
        
        // Eğer günlük entity kuyruğu boşsa, yeni entity'ler hazırla
        if (dailyEntityQueue.Count == 0)
        {
            PrepareDailyEntities();
        }
        
        // İlk entity'yi göster (eğer varsa)
        ShowNextEntity();
        
        // UI güncellemeleri
        UpdateDayUI();
        UpdateAverageStabilityUI();
        
        // Button event'lerini bağla
        SetupButtons();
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
        
        // Entity kuyruğunu temizle
        dailyEntityQueue.Clear();
        currentEntity = null;
        
        // Yeni günlük entity'leri hazırla
        PrepareDailyEntities();
        
        // UI güncellemeleri
        UpdateDayUI();
        UpdateAverageStabilityUI();
        
        // PauseManager'ın kayıt sistemini kullan
        // Eğer pendingSaveSlot varsa onu kullan, yoksa yeni oluştur
        PauseManager pauseManager = FindObjectOfType<PauseManager>();
        if (pauseManager != null)
        {
            if (!string.IsNullOrEmpty(PendingSaveData.pendingSaveSlot))
            {
                pauseManager.SetCurrentSaveSlot(PendingSaveData.pendingSaveSlot);
            }
            pauseManager.SaveGame();
        }
        
        Debug.Log("🆕 Yeni oyun başlatıldı!");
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
    /// PauseManager'ın kayıt sistemini kullanarak oyunu kaydet
    /// </summary>
    private void SaveGameToPauseManager()
    {
        PauseManager pauseManager = FindObjectOfType<PauseManager>();
        if (pauseManager != null)
        {
            pauseManager.SaveGame();
            Debug.Log("💾 Oyun PauseManager ile kaydedildi");
        }
        else
        {
            Debug.LogWarning("⚠️ PauseManager bulunamadı! Oyun kaydedilemedi.");
        }
    }
}