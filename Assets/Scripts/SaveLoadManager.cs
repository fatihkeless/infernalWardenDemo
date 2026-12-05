using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Kayıt ve yükleme işlemlerini yöneten manager
/// Single Responsibility Principle: Sadece save/load işlemlerini yönetir
/// </summary>
public class SaveLoadManager : MonoBehaviour
{
    public static SaveLoadManager Instance { get; private set; }
    
    private const string SAVE_FOLDER = "Saves";
    private const string GAME_STATE_FILE = "GameState.json";
    private const string ENTITY_POOL_FILE = "EntityPool.json";
    
    private string SaveFolderPath => Path.Combine(Application.persistentDataPath, SAVE_FOLDER);
    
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
    
    private void Start()
    {
        CreateSaveFolder();
    }
    
    #region Folder Management
    /// <summary>
    /// Save klasörünü oluştur
    /// </summary>
    private void CreateSaveFolder()
    {
        if (!Directory.Exists(SaveFolderPath))
        {
            Directory.CreateDirectory(SaveFolderPath);
            Debug.Log($"📁 Save klasörü oluşturuldu: {SaveFolderPath}");
        }
    }
    #endregion
    
    #region GameState Save/Load
    /// <summary>
    /// GameState'i kaydet
    /// </summary>
    public void SaveGameState(GameState gameState)
    {
        if (gameState == null)
        {
            Debug.LogError("❌ GameState null!");
            return;
        }
        
        try
        {
            string jsonData = JsonUtility.ToJson(gameState, true);
            string gameStatePath = Path.Combine(SaveFolderPath, GAME_STATE_FILE);
            File.WriteAllText(gameStatePath, jsonData);
            
            Debug.Log($"📝 GameState kaydedildi: {gameStatePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ GameState kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// GameState'i yükle
    /// </summary>
    public GameState LoadGameState()
    {
        string gameStatePath = Path.Combine(SaveFolderPath, GAME_STATE_FILE);
        
        if (File.Exists(gameStatePath))
        {
            try
            {
                string jsonData = File.ReadAllText(gameStatePath);
                GameState gameState = JsonUtility.FromJson<GameState>(jsonData);
                
                if (gameState == null)
                {
                    gameState = new GameState();
                }
                if (gameState.waitlistIDs == null)
                {
                    gameState.waitlistIDs = new System.Collections.Generic.List<int>();
                }
                if (gameState.acceptedListEvents == null)
                {
                    gameState.acceptedListEvents = new System.Collections.Generic.List<AcceptedListEvent>();
                }
                foreach (AcceptedListEvent acceptedEvent in gameState.acceptedListEvents)
                {
                    if (acceptedEvent == null) continue;
                    if (acceptedEvent.specialList == null)
                    {
                        acceptedEvent.specialList = new System.Collections.Generic.List<EntityName>();
                    }
                    if (acceptedEvent.listCompleted == null)
                    {
                        acceptedEvent.listCompleted = new System.Collections.Generic.List<bool>();
                    }
                }
                
                Debug.Log($"📂 GameState yüklendi. Gün: {gameState.currentDay}");
                return gameState;
            }
            catch (Exception e)
            {
                Debug.LogError($"❌ GameState yüklenirken hata: {e.Message}");
                return new GameState();
            }
        }
        else
        {
            Debug.Log("📝 Yeni GameState oluşturuldu");
            return new GameState();
        }
    }
    #endregion
    
    #region EntityPool Save/Load
    /// <summary>
    /// EntityPool'u kaydet
    /// </summary>
    public void SaveEntityPool(EntityPool entityPool)
    {
        if (entityPool == null)
        {
            Debug.LogError("❌ EntityPool null!");
            return;
        }
        
        try
        {
            entityPool.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string jsonData = JsonUtility.ToJson(entityPool, true);
            string entityPoolPath = Path.Combine(SaveFolderPath, ENTITY_POOL_FILE);
            File.WriteAllText(entityPoolPath, jsonData);
            
            Debug.Log($"📝 EntityPool kaydedildi: {entityPool.availableEntityIDs.Count} kullanılabilir, {entityPool.usedEntityIDs.Count} kullanılmış");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ EntityPool kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// EntityPool'u yükle
    /// </summary>
    public EntityPool LoadEntityPool()
    {
        string entityPoolPath = Path.Combine(SaveFolderPath, ENTITY_POOL_FILE);
        
        if (File.Exists(entityPoolPath))
        {
            try
            {
                string jsonData = File.ReadAllText(entityPoolPath);
                EntityPool entityPool = JsonUtility.FromJson<EntityPool>(jsonData);
                
                if (entityPool == null)
                {
                    entityPool = new EntityPool();
                }
                if (entityPool.availableEntityIDs == null)
                {
                    entityPool.availableEntityIDs = new System.Collections.Generic.List<int>();
                }
                if (entityPool.usedEntityIDs == null)
                {
                    entityPool.usedEntityIDs = new System.Collections.Generic.List<int>();
                }
                
                Debug.Log($"📂 EntityPool yüklendi: {entityPool.availableEntityIDs.Count} kullanılabilir, {entityPool.usedEntityIDs.Count} kullanılmış");
                return entityPool;
            }
            catch (Exception e)
            {
                Debug.LogError($"❌ EntityPool yüklenirken hata: {e.Message}");
                return new EntityPool();
            }
        }
        else
        {
            Debug.Log("📝 Yeni EntityPool oluşturuldu");
            return new EntityPool();
        }
    }
    #endregion
    
    #region Helper Methods
    /// <summary>
    /// Kayıtlı oyun var mı kontrol et
    /// </summary>
    public bool HasSavedGame()
    {
        string gameStatePath = Path.Combine(SaveFolderPath, GAME_STATE_FILE);
        return File.Exists(gameStatePath);
    }
    
    /// <summary>
    /// Tüm kayıtları sil
    /// </summary>
    public void DeleteAllSaves()
    {
        try
        {
            string gameStatePath = Path.Combine(SaveFolderPath, GAME_STATE_FILE);
            string entityPoolPath = Path.Combine(SaveFolderPath, ENTITY_POOL_FILE);
            
            if (File.Exists(gameStatePath))
            {
                File.Delete(gameStatePath);
                Debug.Log($"🗑️ Silindi: {GAME_STATE_FILE}");
            }
            
            if (File.Exists(entityPoolPath))
            {
                File.Delete(entityPoolPath);
                Debug.Log($"🗑️ Silindi: {ENTITY_POOL_FILE}");
            }
            
            Debug.Log("✅ Tüm kayıtlar temizlendi!");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Kayıtlar silinirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// Save lokasyonunu göster
    /// </summary>
    [ContextMenu("Show Save Location")]
    public void ShowSaveLocation()
    {
        Debug.Log($"💾 SAVE LOKASYONU: {SaveFolderPath}");
        
        #if UNITY_EDITOR
        if (Directory.Exists(SaveFolderPath))
        {
            UnityEditor.EditorUtility.RevealInFinder(SaveFolderPath);
        }
        #endif
    }
    #endregion
}

