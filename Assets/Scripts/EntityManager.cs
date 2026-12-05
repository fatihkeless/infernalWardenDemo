using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Entity'leri yöneten manager (Pool, Queue, Selection)
/// Single Responsibility Principle: Sadece entity yönetimi işlemlerini yapar
/// </summary>
public class EntityManager : MonoBehaviour
{
    public static EntityManager Instance { get; private set; }
    
    [SerializeField] protected internal Entity entityData;
    
    protected internal EntityPool entityPool;
    protected internal EntityData currentEntity;
    protected internal Queue<EntityData> dailyEntityQueue = new Queue<EntityData>();
    
    protected internal const int MIN_DAILY_ENTITIES = 3;
    protected internal const int MAX_DAILY_ENTITIES = 5;
    
    public EntityData CurrentEntity => currentEntity;
    public int RemainingEntityCount => dailyEntityQueue.Count;
    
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
    
    #region Entity Pool Management
    /// <summary>
    /// Entity Pool'u başlat
    /// </summary>
    public void InitializeEntityPool()
    {
        if (entityData == null || entityData.entityDataList == null)
        {
            Debug.LogError("❌ EntityData ScriptableObject boş! EntityPool başlatılamıyor.");
            return;
        }
        
        entityPool = new EntityPool();
        entityPool.availableEntityIDs.Clear();
        entityPool.usedEntityIDs.Clear();
        
        // Sadece var olan entity'leri ekle (NPC hariç)
        foreach (var entity in entityData.entityDataList)
        {
            if (entity != null && entity.ID != 18) // 18 = NPC
            {
                entityPool.availableEntityIDs.Add(entity.ID);
            }
        }
        
        entityPool.lastUpdateDate = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        
        Debug.Log($"✅ EntityPool başlatıldı: {entityPool.availableEntityIDs.Count} entity");
    }
    
    /// <summary>
    /// Entity Pool'u al
    /// </summary>
    public EntityPool GetEntityPool()
    {
        return entityPool;
    }
    
    /// <summary>
    /// Entity Pool'u set et
    /// </summary>
    public void SetEntityPool(EntityPool newEntityPool)
    {
        if (newEntityPool == null)
        {
            Debug.LogWarning("⚠️ EntityPool null! Yeni pool oluşturuluyor...");
            InitializeEntityPool();
            return;
        }
        
        entityPool = newEntityPool;
        if (entityPool.availableEntityIDs == null)
        {
            entityPool.availableEntityIDs = new List<int>();
        }
        if (entityPool.usedEntityIDs == null)
        {
            entityPool.usedEntityIDs = new List<int>();
        }
        
        // Pool boşsa entityData'dan başlat
        if (entityPool.availableEntityIDs == null || entityPool.availableEntityIDs.Count == 0)
        {
            if (entityPool.usedEntityIDs == null || entityPool.usedEntityIDs.Count == 0)
            {
                Debug.LogWarning("⚠️ EntityPool boş! EntityData'dan başlatılıyor...");
                InitializeEntityPool();
            }
        }
        
        Debug.Log($"📂 EntityPool yüklendi: {entityPool.availableEntityIDs.Count} kullanılabilir, {entityPool.usedEntityIDs.Count} kullanılmış");
    }
    #endregion
    
    #region Entity Queue Management
    /// <summary>
    /// Günlük entity kuyruğunu hazırla
    /// </summary>
    public bool PrepareDailyEntities(List<int> waitlistIDs, DailyRoutineData routine)
    {
        dailyEntityQueue.Clear();
        HashSet<int> queuedEntityIds = new HashSet<int>();
        
        // Waitlist entity'lerini ekle
        if (waitlistIDs != null)
        {
            foreach (int entityID in waitlistIDs)
            {
                TryQueueEntityByID(entityID, queuedEntityIds, "Waitlist");
            }
        }
        
        // Routine entity'lerini ekle
        if (routine != null && routine.RoutineOrder != null)
        {
            foreach (var entityName in routine.RoutineOrder)
            {
                if (entityName == EntityName.Null) continue;
                TryQueueEntityByName(entityName, queuedEntityIds, "DailyRoutine");
            }
        }
        
        if (dailyEntityQueue.Count == 0)
        {
            Debug.Log("🏁 Günlük entity kuyruğu oluşturulamadı. Demo sonu olabilir.");
            return false;
        }
        
        Debug.Log($"📋 Günlük entity kuyruğu hazırlandı. Toplam: {dailyEntityQueue.Count}");
        return true;
    }
    
    /// <summary>
    /// Queue'dan bir sonraki entity'yi al
    /// </summary>
    public EntityData DequeueNextEntity()
    {
        if (dailyEntityQueue.Count > 0)
        {
            currentEntity = dailyEntityQueue.Dequeue();
            return currentEntity;
        }
        
        currentEntity = null;
        return null;
    }
    
    /// <summary>
    /// Queue'yu temizle
    /// </summary>
    public void ClearEntityQueue()
    {
        dailyEntityQueue.Clear();
        currentEntity = null;
    }
    
    private bool TryQueueEntityByID(int entityID, HashSet<int> queuedIds, string source)
    {
        if (entityID < 0) return false;
        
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
        if (entityName == EntityName.Null) return false;
        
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
        if (entity == null) return false;
        
        if (queuedIds.Contains(entity.ID))
        {
            Debug.Log($"ℹ️ {source}: {GetEntityDisplayName(entity)} zaten günlük sırada, atlandı.");
            return false;
        }
        
        dailyEntityQueue.Enqueue(entity);
        queuedIds.Add(entity.ID);
        return true;
    }
    #endregion
    
    #region Entity Selection
    /// <summary>
    /// ID'ye göre entity bul
    /// </summary>
    public EntityData GetEntityByID(int entityID)
    {
        if (entityData == null || entityData.entityDataList == null)
            return null;
        
        foreach (var entity in entityData.entityDataList)
        {
            if (entity != null && entity.ID == entityID)
                return entity;
        }
        return null;
    }
    
    /// <summary>
    /// İsme göre entity bul
    /// </summary>
    public EntityData GetEntityByName(EntityName entityName)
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
    /// Random entity seç
    /// </summary>
    public EntityData SelectRandomEntity()
    {
        if (entityData == null || entityData.entityDataList == null || entityData.entityDataList.Count == 0)
        {
            Debug.LogError("❌ Entity ScriptableObject atanmadı veya liste boş!");
            return null;
        }
        
        int randomIndex = Random.Range(0, entityData.entityDataList.Count);
        EntityData selectedEntity = entityData.entityDataList[randomIndex];
        
        Debug.Log($"🎲 Random entity seçildi: {GetEntityDisplayName(selectedEntity)} (ID: {selectedEntity.ID})");
        
        return selectedEntity;
    }
    
    /// <summary>
    /// Belirli bir entity'yi seç
    /// </summary>
    public EntityData SelectEntityByID(int entityID)
    {
        EntityData entity = GetEntityByID(entityID);
        
        if (entity != null)
        {
            Debug.Log($"🎯 Entity seçildi: {GetEntityDisplayName(entity)} (ID: {entity.ID})");
        }
        else
        {
            Debug.LogWarning($"⚠️ Entity ID {entityID} bulunamadı!");
        }
        
        return entity;
    }
    #endregion
    
    #region Helper Methods
    /// <summary>
    /// Entity display name'i al
    /// </summary>
    public string GetEntityDisplayName(EntityData entity)
    {
        if (entity == null) return "Unknown";
        
        string rawName = entity.Name != EntityName.Null
            ? entity.Name.ToString()
            : ((EntityName)entity.ID).ToString();
        
        return rawName.Replace("_", "'");
    }
    
    /// <summary>
    /// Current entity'yi set et
    /// </summary>
    public void SetCurrentEntity(EntityData entity)
    {
        currentEntity = entity;
    }
    #endregion
}

