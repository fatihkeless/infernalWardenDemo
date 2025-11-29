using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Entity havuzu - Hangi entity'lerin kullanıldığını takip eder
/// Her entity oyun boyunca sadece 1 kez çıkabilir
/// </summary>
[System.Serializable]
public class EntityPool
{
    public List<int> availableEntityIDs = new List<int>(); // Kullanılabilir entity ID'leri
    public List<int> usedEntityIDs = new List<int>(); // Kullanılmış entity ID'leri
    public string lastUpdateDate;
    
    public EntityPool()
    {
        availableEntityIDs = new List<int>();
        usedEntityIDs = new List<int>();
        lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
    
    /// <summary>
    /// Entity havuzunu başlat - Tüm entity'leri kullanılabilir yap
    /// </summary>
    public void InitializePool(int totalEntityCount)
    {
        availableEntityIDs.Clear();
        usedEntityIDs.Clear();
        
        // NPC hariç tüm entity'leri ekle (0-17, 18 NPC)
        for (int i = 0; i < totalEntityCount; i++)
        {
            if (i != 18) // NPC'yi havuza ekleme
            {
                availableEntityIDs.Add(i);
            }
        }
        
        lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
    
    /// <summary>
    /// Entity'yi kullanılmış olarak işaretle
    /// </summary>
    public void MarkEntityAsUsed(int entityID)
    {
        if (availableEntityIDs.Contains(entityID))
        {
            availableEntityIDs.Remove(entityID);
            
            if (!usedEntityIDs.Contains(entityID))
            {
                usedEntityIDs.Add(entityID);
            }
            
            lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
    }
    
    /// <summary>
    /// Kullanılabilir entity var mı kontrol et
    /// </summary>
    public bool HasAvailableEntities()
    {
        return availableEntityIDs.Count > 0;
    }
    
    /// <summary>
    /// Random kullanılabilir entity ID'si al
    /// </summary>
    public int GetRandomAvailableEntityID()
    {
        if (availableEntityIDs.Count == 0)
        {
            return -1; // Kullanılabilir entity yok
        }
        
        int randomIndex = UnityEngine.Random.Range(0, availableEntityIDs.Count);
        return availableEntityIDs[randomIndex];
    }
    
    /// <summary>
    /// EntityPool durumunu debug için göster
    /// </summary>
    public string GetPoolStatus()
    {
        return $"EntityPool: {availableEntityIDs.Count} kullanılabilir, {usedEntityIDs.Count} kullanılmış (Toplam: {availableEntityIDs.Count + usedEntityIDs.Count})";
    }
    
    /// <summary>
    /// Pool doluluk oranı (0.0 - 1.0)
    /// </summary>
    public float GetPoolUsagePercentage()
    {
        int total = availableEntityIDs.Count + usedEntityIDs.Count;
        if (total == 0) return 0f;
        return (float)usedEntityIDs.Count / total;
    }
}

