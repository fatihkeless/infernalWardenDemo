using System;
using System.Collections;
using UnityEngine;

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
        
        SetEntityVisibility(true);
        UpdateEntityUI(entityManager.CurrentEntity);
        
        // Entity gösterildiğinde ListGiven kontrolü yap (3 saniye sonra)
        StartCoroutine(CheckListGivenForCurrentEntity(3f));
        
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
        
        string dialogueText = dialogueManager.GetCombinedDialogues(entity);
        dialogueManager.ShowDialogue(uiManager.DialogueText, dialogueText);
        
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
        CheckIfEntityIsInAcceptedList(entity, false); // false = execute edilmedi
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
            uiManager.SetChaosFillActive(false);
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
    /// Chaos UI'yi rapordan güncelle
    /// </summary>
    private void UpdateChaosUIFromReport()
    {
        if (DungeonManager.Instance == null || uiManager == null) return;
        
        DailyChaosRecord currentReport = DungeonManager.Instance.GetLatestChaosReport();
        
        if (currentReport != null)
        {
            float normalized = Mathf.Clamp01(currentReport.chaosValue / 100f);
            
            if (uiManager.ChaosFillImage != null)
            {
                uiManager.ChaosFillImage.fillAmount = normalized;
                uiManager.ChaosFillImage.gameObject.SetActive(true);
            }
            
            uiManager.UpdateChaosUI(currentReport.chaosValue);
        }
        else
        {
            uiManager.SetChaosFillActive(false);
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
        
        BookScript bookScript = FindObjectOfType<BookScript>();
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
        
        // Sayfayı ekle
        bookScript.AddDynamicPage(listEvent.bookPage);
        
        Debug.Log($"📖 ========== KİTABA SAYFA EKLENDİ ==========");
        Debug.Log($"📖 Event: {listEvent.eventResult}");
        Debug.Log($"📖 Sayfa GameObject: {listEvent.bookPage.name}");
        Debug.Log($"📖 Toplam dinamik sayfa sayısı: {bookScript.GetDynamicPages().Count}");
        Debug.Log($"📖 ==========================================");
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
        
        BookScript bookScript = FindObjectOfType<BookScript>();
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
                var existingPages = bookScript.GetDynamicPages();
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
                    bookScript.AddDynamicPage(matchingEvent.bookPage);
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
        
        // Panel'i göster
        string title = "Özel Görev";
        string description = $"Size özel bir liste verildi. Bu listedeki kişileri takip etmeniz gerekiyor.\n\n" +
                           $"Eğer listedeki 3. kişiyi iptal ederseniz, özel bir ending açılacak.\n\n" +
                           $"Bu görevi kabul ediyor musunuz?";
        
        uiManager.ShowListGivenPanel(title, description, listEvent.specialList);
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
    /// ListGiven eventini kabul et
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
        
        // BookScript'e sayfa ekle (eğer varsa)
        AddBookPageForListEvent(listEvent);
        
        SaveGameState();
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
        if (entity == null || dayManager == null) return;
        
        var gameState = dayManager.GetGameState();
        
        foreach (var acceptedEvent in gameState.acceptedListEvents)
        {
            if (acceptedEvent.isCompleted) continue; // Zaten tamamlanmış
            
            // Entity listede var mı kontrol et
            for (int i = 0; i < acceptedEvent.specialList.Count; i++)
            {
                EntityName listEntity = acceptedEvent.specialList[i];
                
                // EntityName ile eşleşme kontrolü
                if (entity.Name == listEntity || ((EntityName)entity.ID) == listEntity)
                {
                    if (i < acceptedEvent.listCompleted.Count)
                    {
                        if (executed)
                        {
                            // Entity execute edildi (reddedildi) - iptal edildi olarak işaretle
                            acceptedEvent.listCompleted[i] = true; // true = iptal edildi/tamamlandı
                            
                            Debug.Log($"📋 Liste takibi: {listEntity} İPTAL EDİLDİ (execute). Sıra: {i + 1}/{acceptedEvent.specialList.Count}");
                            
                            // 3. kişi (index 2) iptal edildi mi kontrol et
                            if (i == 2 && acceptedEvent.specialList.Count > 2)
                            {
                                Debug.Log($"🎬 ========== ÖZEL ENDİNG TETİKLENİYOR ==========");
                                Debug.Log($"🎬 3. kişi iptal edildi: {listEntity}");
                                Debug.Log($"🎬 Ending Video/Name: {acceptedEvent.specialEndingVideo}");
                                Debug.Log($"🎬 Event: {acceptedEvent.eventResult}");
                                Debug.Log($"🎬 =============================================");
                                TriggerSpecialEnding(acceptedEvent);
                                acceptedEvent.isCompleted = true;
                                SaveGameState();
                                return;
                            }
                        }
                        else
                        {
                            // Entity kabul edildi ama execute edilmedi - listede yapılması gerekenler yapılmadı
                            Debug.Log($"📋 Liste takibi: {listEntity} kabul edildi ama listedeki görev yapılmadı. Sıra: {i + 1}/{acceptedEvent.specialList.Count}");
                            // Şimdilik debug - daha sonra farklı bir mantık eklenebilir
                        }
                        
                        // Tüm liste tamamlandı mı kontrol et
                        bool allCompleted = true;
                        foreach (bool completed in acceptedEvent.listCompleted)
                        {
                            if (!completed)
                            {
                                allCompleted = false;
                                break;
                            }
                        }
                        
                        if (allCompleted)
                        {
                            acceptedEvent.isCompleted = true;
                            Debug.Log($"✅ Liste tamamlandı: {acceptedEvent.eventResult}");
                        }
                        
                        SaveGameState();
                        return;
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Özel ending'i tetikle
    /// </summary>
    private void TriggerSpecialEnding(AcceptedListEvent acceptedEvent)
    {
        if (string.IsNullOrEmpty(acceptedEvent.specialEndingVideo))
        {
            Debug.LogWarning("⚠️ Special ending video ismi belirtilmemiş!");
            return;
        }
        
        Debug.Log($"🎬 Özel Ending Oynatılıyor: {acceptedEvent.specialEndingVideo}");
        
        // TODO: Video oynatma sistemi buraya eklenecek
        // VideoManager.Instance?.PlayVideo(acceptedEvent.specialEndingVideo);
        
        // Şimdilik sadece debug
    }
    #endregion
}
