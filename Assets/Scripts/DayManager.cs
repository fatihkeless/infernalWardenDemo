using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Gün geçişi ve gün sonu işlemlerini yöneten manager
/// Single Responsibility Principle: Sadece gün sistemi işlemlerini yönetir
/// </summary>
public class DayManager : MonoBehaviour
{
    public static DayManager Instance { get; private set; }
    
    [Header("Daily Routine")]
    [SerializeField] protected internal bool useDailyRoutineQueue = true;
    [SerializeField] protected internal DailyRout dailyRoutineSource;
    
    protected internal GameState gameState;
    protected internal List<DailyEvent> currentDailyEvents = new List<DailyEvent>();
    protected internal bool isEndingDay = false;
    protected internal bool isDayComplete = false;
    
    public event Action<DailyChaosRecord> OnChaosReportGenerated;
    protected internal DailyChaosRecord latestChaosReport;
    
    public int CurrentDay => gameState != null ? gameState.currentDay : 1;
    public IReadOnlyList<DailyEvent> CurrentDailyEvents => currentDailyEvents;
    public bool IsDayComplete => isDayComplete;
    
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
    
    #region Day State Management
    /// <summary>
    /// GameState'i set et
    /// </summary>
    public void SetGameState(GameState newGameState)
    {
        gameState = newGameState;
    }
    
    /// <summary>
    /// GameState'i al
    /// </summary>
    public GameState GetGameState()
    {
        return gameState;
    }
    #endregion
    
    #region Daily Routine
    /// <summary>
    /// Günlük routine'i hazırla
    /// </summary>
    public DailyRoutineData GetRoutineForDay(int day)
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
    
    /// <summary>
    /// Daily routine kullanılmalı mı?
    /// </summary>
    private bool ShouldUseDailyRoutine()
    {
        return useDailyRoutineQueue &&
               dailyRoutineSource != null &&
               dailyRoutineSource.DailyRoutineDatas != null &&
               dailyRoutineSource.DailyRoutineDatas.Count > 0;
    }
    
    /// <summary>
    /// Mevcut günün event'lerini yenile
    /// </summary>
    public void RefreshRoutineEventsForCurrentDay()
    {
        currentDailyEvents.Clear();
        DailyRoutineData routine = GetRoutineForDay(CurrentDay);
        if (routine != null && routine.Events != null)
        {
            currentDailyEvents.AddRange(routine.Events);
        }
    }
    #endregion
    
    #region Day End/Start
    /// <summary>
    /// Günü bitir ve rapor oluştur
    /// </summary>
    public bool EndDay()
    {
        if (isEndingDay)
        {
            Debug.LogWarning("⚠️ Gün sonu işlemi zaten devam ediyor.");
            return false;
        }
        
        if (isDayComplete)
        {
            Debug.Log("ℹ️ Gün sonu işlemleri zaten tamamlanmış.");
            return true;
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
                UpdateDayEndUI(chaosReport);
                
                // Chaos 100'e ulaştıysa oyunu sonlandır (gün sonu kontrolü)
                if (chaosReport.chaosValue >= 100f)
                {
                    Debug.LogError($"⚡ ========== GÜN SONU CHAOS KONTROLÜ ==========");
                    Debug.LogError($"⚡ Chaos: {chaosReport.chaosValue:F1} / 100");
                    Debug.LogError($"⚡ Oyun sonlandırılıyor - Chaos Ending!");
                    Debug.LogError($"⚡ ==========================================");
                    
                    if (VideoManager.Instance != null && VideoManager.Instance.chaosEndingVideo != null)
                    {
                        GameManager.Instance.StartCoroutine(PlayChaosEnding());
                    }
                }
            }
            
            isDayComplete = true;
            return true;
        }
        finally
        {
            isEndingDay = false;
        }
    }
    
    /// <summary>
    /// Chaos Ending oynat (gün sonu için)
    /// </summary>
    private IEnumerator PlayChaosEnding()
    {
        // Oyun bitti - Kayıt dosyalarını temizle
        Debug.Log("🗑️ Oyun sonu (DayManager) - Kayıt dosyaları temizleniyor...");
        DeleteAllSaveFiles();
        
        yield return GameManager.Instance.StartCoroutine(
            VideoManager.Instance.PlayAndWait(VideoManager.Instance.chaosEndingVideo, 8f));
        
        if (!VideoManager.Instance.lastPlayStarted)
        {
            Debug.LogWarning("Chaos ending video başlamadı — MainScene'e dönülüyor.");
            try { UnityEngine.SceneManagement.SceneManager.LoadScene("MainScene"); } catch {}
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainScene");
            Debug.Log("✅ Chaos Ending oynatıldı ve bitti — MainScene'e dönülüyor.");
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
                
                Debug.Log("✅ Tüm kayıt dosyaları ve pending data temizlendi (DayManager)!");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Kayıt dosyaları silinirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// Yeni güne geç
    /// </summary>
    public bool StartNextDay()
    {
        if (!isDayComplete)
        {
            Debug.LogWarning("⚠️ Gün henüz tamamlanmadı. Önce gün sonu işlemlerini bitirin.");
            return false;
        }
        
        // Yeni güne geç
        gameState.currentDay++;
        isDayComplete = false;
        
        Debug.Log($"🌅 Yeni gün başladı! Gün: {gameState.currentDay}");
        
        return true;
    }
    
    /// <summary>
    /// Gün sonu UI'sini güncelle
    /// </summary>
    private void UpdateDayEndUI(DailyChaosRecord report)
    {
        if (report == null || UIManager.Instance == null) return;
        
        var builder = new StringBuilder();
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
        
        UIManager.Instance.UpdateDayEndInfo(builder.ToString());
        
        // Chaos UI'yi güncelle (AverageStabilityFill - End of Day'de gösterilir)
        if (UIManager.Instance.AverageStabilityFill != null && AnimationManager.Instance != null)
        {
            float normalized = Mathf.Clamp01(report.chaosValue / 100f);
            UIManager.Instance.AverageStabilityFill.gameObject.SetActive(true);
            AnimationManager.Instance.AnimateChaosFill(UIManager.Instance.AverageStabilityFill, normalized);
        }
        
        UIManager.Instance.UpdateChaosUI(report.chaosValue);
    }
    #endregion
    
    #region Helper Methods
    /// <summary>
    /// Son chaos raporunu al
    /// </summary>
    public DailyChaosRecord GetLatestChaosReport()
    {
        return latestChaosReport;
    }
    
    /// <summary>
    /// Yeni oyun başlat
    /// </summary>
    public void ResetForNewGame()
    {
        gameState = new GameState();
        gameState.currentDay = 1;
        gameState.waitlistIDs.Clear();
        currentDailyEvents.Clear();
        isDayComplete = false;
        isEndingDay = false;
        latestChaosReport = null;
        
        Debug.Log("🆕 DayManager sıfırlandı - Yeni oyun");
    }
    #endregion
}

