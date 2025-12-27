using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Ana oyun yöneticisi - Koordinasyon ve orkestrasyon
/// Single Responsibility Principle: Sadece manager'lar arası koordinasyonu sağlar
/// Dependency Inversion: Manager'lara interface üzerinden erişilmiyor ama gevşek bağlı
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    // Manager'lara referanslar (backing fields)
    private UIManager _uiManager;
    private AnimationManager _animationManager;
    private EntityManager _entityManager;
    private SaveLoadManager _saveLoadManager;
    private DialogueManager _dialogueManager;
    private DayManager _dayManager;

    [SerializeField] private BookScript bookScript;
    
    // Pending ListGiven event - dialogue bitince kitap açılacak
    private DailyEvent pendingListGivenEventForBook;

    public GameObject maxbuttonHide;
    
    // Property-based lazy loading
    internal UIManager uiManager
    {
        get
        {
            if (_uiManager == null) _uiManager = UIManager.Instance ?? FindObjectOfType<UIManager>();
            return _uiManager;
        }
    }
    
    internal AnimationManager animationManager
    {
        get
        {
            if (_animationManager == null) _animationManager = AnimationManager.Instance ?? FindObjectOfType<AnimationManager>();
            return _animationManager;
        }
    }
    
    internal EntityManager entityManager
    {
        get
        {
            if (_entityManager == null) _entityManager = EntityManager.Instance ?? FindObjectOfType<EntityManager>();
            return _entityManager;
        }
    }
    
    internal SaveLoadManager saveLoadManager
    {
        get
        {
            if (_saveLoadManager == null) _saveLoadManager = SaveLoadManager.Instance ?? FindObjectOfType<SaveLoadManager>();
            return _saveLoadManager;
        }
    }
    
    internal DialogueManager dialogueManager
    {
        get
        {
            if (_dialogueManager == null) _dialogueManager = DialogueManager.Instance ?? FindObjectOfType<DialogueManager>();
            return _dialogueManager;
        }
    }
    
    internal DayManager dayManager
    {
        get
        {
            if (_dayManager == null) _dayManager = DayManager.Instance ?? FindObjectOfType<DayManager>();
            return _dayManager;
        }
    }
    
    protected internal bool isEntityVisible = false;
    protected internal const float FINAL_DIALOGUE_DURATION = 5f;
    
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
            return;
        }
        
        FindManagers();
    }
    
    private void Start()
    {
        StartCoroutine(InitializeWithDelay());
    }
    
    #region Initialization
    /// <summary>
    /// Manager'ları bul (lazy initialization ile otomatik bulunacak)
    /// </summary>
    private void FindManagers()
    {
        // Property'ler lazy loading yapıyor, burada sadece kontrol ediyoruz
        StartCoroutine(VerifyManagersExist());
    }
    
    /// <summary>
    /// Manager'ların mevcut olduğunu doğrula
    /// </summary>
    private IEnumerator VerifyManagersExist()
    {
        // Kısa bir gecikme - diğer manager'ların Awake'lerinin çalışması için
        yield return new WaitForEndOfFrame();
        
        // Property'ler üzerinden erişerek lazy loading'i tetikle ve kontrol et
        if (uiManager == null) Debug.LogError("❌ UIManager bulunamadı! Scene'de UIManager komponenti ekleyin.");
        if (animationManager == null) Debug.LogError("❌ AnimationManager bulunamadı! Scene'de AnimationManager komponenti ekleyin.");
        if (entityManager == null) Debug.LogError("❌ EntityManager bulunamadı! Scene'de EntityManager komponenti ekleyin.");
        if (saveLoadManager == null) Debug.LogError("❌ SaveLoadManager bulunamadı! Scene'de SaveLoadManager komponenti ekleyin.");
        if (dialogueManager == null) Debug.LogError("❌ DialogueManager bulunamadı! Scene'de DialogueManager komponenti ekleyin.");
        if (dayManager == null) Debug.LogError("❌ DayManager bulunamadı! Scene'de DayManager komponenti ekleyin.");
        
        Debug.Log("✅ Tüm manager'lar kontrol edildi ve hazır!");
    }
    
    /// <summary>
    /// Başlatma işlemlerini sırayla yap
    /// </summary>
    private IEnumerator InitializeWithDelay()
{
    // DungeonManager'ın hazır olmasını bekle
    while (DungeonManager.Instance == null)
    {
        yield return null;
    }
    
    bool isNewGame = false;
    
    // Bekleyen kayıt verisi varsa yükle
    if (PendingSaveData.pendingSaveData != null)
    {
        PauseManager.LoadPendingSaveData();
    }
    else if (PendingSaveData.shouldStartNewGame)
    {
        StartNewGame();
        PendingSaveData.shouldStartNewGame = false;
        isNewGame = true;
    }
    else
    {
        LoadGameState();
    }
    
    // ✨ YENİ: Yeni oyun başladıysa intro video'yu oynat
    if (isNewGame)
    {
        yield return StartCoroutine(PlayIntroVideoAndWait());
    }
    
    // Yeni oyun değilse ve entity kuyruğu boşsa, hazırla
    if (!isNewGame)
    {
        if (entityManager != null && entityManager.RemainingEntityCount == 0)
        {
            PrepareDailyEntities();
        }
        ShowNextEntity();
    }
    
    // UI güncellemeleri
    if (dayManager != null && uiManager != null)
    {
        uiManager.UpdateDayUI(dayManager.CurrentDay);
    }
    
    // Chaos UI'yi güncelle
    UpdateChaosUIFromReport();
    
    // Button event'lerini bağla
    SetupButtons();
    
    // Kaydedilmiş sayfaları geri ekle (yeni oyun değilse)
    if (!isNewGame)
    {
        RestoreBookPagesFromGameState();
    }
    
    Debug.Log("✅ GameManager başlatıldı");
}
private IEnumerator PlayIntroVideoAndWait()
{
        if (VideoManager.Instance == null || VideoManager.Instance.introVideo == null)
            yield break;

        yield return StartCoroutine(VideoManager.Instance.PlayAndWait(VideoManager.Instance.introVideo, 8f));

        if (!VideoManager.Instance.lastPlayStarted)
        {
            Debug.LogWarning("Intro video başlamadı — devam ediliyor.");
        }
    }

    private IEnumerator PlayEndingAndForceEnd(VideoClip clip)
    {
        if (VideoManager.Instance == null)
        {
            Debug.LogError("❌ VideoManager bulunamadı — direkt olarak EndOfDemo yapılacak.");
            // Try to end anyway
            try { UnityEngine.SceneManagement.SceneManager.LoadScene("EndOfDemo"); } catch {}
            yield break;
        }

        yield return StartCoroutine(VideoManager.Instance.PlayAndWait(clip, 8f));

        if (!VideoManager.Instance.lastPlayStarted)
        {
            Debug.LogWarning("Ending video başlamadı — demo sonlandırılıyor (fallback).");
            try { UnityEngine.SceneManagement.SceneManager.LoadScene("EndOfDemo"); } catch { try { UnityEngine.SceneManagement.SceneManager.LoadScene("MainScene"); } catch {} }
        }
        else
        {
            SceneManager.LoadScene("MainScene");
            Debug.Log("Ending video oynatıldı ve bitti — VideoManager.OnVideoFinished yüklenmiş olabilir.");
        }
    }

    /// <summary>
    /// Button event'lerini bağla
    /// </summary>
    private void SetupButtons()
    {
        if (uiManager == null) return;
        
        uiManager.OnRejectClicked += OnRejectButtonClicked;
        uiManager.OnAcceptClicked += OnAcceptButtonClicked;
        uiManager.OnWaitlistClicked += OnWaitlistButtonClicked;
        uiManager.OnNextEntityClicked += OnNextEntityButtonClicked;
        uiManager.OnNextDayClicked += OnNextDayButtonClicked;
        uiManager.OnSaveExitClicked += OnSaveExitClicked;
        uiManager.OnListGivenAcceptClicked += OnListGivenAcceptButtonClicked;
        uiManager.OnListGivenRejectClicked += OnListGivenRejectButtonClicked;
        
        // DialogueManager event'ini dinle
        if (dialogueManager != null)
        {
            dialogueManager.OnDialoguesCompleted += OnDialoguesCompleted;
        }
        
        SetEntityVisibility(false);
    }
    
    // ListGiven için tutulacak mevcut event
    private DailyEvent currentListGivenEvent;
    #endregion
    
    #region Button Event Handlers
    private void OnNextDayButtonClicked()
    {
        TryProceedToNextDay();
    }
    
    private void OnSaveExitClicked()
    {
        SaveGameState();
        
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
    
    private void OnNextEntityButtonClicked()
    {
        if (entityManager == null || entityManager.CurrentEntity == null)
        {
            Debug.LogWarning("⚠️ Gösterilecek entity yok!");
            return;
        }
        
        // Entity gösterilir gösterilmez ListGiven kontrolü yap ve varsa hemen kabul et
        CheckAndAcceptListGivenImmediately(entityManager.CurrentEntity);
        
        SetEntityVisibility(true);
        UpdateEntityUI(entityManager.CurrentEntity);
        
        Debug.Log($"👁️ Entity gösterildi: {entityManager.GetEntityDisplayName(entityManager.CurrentEntity)}");
    }
    
    private void OnAcceptButtonClicked()
    {
        if (entityManager == null || entityManager.CurrentEntity == null)
        {
            Debug.LogWarning("⚠️ Kabul edilecek entity yok!");
            return;
        }
        
        Debug.Log($"✅ Entity kabul edildi: {entityManager.GetEntityDisplayName(entityManager.CurrentEntity)}");
        
        if (uiManager != null)
        {
            uiManager.SetDungeonMapActive(true);
        }
    }
    
    private void OnRejectButtonClicked()
    {
        if (entityManager == null || entityManager.CurrentEntity == null)
        {
            Debug.LogWarning("⚠️ Reddedilecek entity yok!");
            return;
        }
        
        EntityData rejectedEntity = entityManager.CurrentEntity;
        Debug.Log($"❌ Entity reddedildi: {entityManager.GetEntityDisplayName(rejectedEntity)}");
        
        // ListGiven eventlerini kontrol et - reddedilen entity listede mi?
        CheckIfEntityIsInAcceptedList(rejectedEntity, false);
        
        ShowFinalDialogueAndClear(false);
    }
    
    private void OnWaitlistButtonClicked()
    {
        if (entityManager == null || entityManager.CurrentEntity == null || dayManager == null)
        {
            Debug.LogWarning("⚠️ Waitlist'e eklenecek entity yok!");
            return;
        }
        
        var gameState = dayManager.GetGameState();
        if (!gameState.waitlistIDs.Contains(entityManager.CurrentEntity.ID))
        {
            gameState.waitlistIDs.Add(entityManager.CurrentEntity.ID);
            SaveGameState();
        }
        
        Debug.Log($"📋 Entity waitlist'e eklendi: {entityManager.GetEntityDisplayName(entityManager.CurrentEntity)}");
        ShowFinalDialogueAndClear(false);
    }
    #endregion
    
    #region Entity Management
    /// <summary>
    /// Entity'yi göster/gizle
    /// </summary>
    private void SetEntityVisibility(bool visible)
    {
        isEntityVisible = visible;
        
        if (uiManager != null)
        {
            uiManager.SetEntityVisibility(visible);
            uiManager.SetButtonsInteractable(visible, true);
        }
        
        if (!visible && animationManager != null)
        {
            animationManager.StopAllTypewriterEffects();
        }
        else if (visible && entityManager != null && entityManager.CurrentEntity != null)
        {
            uiManager?.UpdateEntityVisuals(entityManager.CurrentEntity);
        }
    }
    
    /// <summary>
    /// Entity UI'sini güncelle
    /// </summary>
    private void UpdateEntityUI(EntityData entity)
{
    if (entity == null || dialogueManager == null || uiManager == null) return;
    
    // Dialogue'ları birikimli olarak 3 saniye aralıklarla göster
    dialogueManager.ShowDialoguesSequentially(uiManager.DialogueText, entity);
    
    if (animationManager != null && uiManager.EntityNameText != null)
    {
        animationManager.ShowTextWithTypewriter(
            uiManager.EntityNameText, 
            entityManager.GetEntityDisplayName(entity));
    }
}
    
    /// <summary>
    /// Son dialogue'u göster ve temizle
    /// </summary>
    private void ShowFinalDialogueAndClear(bool isAccepted)
    {
        if (entityManager == null || entityManager.CurrentEntity == null) return;
        
        // Entity görünürlüğünü koru - bekleme süresi sonuna kadar görünür kalmalı
        if (!isEntityVisible)
        {
            SetEntityVisibility(true);
        }
        
        if (dialogueManager != null && uiManager != null && uiManager.DialogueText != null)
        {
            string finalDialogue = dialogueManager.GetFinalDialogue(entityManager.CurrentEntity, isAccepted);
            dialogueManager.ShowDialogue(uiManager.DialogueText, finalDialogue);
        }
        
        if (uiManager != null)
        {
            uiManager.SetButtonsInteractable(false, false);
        }
        
        StartCoroutine(ClearEntityAfterDelay());
    }
    
    /// <summary>
    /// Belli süre sonra entity'yi temizle
    /// </summary>
    private IEnumerator ClearEntityAfterDelay()
    {
        yield return new WaitForSeconds(FINAL_DIALOGUE_DURATION);
        SetEntityVisibility(false);
        ShowNextEntity();
    }
    
    /// <summary>
    /// Bir sonraki entity'yi göster
    /// </summary>
    private void ShowNextEntity()
    {
        if (entityManager == null) return;
        
        EntityData nextEntity = entityManager.DequeueNextEntity();
        
        if (nextEntity != null)
        {
            Dungeon.SetSelectedEntity(nextEntity);
            dialogueManager?.ResetDialogueIndex();
            SetEntityVisibility(false);
            
            Debug.Log($"✅ Entity hazırlandı: {entityManager.GetEntityDisplayName(nextEntity)}");
        }
        else
        {
            Debug.Log("📅 Günlük entity kuyruğu boş. Gün sonu geçilebilir.");
            
            if (uiManager != null)
            {
                uiManager.SetEndOfDayPanelActive(true);
            }
            
            if (dayManager != null)
            {
                dayManager.EndDay();
            }
        }
    }
    
    /// <summary>
    /// Entity dungeon'a yerleştirildiğinde
    /// </summary>
    public void OnEntityPlaced()
    {
        ShowFinalDialogueAndClear(true);
    }
    
    /// <summary>
    /// Entity kabul edildiğinde (dungeon'a yerleştirildiğinde)
    /// </summary>
    public void OnEntityAccepted(EntityData entity)
    {
        // Entity kabul edildi ama execute edilmedi - şimdilik sadece debug
        Debug.Log($"✅ Entity kabul edildi (dungeon'a yerleştirildi): {entityManager?.GetEntityDisplayName(entity)}");
        
        // ListGiven kontrolü - entity listede varsa ve kabul edildiyse (execute edilmediyse)
        // Şimdilik debug - daha sonra farklı bir mantık eklenebilir
        // Bu çağrı, entity'nin gerçekten dungeon'a yerleştirildiği noktada çağrılıyor,
        // dolayısıyla execute=true (yerleştirildi) olarak işaretleyelim.
        CheckIfEntityIsInAcceptedList(entity, true);
    }
    #endregion
    
    #region Day Management
    /// <summary>
    /// Günlük entity'leri hazırla
    /// </summary>
    private void PrepareDailyEntities()
    {
        if (dayManager == null || entityManager == null) return;
        
        var gameState = dayManager.GetGameState();
        var routine = dayManager.GetRoutineForDay(dayManager.CurrentDay);
        
        bool success = entityManager.PrepareDailyEntities(gameState.waitlistIDs, routine);
        
        if (!success)
        {
            TriggerGameOver();
            return;
        }
        
        gameState.waitlistIDs.Clear();
        dayManager.RefreshRoutineEventsForCurrentDay();
        
        // DemoEnd kontrolü (entity ile ilgisi yok, gün başında kontrol edilir)
        CheckForDemoEndEvent();
        
        SaveGameState();
        
        Debug.Log($"📋 Günlük entity kuyruğu hazırlandı. Toplam: {entityManager.RemainingEntityCount}");
    }
    
    /// <summary>
    /// DemoEnd eventini kontrol et
    /// </summary>
    private void CheckForDemoEndEvent()
    {
        if (dayManager == null) return;
        
        var currentEvents = dayManager.CurrentDailyEvents;
        if (currentEvents == null) return;
        
        foreach (var dailyEvent in currentEvents)
        {
            if (dailyEvent.conditionType == EventConditionType.DemoEnd)
            {
                Debug.Log($"🎮 ========== DEMO END EVENT TETİKLENDİ ==========");
                Debug.Log($"🎮 Event: {dailyEvent.eventResult}");
                Debug.Log($"🎮 Gün: {dayManager.CurrentDay}");
                Debug.Log($"🎮 Demo sonu geldi!");
                Debug.Log($"🎮 ===============================================");
                
                TriggerGameOver();
                return;
            }
        }
    }
    
    /// <summary>
    /// Oyun sonu tetikle
    /// </summary>
    private void TriggerGameOver()
    {
        Debug.Log($"🎮 ========== OYUN SONU TETİKLENDİ ==========");
        Debug.Log($"🎮 Gün: {dayManager?.CurrentDay}");
        Debug.Log($"🎮 Sebep: Entity hazırlanamadı veya oyun bitti");
        Debug.Log($"🎮 ==========================================");
        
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
    /// Sonraki güne geç
    /// </summary>
    private void TryProceedToNextDay()
    {
        if (entityManager == null || dayManager == null) return;
        
        if (entityManager.RemainingEntityCount > 0)
        {
            Debug.LogWarning($"⚠️ Gün henüz bitmedi. Kalan entity sayısı: {entityManager.RemainingEntityCount}");
            return;
        }
        
        if (!dayManager.IsDayComplete)
        {
            dayManager.EndDay();
            if (!dayManager.IsDayComplete)
            {
                Debug.LogWarning("⚠️ Gün sonu raporu oluşturulamadı.");
                return;
            }
        }
        
        StartNextDay();
    }
    
    /// <summary>
    /// Yeni güne başla
    /// </summary>
    private void StartNextDay()
    {
        if (dayManager == null) return;
        
        if (!dayManager.StartNextDay())
        {
            return;
        }
        
        if (uiManager != null)
        {
            uiManager.SetEndOfDayPanelActive(false);
            uiManager.UpdateDayUI(dayManager.CurrentDay);
        }
        
        // Entity sürelerini azalt ve bitenleri tahliye et
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.ProcessEntityDurations();
        }
        
        PrepareDailyEntities();
        
        if (entityManager.RemainingEntityCount == 0)
        {
            Debug.LogWarning("⚠️ Yeni gün entity'leri hazırlanamadı.");
            return;
        }
        
        SaveGameState();
        
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.SaveDungeonDatabase();
        }
        
        ShowNextEntity();
        
        Debug.Log($"🌅 Yeni gün başladı! Gün: {dayManager.CurrentDay}");
    }
    #endregion
    
    #region Save/Load
    /// <summary>
    /// Oyun durumunu yükle
    /// </summary>
    public void LoadGameState()
    {
        if (saveLoadManager == null || dayManager == null || entityManager == null) return;
        
        var gameState = saveLoadManager.LoadGameState();
        dayManager.SetGameState(gameState);
        
        var entityPool = saveLoadManager.LoadEntityPool();
        entityManager.SetEntityPool(entityPool);
        
        // Kaydedilmiş sayfaları geri ekle
        RestoreBookPagesFromGameState();
        
        Debug.Log($"📂 Oyun durumu yüklendi. Gün: {dayManager.CurrentDay}");
    }
    
    /// <summary>
    /// Oyun durumunu kaydet
    /// </summary>
    public void SaveGameState()
    {
        if (saveLoadManager == null || dayManager == null || entityManager == null) return;
        
        saveLoadManager.SaveGameState(dayManager.GetGameState());
        saveLoadManager.SaveEntityPool(entityManager.GetEntityPool());
    }
    
    /// <summary>
    /// Yeni oyun başlat
    /// </summary>
    public void StartNewGame()
    {
        if (dayManager == null || entityManager == null) return;
        
        dayManager.ResetForNewGame();
        entityManager.InitializeEntityPool();
        entityManager.ClearEntityQueue();
        
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.StartNewGame();
        }
        
        PrepareDailyEntities();
        ShowNextEntity();
        
        if (uiManager != null)
        {
            uiManager.UpdateDayUI(dayManager.CurrentDay);
           // uiManager.SetChaosFillActive(false);
        }
        
        SaveGameState();
        
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.SaveDungeonDatabase();
        }
        
        Debug.Log($"🆕 Yeni oyun başlatıldı!");
    }
    #endregion
    
    #region Helper Methods
    /// <summary>
    /// Chaos ve Temperature UI'yi rapordan güncelle
    /// </summary>
    private void UpdateChaosUIFromReport()
    {
        if (DungeonManager.Instance == null || uiManager == null) return;
        
        DailyChaosRecord currentReport = DungeonManager.Instance.GetLatestChaosReport();
        
        // CHAOS UI'yi güncelle (AverageStabilityFill - End of Day)
        if (currentReport != null)
        {
            uiManager.UpdateChaosUI(currentReport.chaosValue, 100f);
        }
        
        // TEMPERATURE UI'yi güncelle (ChaosFillImage - Her placement'ta)
        if (DungeonManager.Instance.GetDungeonDatabase() != null)
        {
            float temperature = DungeonManager.Instance.GetDungeonDatabase().temperature;
            uiManager.UpdateTemperatureUI(temperature, 100f);
        }
    }
    
    /// <summary>
    /// Şu anki günü al
    /// </summary>
    public int GetCurrentDay()
    {
        return dayManager != null ? dayManager.CurrentDay : 1;
    }
    
    /// <summary>
    /// Kalan entity sayısını al
    /// </summary>
    public int GetRemainingEntityCount()
    {
        return entityManager != null ? entityManager.RemainingEntityCount : 0;
    }
    
    /// <summary>
    /// Güncel daily event'leri al
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<DailyEvent> GetCurrentDailyEvents()
    {
        return dayManager != null ? dayManager.CurrentDailyEvents : null;
    }
    
    /// <summary>
    /// ID'ye göre entity al (DungeonManager için)
    /// </summary>
    public EntityData GetEntityByID(int entityID)
    {
        return entityManager != null ? entityManager.GetEntityByID(entityID) : null;
    }
    
    /// <summary>
    /// GameState'i al (PauseManager için)
    /// </summary>
    public GameState GetGameState()
    {
        return dayManager != null ? dayManager.GetGameState() : new GameState();
    }
    
    /// <summary>
    /// GameState'i set et (PauseManager için)
    /// </summary>
    public void SetGameState(GameState newGameState)
    {
        if (dayManager == null || entityManager == null) return;
        
        dayManager.SetGameState(newGameState);
        
        if (uiManager != null)
        {
            uiManager.UpdateDayUI(dayManager.CurrentDay);
        }
        
        PrepareDailyEntities();
        ShowNextEntity();
        
        // Kaydedilmiş sayfaları geri ekle
        RestoreBookPagesFromGameState();
        
        Debug.Log($"📂 GameState yüklendi. Gün: {dayManager.CurrentDay}");
    }
    
    /// <summary>
    /// ListGiven eventi için BookScript'e sayfa ekle
    /// </summary>
    private void AddBookPageForListEvent(DailyEvent listEvent)
{
    if (listEvent == null)
    {
        Debug.LogWarning("⚠️ ListEvent null!");
        return;
    }
    if (bookScript == null)
    {
        Debug.LogWarning($"⚠️ BookScript bulunamadı! Sayfa eklenemedi: {listEvent.eventResult}");
        return;
    }
    if (listEvent.bookPage == null)
    {
        Debug.LogWarning($"⚠️ ListGiven event '{listEvent.eventResult}' için bookPage GameObject atanmamış!");
        return;
    }

    string specialListText = "";
    if (listEvent.specialList != null && listEvent.specialList.Count > 0)
    {
        specialListText = $"Special List:\n\n{string.Join("\n", listEvent.specialList)}";
          Debug.Log(listEvent.bookPage);
        listEvent.bookPage.GetComponentInChildren<Text>().text = specialListText;
    }
    else
    {
        specialListText = "No special list available.";
    }
    
    // Sayfayı ekle ve index'i al
    int addedPageIndex = bookScript.AddStaticPage(listEvent.bookPage);
    
    Debug.Log($"📖 ========== KİTABA SAYFA EKLENDİ ==========");
    Debug.Log($"📖 Event: {listEvent.eventResult}");
    Debug.Log($"📖 Sayfa GameObject: {listEvent.bookPage.name}");
    Debug.Log($"📖 Eklenen sayfa index: {addedPageIndex}");
    Debug.Log($"📖 Toplam statik sayfa sayısı: {bookScript.GetStaticPages().Count}");
    Debug.Log($"📖 ==========================================");
    
    // Kitabı aç ve yeni eklenen sayfaya git
    if (addedPageIndex >= 0)
    {
        
        
        // RefreshPageList çağır (dinamik güncellemeler için)
        bookScript.RefreshPageList();
        
        // Yeni sayfaya transition ile geç
        StartCoroutine(JumpToNewPageAfterDelay(bookScript.GetStaticPages().Count));
        StartCoroutine(jumpMaxObjectHideDelay());
    }
}
private IEnumerator JumpToNewPageAfterDelay(int pageIndex)
{
    // Bir frame bekle ki sayfa tam olarak hazır olsun
    yield return new WaitForSeconds(1f);
    // BookScript GameObject'ini aktif et (eğer kapalıysa)
        if (!bookScript.gameObject.activeSelf)
        {
            bookScript.gameObject.SetActive(true);
        }
    
    // Sayfaya atla
    bookScript.JumpToPageByIndex(pageIndex);
    
    Debug.Log($"📖 Kitap yeni eklenen sayfaya açıldı (Index: {pageIndex})");
}

private IEnumerator jumpMaxObjectHideDelay(){
    yield return new WaitForSeconds(5f);
    maxbuttonHide.SetActive(true);
}
    
    /// <summary>
    /// Oyun yüklendiğinde kaydedilmiş sayfaları geri ekle
    /// </summary>
    private void RestoreBookPagesFromGameState()
    {
        if (dayManager == null)
        {
            Debug.LogWarning("⚠️ DayManager bulunamadı! Sayfalar geri eklenemedi.");
            return;
        }
        
        var gameState = dayManager.GetGameState();
        if (gameState == null || gameState.acceptedListEvents == null)
        {
            Debug.Log("📖 Kaydedilmiş ListGiven event yok, sayfa geri ekleme atlandı.");
            return;
        }
        
        if (gameState.acceptedListEvents.Count == 0)
        {
            Debug.Log("📖 Kabul edilmiş liste event'i yok, sayfa geri ekleme atlandı.");
            return;
        }
        
       
        if (bookScript == null)
        {
            Debug.LogWarning("⚠️ BookScript bulunamadı! Kaydedilmiş sayfalar geri eklenemedi.");
            return;
        }
        
        Debug.Log($"📖 Kaydedilmiş sayfalar geri ekleniyor. Kabul edilmiş event sayısı: {gameState.acceptedListEvents.Count}");
        
        // Güncel eventleri al (boş olabilir, o yüzden tüm routine'lerde arayacağız)
        var currentEvents = dayManager.CurrentDailyEvents;
        
        int restoredCount = 0;
        
        foreach (var acceptedEvent in gameState.acceptedListEvents)
        {
            if (string.IsNullOrEmpty(acceptedEvent.bookPageName))
            {
                continue;
            }
            
            // EventResult'a göre güncel event'i bul
            DailyEvent matchingEvent = null;
            foreach (var dailyEvent in currentEvents)
            {
                if (dailyEvent.eventResult == acceptedEvent.eventResult && dailyEvent.bookPage != null)
                {
                    matchingEvent = dailyEvent;
                    break;
                }
            }
            
            // Eğer güncel eventlerde bulunamazsa, tüm routine'lerde ara
            if (matchingEvent == null)
            {
                // DayManager üzerinden routine source'a eriş
                var routineForDay = dayManager.GetRoutineForDay(acceptedEvent.day);
                if (routineForDay != null && routineForDay.Events != null)
                {
                    foreach (var evt in routineForDay.Events)
                    {
                        if (evt.eventResult == acceptedEvent.eventResult && evt.bookPage != null)
                        {
                            matchingEvent = evt;
                            break;
                        }
                    }
                }
                
                // Hala bulunamadıysa, tüm günlerde ara
                if (matchingEvent == null)
                {
                    for (int day = 1; day <= 10; day++) // Maksimum 10 gün varsayımı
                    {
                        var routine = dayManager.GetRoutineForDay(day);
                        if (routine != null && routine.Events != null)
                        {
                            foreach (var evt in routine.Events)
                            {
                                if (evt.eventResult == acceptedEvent.eventResult && evt.bookPage != null)
                                {
                                    matchingEvent = evt;
                                    break;
                                }
                            }
                        }
                        if (matchingEvent != null) break;
                    }
                }
            }
            
            if (matchingEvent != null && matchingEvent.bookPage != null)
            {
                // Sayfa zaten eklenmiş mi kontrol et (isim bazlı, Clone olabilir)
                var existingPages = bookScript.GetStaticPages();
                bool alreadyAdded = false;
                string targetPageName = matchingEvent.bookPage.name;
                
                foreach (var page in existingPages)
                {
                    if (page != null)
                    {
                        string pageName = page.name;
                        // Hem orijinal isim hem de (Clone) eklenmiş halini kontrol et
                        if (pageName == targetPageName || 
                            pageName == targetPageName + "(Clone)" || 
                            pageName.Replace("(Clone)", "") == targetPageName)
                        {
                            alreadyAdded = true;
                            Debug.Log($"📖 Sayfa zaten mevcut: {pageName}");
                            break;
                        }
                    }
                }
                
                if (!alreadyAdded)
                {
                    Debug.Log($"📖 Kaydedilmiş sayfa geri ekleniyor: {targetPageName} (Event: {acceptedEvent.eventResult})");
                  
                    restoredCount++;
                    Debug.Log($"✅ Kaydedilmiş sayfa geri eklendi: {targetPageName} (Event: {acceptedEvent.eventResult})");
                }
            }
            else
            {
                Debug.LogWarning($"⚠️ Matching event bulunamadı veya bookPage null: {acceptedEvent.eventResult}");
            }
        }
        
        if (restoredCount > 0)
        {
            Debug.Log($"📖 Toplam {restoredCount} kaydedilmiş sayfa geri eklendi.");
            // PageList'i yenile
            bookScript.RefreshPageList();
        }
        else
        {
            Debug.Log("📖 Geri eklenen sayfa yok (zaten mevcut veya matching event bulunamadı).");
        }
    }
    
    /// <summary>
    /// Entity Pool'u al (PauseManager için)
    /// </summary>
    public EntityPool GetEntityPool()
    {
        return entityManager != null ? entityManager.GetEntityPool() : new EntityPool();
    }
    
    /// <summary>
    /// Entity Pool'u set et (PauseManager için)
    /// </summary>
    public void SetEntityPool(EntityPool newEntityPool)
    {
        if (entityManager != null)
        {
            entityManager.SetEntityPool(newEntityPool);
        }
    }
    #endregion
    
    #region ListGiven Event Management
    /// <summary>
    /// Dialoglar tamamlandığında çağrılır - Pending ListGiven varsa kitabı aç
    /// </summary>
    private void OnDialoguesCompleted()
    {
        if (entityManager == null || entityManager.CurrentEntity == null)
        {
            return;
        }
        
        Debug.Log($"✅ Dialoglar tamamlandı");
        
        // Eğer pending ListGiven event varsa, şimdi kitabı aç
        if (pendingListGivenEventForBook != null)
        {
            Debug.Log($"📖 Pending ListGiven event var, kitap açılıyor: {pendingListGivenEventForBook.eventResult}");
            OpenBookForListGivenEvent(pendingListGivenEventForBook);
            
            // Kısa bekleme sonra karakteri temizle ve akışı devam ettir
            StartCoroutine(ContinueAfterListGiven());
            
            pendingListGivenEventForBook = null;
        }
    }
    
    /// <summary>
    /// Entity geldiğinde anında ListGiven kontrolü yap ve varsa kabul et (ama kitap açma)
    /// </summary>
    private void CheckAndAcceptListGivenImmediately(EntityData entity)
    {
        if (dayManager == null || entity == null) return;
        
        var gameState = dayManager.GetGameState();
        var currentEvents = dayManager.CurrentDailyEvents;
        
        if (currentEvents == null) return;
        
        // Entity'nin EntityName'ini al
        EntityName entityName = entity.Name != EntityName.Null ? entity.Name : (EntityName)entity.ID;
        
        foreach (var dailyEvent in currentEvents)
        {
            // ListGiven kontrolü - entityA dolu ve entityB null olmalı
            if (dailyEvent.conditionType == EventConditionType.ListGiven)
            {
                // entityA mevcut entity ile eşleşiyor mu ve entityB null mı?
                if (dailyEvent.entityA == entityName && dailyEvent.entityB == EntityName.Null)
                {
                    // Bu event zaten kabul edilmiş mi kontrol et
                    bool alreadyAccepted = false;
                    maxbuttonHide.SetActive(false);
                    foreach (var acceptedEvent in gameState.acceptedListEvents)
                    {
                        if (acceptedEvent.day == dayManager.CurrentDay && 
                            acceptedEvent.eventResult == dailyEvent.eventResult)
                        {
                            alreadyAccepted = true;
                            break;
                        }
                    }
                    
                    if (!alreadyAccepted)
                    {
                        Debug.Log($"📋 Entity {entityName} için ListGiven eventi bulundu! ANINDA kabul ediliyor...");
                        
                        // Reject ve Accept butonlarını TAMAMEN gizle
                        if (uiManager != null)
                        {
                           
                           
                        }
                        
                        // Eventi hemen kabul et (ama kitap açma)
                        AcceptListGivenEventWithoutBook(dailyEvent);
                        
                        // Pending event olarak sakla (dialogue bitince kitap açılacak)
                        pendingListGivenEventForBook = dailyEvent;
                        
                        return; // Tek seferde bir event
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Mevcut entity için ListGiven kontrolü yap (3 saniye gecikme ile)
    /// </summary>
    private IEnumerator CheckListGivenForCurrentEntity(float delaySeconds)
    {
        if (entityManager == null || entityManager.CurrentEntity == null)
        {
            yield break;
        }
        
        EntityData currentEntity = entityManager.CurrentEntity;
        yield return new WaitForSeconds(delaySeconds);
        
        // Entity hala aynı mı kontrol et
        if (entityManager.CurrentEntity != currentEntity)
        {
            yield break;
        }
        
        CheckForListGivenForEntity(currentEntity);
    }
    
    /// <summary>
    /// Belirli bir entity için ListGiven eventlerini kontrol et
    /// </summary>
    private void CheckForListGivenForEntity(EntityData entity)
    {
        if (dayManager == null || entity == null) return;
        
        var gameState = dayManager.GetGameState();
        var currentEvents = dayManager.CurrentDailyEvents;
        
        if (currentEvents == null) return;
        
        // Entity'nin EntityName'ini al
        EntityName entityName = entity.Name != EntityName.Null ? entity.Name : (EntityName)entity.ID;
        
        foreach (var dailyEvent in currentEvents)
        {
            // ListGiven kontrolü - entityA dolu ve entityB null olmalı
            if (dailyEvent.conditionType == EventConditionType.ListGiven)
            {
                // entityA mevcut entity ile eşleşiyor mu ve entityB null mı?
                if (dailyEvent.entityA == entityName && dailyEvent.entityB == EntityName.Null)
                {
                    // Bu event zaten kabul edilmiş mi kontrol et
                    bool alreadyAccepted = false;
                    foreach (var acceptedEvent in gameState.acceptedListEvents)
                    {
                        if (acceptedEvent.day == dayManager.CurrentDay && 
                            acceptedEvent.eventResult == dailyEvent.eventResult)
                        {
                            alreadyAccepted = true;
                            break;
                        }
                    }
                    
                    if (!alreadyAccepted)
                    {
                        // 3 saniye sonra paneli aç
                        Debug.Log($"📋 Entity {entityName} için ListGiven eventi bulundu! Panel açılacak...");
                        ShowListGivenAcceptDialog(dailyEvent);
                        return; // Tek seferde bir dialog göster
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// ListGiven eventi için kabul dialogunu göster
    /// </summary>
    private void ShowListGivenAcceptDialog(DailyEvent listEvent)
    {
        if (listEvent == null || uiManager == null)
        {
            Debug.LogWarning("⚠️ ListGiven event veya UIManager null!");
            return;
        }
        
        currentListGivenEvent = listEvent;
        
        Debug.Log($"📋 ========== LIST GIVEN EVENT TETİKLENDİ ==========");
        Debug.Log($"📋 Event: {listEvent.eventResult}");
        Debug.Log($"📋 Gün: {dayManager?.CurrentDay}");
        Debug.Log($"📋 Liste ({listEvent.specialList?.Count} kişi): {string.Join(", ", listEvent.specialList)}");
        Debug.Log($"📋 Hedef Entity: {listEvent.listTargetEntity}");
        Debug.Log($"📋 Özel Ending: {listEvent.specialEndingVideo}");
        Debug.Log($"📋 =================================================");
        
        
        
        // Otomatik kabul: UI'de Yes/No görünmeyecek, görevi otomatik kabul edip
        // kitabı açacağız ve akışı diyalog ile devam ettireceğiz.
        AcceptListGivenEvent(listEvent);

        // Gizli panel varsa kapat
        uiManager.HideListGivenPanel();

        // Kitabı aç ve son eklenen dinamik sayfaya atla
       
        if (bookScript != null)
        {
            bookScript.RefreshPageList();
            var dynPages = bookScript.GetStaticPages();
            if (dynPages != null && dynPages.Count > 0)
            {
                // Son eklenen dinamik sayfayı bul (isim eşleşmesi ile)
                GameObject target = null;
                for (int i = dynPages.Count - 1; i >= 0; i--)
                {
                    var p = dynPages[i];
                    if (p != null && listEvent.bookPage != null && p.name.Replace("(Clone)", "") == listEvent.bookPage.name)
                    {
                        target = p;
                        break;
                    }
                }

                // Eğer bulunamazsa son dinamik sayfaya atla
                if (target == null)
                {
                    target = dynPages[6];

                }

                // Aç ve atla (güvenli helper)
                bookScript.OpenAndJumpToPage(target);
            }
        }

        

        // Kısa bekleme sonra karakteri temizle ve akışı devam ettir
        StartCoroutine(ContinueAfterListGiven());
    }

    private IEnumerator ContinueAfterListGiven()
    {
        yield return new WaitForSeconds(FINAL_DIALOGUE_DURATION);
        
        // Butonları tekrar göster
        if (uiManager != null)
        {
            uiManager.HideDecisionButtons(false);
           
        }
        
        SetEntityVisibility(false);
        ShowNextEntity();
    }

    /// <summary>
    /// Kale ending koşullarını kontrol eder: kabul edilmiş listedeki tüm kişiler
    /// dungeon'lara yerleştirilmiş olmalı ve her biri 8 gün (selected 7 gün) olarak kaydedilmiş olmalı.
    /// Eğer herhangi biri eksik veya yanlış kayıtlıysa, koşul başarısız olur.
    /// </summary>
    private bool CheckKaleEndingConditions(AcceptedListEvent acceptedEvent)
    {
        if (acceptedEvent == null) return false;
        if (acceptedEvent.specialList == null || acceptedEvent.specialList.Count < 3) return false;
        if (DungeonManager.Instance == null || entityManager == null) return false;

        var dm = DungeonManager.Instance;

        // Tüm listedeki kişiler için placement ve duration kontrolü yap
        foreach (var en in acceptedEvent.specialList)
        {
            EntityData ed = entityManager.GetEntityByName(en);

            // Bulunamazsa ID bazlı arama
            if (ed == null)
            {
                int enumValue = (int)en;
                ed = entityManager.GetEntityByID(enumValue);
                if (ed == null)
                {
                    Debug.Log($"ℹ️ CheckKaleEndingConditions: Entity bulunamadı (name/id): {en} / {enumValue}");
                    return false;
                }
            }

            int entityID = ed.ID;
            bool placedWithCorrectDuration = false;

            // DungeonManager içindeki tüm dungeon'ları kontrol et
            foreach (var kvp in dm.dungeonDataDict)
            {
                var dData = kvp.Value;
                if (dData == null || dData.registeredEntityIDs == null) continue;

                if (dData.registeredEntityIDs.Contains(entityID))
                {
                    // Süre kontrolü: selectedDurationDays == 7 → remainingDays == 8
                    var durationRecord = dData.entityDurations != null ? dData.entityDurations.Find(d => d.entityID == entityID) : null;
                    if (durationRecord == null)
                    {
                        Debug.Log($"ℹ️ CheckKaleEndingConditions: Süre kaydı bulunamadı for entity {entityID} in dungeon {dData.dungeonID}");
                        placedWithCorrectDuration = false;
                    }
                    else if (durationRecord.remainingDays == 8)
                    {
                        placedWithCorrectDuration = true;
                    }
                    else
                    {
                        Debug.Log($"ℹ️ CheckKaleEndingConditions: Yanlış süre for entity {entityID} in dungeon {dData.dungeonID} => remainingDays={durationRecord.remainingDays}");
                        placedWithCorrectDuration = false;
                    }

                    break;
                }
            }

            if (!placedWithCorrectDuration)
            {
                return false;
            }
        }

        // Tüm kişiler doğru şekilde yerleştirilmiş ve 8 gün olarak kaydedilmiş
        return true;
    }
    
    /// <summary>
    /// ListGiven panel'deki Kabul butonuna tıklandığında
    /// </summary>
    private void OnListGivenAcceptButtonClicked()
{
    if (currentListGivenEvent == null)
    {
        Debug.LogWarning("⚠️ Kabul edilecek ListGiven event yok!");
        return;
    }
    
    Debug.Log($"✅ ========== LIST GIVEN EVENT KABUL EDİLDİ ==========");
    Debug.Log($"✅ Event: {currentListGivenEvent.eventResult}");
    Debug.Log($"✅ Liste kabul edildi ve kaydedildi!");
    Debug.Log($"✅ ===================================================");
    
    AcceptListGivenEvent(currentListGivenEvent);
    
    if (uiManager != null)
    {
        uiManager.HideListGivenPanel();
    }
    
    currentListGivenEvent = null;
}
    
    /// <summary>
    /// ListGiven panel'deki Reddet butonuna tıklandığında
    /// </summary>
    private void OnListGivenRejectButtonClicked()
    {
        if (currentListGivenEvent == null)
        {
            Debug.LogWarning("⚠️ Reddedilecek ListGiven event yok!");
            return;
        }
        
        Debug.Log($"❌ ========== LIST GIVEN EVENT REDDEDİLDİ ==========");
        Debug.Log($"❌ Event: {currentListGivenEvent.eventResult}");
        Debug.Log($"❌ Liste reddedildi!");
        Debug.Log($"❌ =================================================");
        
        RejectListGivenEvent(currentListGivenEvent);
        
        if (uiManager != null)
        {
            uiManager.HideListGivenPanel();
        }
        
        currentListGivenEvent = null;
    }
    
    /// <summary>
    /// ListGiven eventini kabul et (kitap açmadan)
    /// </summary>
    private void AcceptListGivenEventWithoutBook(DailyEvent listEvent)
    {
        if (dayManager == null || listEvent == null) return;
        
        var gameState = dayManager.GetGameState();
        Debug.Log($"📋 ListGiven event kabul ediliyor (kitap açılmayacak)...");
        
        // AcceptedListEvent oluştur
        AcceptedListEvent acceptedEvent = new AcceptedListEvent
        {
            day = dayManager.CurrentDay,
            eventResult = listEvent.eventResult,
            listTargetEntity = listEvent.listTargetEntity,
            specialEndingVideo = listEvent.specialEndingVideo,
            bookPageName = listEvent.bookPage != null ? listEvent.bookPage.name : null
        };
        
        // Listeyi kopyala
        if (listEvent.specialList != null)
        {
            acceptedEvent.specialList = new System.Collections.Generic.List<EntityName>(listEvent.specialList);
            // Her kişi için false ile başla (henüz iptal edilmedi)
            for (int i = 0; i < listEvent.specialList.Count; i++)
            {
                acceptedEvent.listCompleted.Add(false);
            }
            
            Debug.Log($"📋 Kabul edilen liste ({acceptedEvent.specialList.Count} kişi):");
            for (int i = 0; i < acceptedEvent.specialList.Count; i++)
            {
                Debug.Log($"  {i + 1}. {acceptedEvent.specialList[i]} (Durum: Beklemede)");
            }
        }
        
        // GameState'e ekle
        gameState.acceptedListEvents.Add(acceptedEvent);
        Debug.Log($"✅ AcceptedListEvent oluşturuldu ve GameState'e eklendi. Toplam kabul edilmiş liste sayısı: {gameState.acceptedListEvents.Count}");
        
        // Kaydet
        SaveGameState();
        
        Debug.Log($"✅ ListGiven Event başarıyla kabul edildi ve kaydedildi (kitap henüz açılmadı): {listEvent.eventResult}");

    }
    
    /// <summary>
    /// ListGiven eventi için kitabı aç
    /// </summary>
     private void OpenBookForListGivenEvent(DailyEvent listEvent)
    {
        if (listEvent == null)
        {
            Debug.LogWarning("⚠️ ListEvent null!");
            return;
        }
        if (bookScript == null)
        {
            Debug.LogWarning($"⚠️ BookScript bulunamadı! Sayfa eklenemedi: {listEvent.eventResult}");
            return;
        }
        if (listEvent.bookPage == null)
        {
            Debug.LogWarning($"⚠️ ListGiven event '{listEvent.eventResult}' için bookPage GameObject atanmamış!");
            return;
        }

         string specialListText = "";
    if (listEvent.specialList != null && listEvent.specialList.Count > 0)
    {
        specialListText = $"Special List:\n\n{string.Join("\n", listEvent.specialList)}";
        Debug.Log(listEvent.bookPage);
        listEvent.bookPage.GetComponentInChildren<Text>().text = specialListText;
    }
    else
    {
        specialListText = "No special list available.";
    }
        
        // Sayfayı ekle ve index'i al
        int addedPageIndex = bookScript.AddStaticPage(listEvent.bookPage);
        
        Debug.Log($"📖 ========== KİTABA SAYFA EKLENDİ ==========");
        Debug.Log($"📖 Event: {listEvent.eventResult}");
        Debug.Log($"📖 Sayfa GameObject: {listEvent.bookPage.name}");
        Debug.Log($"📖 Eklenen sayfa index: {addedPageIndex}");
        Debug.Log($"📖 Toplam statik sayfa sayısı: {bookScript.GetStaticPages().Count}");
        Debug.Log($"📖 ==========================================");
        
        // Gizli panel varsa kapat
        if (uiManager != null)
        {
            uiManager.HideListGivenPanel();
        }
        
        // Kitabı aç ve yeni eklenen sayfaya git
        if (addedPageIndex >= 0)
        {
            // BookScript GameObject'ini aktif et (eğer kapalıysa)
            if (!bookScript.gameObject.activeSelf)
            {
                bookScript.gameObject.SetActive(true);
            }
            
            // RefreshPageList çağır (dinamik güncellemeler için)
            bookScript.RefreshPageList();
            
            // Son eklenen sayfanın gerçek index'ini al (count - 1)
            int targetPageIndex = bookScript.GetStaticPages().Count - 1;
            
            Debug.Log($"📖 Kitap açılıyor ve son eklenen sayfaya atlanıyor (Index: {targetPageIndex})...");
            
            // Yeni sayfaya transition ile geç
            StartCoroutine(JumpToNewPageAfterDelay(targetPageIndex));
           
        }
        else
        {
            Debug.LogWarning($"⚠️ Sayfa eklenemedi veya index geçersiz: {addedPageIndex}");
        }
    }
    
    /// <summary>
    /// ListGiven eventini kabul et (eski metod - uyumluluk için)
    /// </summary>
    public void AcceptListGivenEvent(DailyEvent listEvent)
    {
        if (dayManager == null || listEvent == null) return;
        
        var gameState = dayManager.GetGameState();
        Debug.Log($"📋 ListGiven event kabul ediliyor...");
        
        // AcceptedListEvent oluştur
        AcceptedListEvent acceptedEvent = new AcceptedListEvent
        {
            day = dayManager.CurrentDay,
            eventResult = listEvent.eventResult,
            listTargetEntity = listEvent.listTargetEntity,
            specialEndingVideo = listEvent.specialEndingVideo,
            bookPageName = listEvent.bookPage != null ? listEvent.bookPage.name : null
        };
        
        // Listeyi kopyala
        if (listEvent.specialList != null)
        {
            acceptedEvent.specialList = new System.Collections.Generic.List<EntityName>(listEvent.specialList);
            // Her kişi için false ile başla (henüz iptal edilmedi)
            for (int i = 0; i < listEvent.specialList.Count; i++)
            {
                acceptedEvent.listCompleted.Add(false);
            }
            
            Debug.Log($"📋 Kabul edilen liste ({acceptedEvent.specialList.Count} kişi):");
            for (int i = 0; i < acceptedEvent.specialList.Count; i++)
            {
                Debug.Log($"  {i + 1}. {acceptedEvent.specialList[i]} (Durum: Beklemede)");
            }
        }
        
        // GameState'e ekle
        gameState.acceptedListEvents.Add(acceptedEvent);
        Debug.Log($"✅ AcceptedListEvent oluşturuldu ve GameState'e eklendi. Toplam kabul edilmiş liste sayısı: {gameState.acceptedListEvents.Count}");
        
        // ÖNCE KAYDET
        SaveGameState();
        
        // SONRA BookScript'e sayfa ekle ve kitabı aç (eğer varsa)
        AddBookPageForListEvent(listEvent);
        
        Debug.Log($"✅ ListGiven Event başarıyla kabul edildi ve kaydedildi: {listEvent.eventResult}");
    }
    
    /// <summary>
    /// ListGiven eventini reddet
    /// </summary>
    public void RejectListGivenEvent(DailyEvent listEvent)
    {
        Debug.Log($"❌ ListGiven Event Reddedildi: {listEvent.eventResult}");
        Debug.Log($"❌ Bu liste kabul edilmediği için takip edilmeyecek.");
        // Reddedildiğinde bir şey yapılması gerekiyorsa buraya eklenebilir
    }
    
    /// <summary>
    /// Entity'nin kabul edilmiş bir listede olup olmadığını kontrol et ve durumu güncelle
    /// </summary>
    private void CheckIfEntityIsInAcceptedList(EntityData entity, bool executed)
    {
        if (entity == null || dayManager == null)
        {
            Debug.Log($"🔍 CheckIfEntityIsInAcceptedList: entity={entity != null}, dayManager={dayManager != null}");
            return;
        }
        
        var gameState = dayManager.GetGameState();
        
        Debug.Log($"🔍 ========== LİSTE KONTROLÜ BAŞLADI ==========");
        Debug.Log($"🔍 Entity: {entity.Name} (ID: {entity.ID})");
        Debug.Log($"🔍 Executed: {executed}");
        Debug.Log($"🔍 Toplam kabul edilmiş liste sayısı: {gameState.acceptedListEvents.Count}");
        
        if (gameState.acceptedListEvents.Count == 0)
        {
            Debug.Log($"🔍 Kabul edilmiş liste yok. Kontrol sonlandırılıyor.");
            Debug.Log($"🔍 ==========================================");
            return;
        }
        
        foreach (var acceptedEvent in gameState.acceptedListEvents)
        {
            if (acceptedEvent.isCompleted)
            {
                Debug.Log($"🔍 Liste zaten tamamlanmış: {acceptedEvent.eventResult}");
                continue;
            }
            
            Debug.Log($"🔍 Liste kontrol ediliyor: {acceptedEvent.eventResult}");
            Debug.Log($"🔍 Liste üye sayısı: {acceptedEvent.specialList?.Count ?? 0}");
            
            if (acceptedEvent.specialList == null || acceptedEvent.specialList.Count == 0)
            {
                Debug.LogWarning($"⚠️ Liste boş veya null: {acceptedEvent.eventResult}");
                continue;
            }
            
            // Entity listede var mı kontrol et
            for (int i = 0; i < acceptedEvent.specialList.Count; i++)
            {
                EntityName listEntity = acceptedEvent.specialList[i];
                
                Debug.Log($"🔍 Liste[{i}]: {listEntity} | Aranan: {entity.Name} (ID: {entity.ID})");
                
                // EntityName ile eşleşme kontroli - önce list entry'yi EntityManager ile çözümleyerek doğru ID'yi almayı dene.
                bool isMatch = false;
                // Try to resolve the list entry to a real EntityData to obtain correct ID mapping
                EntityData listEntryEntity = entityManager.GetEntityByName(listEntity);
                int expectedId;
                if (listEntryEntity != null)
                {
                    expectedId = listEntryEntity.ID;
                    Debug.Log($"🔍 Liste girdisi EntityManager ile çözüldü: {listEntity} -> ID {expectedId}");
                }
                else
                {
                    // Fallback: enum'un int değerini kullan
                    expectedId = (int)listEntity;
                    Debug.Log($"🔍 Liste girdisi EntityManager ile çözülemedi, enum int değeri kullanılıyor: {expectedId} ({listEntity})");
                }

                if (entity.ID == expectedId)
                {
                    isMatch = true;
                    Debug.Log($"🔎 EŞLEŞME (ID bazlı): entity.ID={entity.ID} == resolvedListEntryID={expectedId} ({listEntity})");
                }
                else if (entity.Name != EntityName.Null && entity.Name == listEntity)
                {
                    isMatch = true;
                    Debug.Log($"🔎 EŞLEŞME (Name bazlı): entity.Name={entity.Name} == listEntry={listEntity}");
                }

                if (isMatch)
                {
                    Debug.Log($"✅ ========== EŞLEŞME BULUNDU! ==========");
                    Debug.Log($"✅ Entity {entity.Name} listede bulundu!");
                    Debug.Log($"✅ Sıra: {i + 1}/{acceptedEvent.specialList.Count}");
                    Debug.Log($"✅ Executed: {executed}");
                    Debug.Log($"✅ ======================================");
                    
                    if (i < acceptedEvent.listCompleted.Count)
                    {
                        if (executed)
                        {
                            // Entity execute edildi (reddedildi) - iptal edildi olarak işaretle
                            acceptedEvent.listCompleted[i] = true;
                            
                            Debug.Log($"📋 Liste takibi: {listEntity} İPTAL EDİLDİ (execute). Sıra: {i + 1}/{acceptedEvent.specialList.Count}");
                            
                            // 3. kişi (index 2) iptal edildi mi kontrol et
                            if (i == 2 && acceptedEvent.specialList.Count > 2)
                            {
                                Debug.Log($"🎯 ========== 3. KİŞİ İPTAL EDİLDİ ==========");
                                Debug.Log($"🎯 Kale ending koşulları kontrol ediliyor...");
                                
                                bool shouldTrigger = CheckKaleEndingConditions(acceptedEvent);
                                
                                Debug.Log($"🎯 Kale ending kontrol sonucu: {shouldTrigger}");
                                Debug.Log($"🎯 ==========================================");
                                
                                if (shouldTrigger)
                                {
                                    Debug.Log($"🎬 ========== ÖZEL KALE ENDİNG TETİKLENİYOR ==========");
                                    Debug.Log($"🎬 3. kişi iptal edildi: {listEntity}");
                                    Debug.Log($"🎬 Ending Video/Name: {acceptedEvent.specialEndingVideo}");
                                    Debug.Log($"🎬 Event: {acceptedEvent.eventResult}");
                                    Debug.Log($"🎬 VideoManager: {VideoManager.Instance != null}");
                                    Debug.Log($"🎬 KalenEndingVideo: {VideoManager.Instance?.kalenEndingVideo != null}");
                                    Debug.Log($"🎬 ====================================================");

                                    if (VideoManager.Instance == null)
                                    {
                                        Debug.LogError("❌ VideoManager bulunamadı - kale ending oynatılamıyor.");
                                    }
                                    else if (VideoManager.Instance.kalenEndingVideo == null)
                                    {
                                        Debug.LogError("❌ VideoManager.kalenEndingVideo atanmadı!");
                                    }
                                    else
                                    {
                                        Debug.Log("🎬 Kale ending coroutine başlatılıyor...");
                                        StartCoroutine(PlayEndingAndForceEnd(VideoManager.Instance.kalenEndingVideo));
                                    }

                                    acceptedEvent.isCompleted = true;
                                    SaveGameState();
                                    return;
                                }
                                else
                                {
                                    Debug.Log($"🎬 ========== CHAOS ENDİNG TETİKLENİYOR ==========");
                                    Debug.Log($"🎬 Kale ending koşulları sağlanamadı");
                                    Debug.Log($"🎬 VideoManager: {VideoManager.Instance != null}");
                                    Debug.Log($"🎬 SpecialEndingVideo: {acceptedEvent.specialEndingVideo}");
                                    Debug.Log($"🎬 ChaosEndingVideo: {VideoManager.Instance?.chaosEndingVideo != null}");
                                    Debug.Log($"🎬 ================================================");

                                    if (VideoManager.Instance == null)
                                    {
                                        Debug.LogError("❌ VideoManager bulunamadı - ending oynatılamıyor.");
                                    }
                                    else
                                    {
                                        if (!string.IsNullOrEmpty(acceptedEvent.specialEndingVideo))
                                        {
                                            Debug.Log($"🎬 Özel ending ismi kullanılıyor: {acceptedEvent.specialEndingVideo}");
                                            VideoClip clip = VideoManager.Instance.GetClipByName(acceptedEvent.specialEndingVideo);
                                            if (clip != null)
                                            {
                                                Debug.Log($"🎬 Özel ending clip bulundu, oynatılıyor...");
                                                StartCoroutine(PlayEndingAndForceEnd(clip));
                                            }
                                            else
                                            {
                                                Debug.LogWarning("⚠️ Özel ending clip bulunamadı — chaosEndingVideo oynatılıyor.");
                                                StartCoroutine(PlayEndingAndForceEnd(VideoManager.Instance.chaosEndingVideo));
                                            }
                                        }
                                        else
                                        {
                                            Debug.Log("🎬 Özel ending belirtilmemiş - chaosEndingVideo oynatılıyor.");
                                            StartCoroutine(PlayEndingAndForceEnd(VideoManager.Instance.chaosEndingVideo));
                                        }
                                    }

                                    acceptedEvent.isCompleted = true;
                                    SaveGameState();
                                    return;
                                }
                            }
                        }
                        else
                        {
                            Debug.Log($"📋 Liste takibi: {listEntity} kabul edildi ama execute edilmedi. Sıra: {i + 1}/{acceptedEvent.specialList.Count}");
                        }
                        
                        // Tüm liste tamamlandı mı kontrol et
                        bool allCompleted = true;
                        for (int j = 0; j < acceptedEvent.listCompleted.Count; j++)
                        {
                            Debug.Log($"🔍 Liste[{j}] tamamlanma durumu: {acceptedEvent.listCompleted[j]}");
                            if (!acceptedEvent.listCompleted[j])
                            {
                                allCompleted = false;
                            }
                        }
                        
                        Debug.Log($"🔍 Tüm liste tamamlandı mı: {allCompleted}");
                        
                        if (allCompleted)
                        {
                            acceptedEvent.isCompleted = true;
                            Debug.Log($"✅ ========== TÜM LİSTE TAMAMLANDI ==========");
                            Debug.Log($"✅ Event: {acceptedEvent.eventResult}");
                            Debug.Log($"✅ =========================================");
                        }
                        
                        SaveGameState();
                        return;
                    }
                    else
                    {
                        Debug.LogError($"❌ Index {i} listCompleted.Count ({acceptedEvent.listCompleted.Count}) dışında!");
                    }
                }
            }
        }
        
        Debug.Log($"🔍 Entity listede bulunamadı veya eşleşme yok.");
        Debug.Log($"🔍 ==========================================");
    }
    
    /// <summary>
    /// Özel ending'i tetikle
    /// </summary>
   
    #endregion
}
