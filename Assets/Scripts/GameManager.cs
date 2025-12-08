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
    protected internal const float FINAL_DIALOGUE_DURATION = 0.5f;
    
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
        
        SetEntityVisibility(false);
    }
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
        
        Debug.Log($"❌ Entity reddedildi: {entityManager.GetEntityDisplayName(entityManager.CurrentEntity)}");
        ShowFinalDialogueAndClear();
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
        ShowFinalDialogueAndClear();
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
    private void ShowFinalDialogueAndClear()
    {
        if (entityManager == null || entityManager.CurrentEntity == null) return;
        
        if (dialogueManager != null && uiManager != null && uiManager.DialogueText != null)
        {
            string finalDialogue = dialogueManager.GetFinalDialogue(entityManager.CurrentEntity);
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
        ShowFinalDialogueAndClear();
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
        SaveGameState();
        
        Debug.Log($"📋 Günlük entity kuyruğu hazırlandı. Toplam: {entityManager.RemainingEntityCount}");
    }
    
    /// <summary>
    /// Oyun sonu tetikle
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
        
        Debug.Log($"📂 GameState yüklendi. Gün: {dayManager.CurrentDay}");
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
}
