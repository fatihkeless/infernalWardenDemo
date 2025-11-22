using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public class DungeonManager : MonoBehaviour
{
    public static DungeonManager Instance { get; private set; }
    
    public List<GameObject> dungeonList = new List<GameObject>();
    
    public Transform deneme1;

    
    
    private DungeonDatabase dungeonDatabase;
    private Dictionary<string, DungeonData> dungeonDataDict = new Dictionary<string, DungeonData>();
    private const string SAVE_FILE_PATH = "DungeonDatabase.json"; // ESKİ - Geriye dönük uyumluluk için
   
   
   [ContextMenu("Show Save File Path")]
    private void ShowSaveFilePath()
    {
        // ESKİ:
        // string filePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_PATH);
        
        // YENİ:
        string filePath = Path.Combine(Application.dataPath, SAVE_FILE_PATH);
        
        Debug.Log($"📂 DungeonDatabase.json konumu: {filePath}");
        
        #if UNITY_EDITOR
        UnityEditor.EditorUtility.RevealInFinder(filePath);
        #else
        Application.OpenURL("file://" + Path.GetDirectoryName(filePath));
        #endif
    }

    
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
    
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log($"📂 Save Path: {Application.persistentDataPath}");
        
        // Eğer PauseManager'dan kayıt yüklenecekse, eski sistemi kullanma
        if (PendingSaveData.pendingSaveData == null && !PendingSaveData.shouldStartNewGame)
        {
            // Eski sistem - sadece geriye dönük uyumluluk için
            LoadDungeonDatabase();
        }
        else
        {
            // PauseManager sistemi kullanılıyor, yeni database oluştur
            dungeonDatabase = new DungeonDatabase();
        }
        
        InitializeDungeons();
        LogDungeonStatus();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    
    /// <summary>
    /// Dungeon'ları başlat - eğer yoksa oluştur, varsa yükle
    /// </summary>
    private void InitializeDungeons()
    {
        foreach (GameObject dungeonObj in dungeonList)
        {
            if (dungeonObj == null) continue;
            
            Dungeon dungeon = dungeonObj.GetComponent<Dungeon>();
            if (dungeon == null) continue;
            
            string dungeonID = dungeonObj.name;
            string dungeonName = dungeon.DungeonName != null ? dungeon.DungeonName.text : dungeonID;
            
            // Eğer bu dungeon veritabanında yoksa, yeni oluştur
            if (!dungeonDataDict.ContainsKey(dungeonID))
            {
                DungeonData newDungeon = new DungeonData(dungeonID, dungeonName);
                dungeonDataDict[dungeonID] = newDungeon;
                dungeonDatabase.dungeons.Add(newDungeon);
            }
            else
            {
                // Mevcut dungeon'ı güncelle
                DungeonData existingDungeon = dungeonDataDict[dungeonID];
                existingDungeon.dungeonName = dungeonName;
            }
        }
        
        SaveDungeonDatabase();
    }
    
    /// <summary>
    /// selectedEntity ile dungeon'a entity kaydet
    /// </summary>
    public void RegisterEntityToDungeon(string dungeonID, int entityID, List<DungeonLocation> entityDungeonLocations, DungeonLocation targetDungeonLocation)
    {
        if (!dungeonDataDict.ContainsKey(dungeonID))
        {
            Debug.LogWarning($"⚠️ Dungeon bulunamadı: {dungeonID}");
            return;
        }
        
        DungeonData dungeonData = dungeonDataDict[dungeonID];
        
        // Entity zaten kayıtlı mı kontrol et
        if (dungeonData.registeredEntityIDs.Contains(entityID))
        {
            Debug.Log($"ℹ️ Entity {entityID} zaten {dungeonID} dungeon'ında kayıtlı");
            return;
        }
        
        // Önceki stability'yi kaydet
        float previousStability = dungeonData.stability;
        
        // Entity'yi kaydet
        dungeonData.registeredEntityIDs.Add(entityID);
        
        // Stability hesapla (yeni kurallara göre)
        CalculateDungeonStabilityOnEntityPlacement(dungeonData, entityID, entityDungeonLocations, targetDungeonLocation);
        
        float stabilityChange = dungeonData.stability - previousStability;
        string stabilityChangeText = stabilityChange > 0 ? $"+{stabilityChange:F1}" : $"{stabilityChange:F1}";
        
        Debug.Log($"✅ Entity {entityID} ({((EntityName)entityID)}) {dungeonID} dungeon'ına kaydedildi. Stability: {previousStability:F1} → {dungeonData.stability:F1} ({stabilityChangeText})");
        
        SaveDungeonDatabase();
    }
    
    // Overload - eski kodla uyumluluk için
    public void RegisterEntityToDungeon(string dungeonID, int entityID)
    {
        // Varsayılan değerlerle çağır
        RegisterEntityToDungeon(dungeonID, entityID, null, DungeonLocation.InfernalBeings);
    }
    
    /// <summary>
    /// Entity yerleştirildiğinde stability'yi yeni kurallara göre hesapla
    /// </summary>
    private void CalculateDungeonStabilityOnEntityPlacement(DungeonData dungeonData, int newEntityID, List<DungeonLocation> entityDungeonLocations, DungeonLocation targetDungeonLocation)
    {
        float stabilityChange = 0f;
        
        // 1. Entity'nin doğru dungeon'a gidip gitmediğini kontrol et
        bool isCorrectDungeon = false;
        if (entityDungeonLocations != null && entityDungeonLocations.Count > 0)
        {
            isCorrectDungeon = entityDungeonLocations.Contains(targetDungeonLocation);
        }
        
        // Entity'nin DungeonLocation'ını bul (ilk location'ı kullan)
        DungeonLocation entityLocation = DungeonLocation.InfernalBeings; // Varsayılan
        if (entityDungeonLocations != null && entityDungeonLocations.Count > 0)
        {
            entityLocation = entityDungeonLocations[0];
        }
        
        // 2. Dungeon Location ilişkileri kontrolü
        if (isCorrectDungeon)
        {
            // Doğru dungeon'a girmiş - location ilişkilerine göre hesapla
            if (DungeonLocationRelations.AreFriends(entityLocation, targetDungeonLocation))
            {
                stabilityChange += 5f; // Dost dungeona girer: +5
                Debug.Log($"   📊 Dost dungeona yerleştirildi: +5 stability");
            }
            else if (DungeonLocationRelations.AreEnemies(entityLocation, targetDungeonLocation))
            {
                stabilityChange -= 15f; // Düşman dungeona girer: -15
                Debug.Log($"   📊 Düşman dungeona yerleştirildi: -15 stability");
            }
            // Nötr ise 0 (değişiklik yok)
        }
        else
        {
            // Alakasız bir yere girmiş: 0 (stability değişmez)
            Debug.Log($"   📊 Alakasız dungeon'a yerleştirildi: 0 stability değişikliği");
        }
        
        // 3. Zindandaki diğer entity'lerle ilişkileri kontrol et
        foreach (int existingEntityID in dungeonData.registeredEntityIDs)
        {
            if (existingEntityID == newEntityID) continue; // Kendisini atla
            
            // Entity Relations kontrolü
            bool areEntityFriends = false;
            bool areEntityEnemies = false;
            
            if (EntityRelations.Friends.ContainsKey(newEntityID) && 
                EntityRelations.Friends[newEntityID].Contains(existingEntityID))
            {
                areEntityFriends = true;
            }
            
            if (EntityRelations.Enemies.ContainsKey(newEntityID) && 
                EntityRelations.Enemies[newEntityID].Contains(existingEntityID))
            {
                areEntityEnemies = true;
            }
            
            // Zindanda düşman varlık varsa: -10
            if (areEntityEnemies)
            {
                stabilityChange -= 10f;
                Debug.Log($"   ⚔️ Zindanda düşman entity var (ID: {existingEntityID}): -10 stability");
            }
            // Zindanda dost varlık varsa: +5
            else if (areEntityFriends)
            {
                stabilityChange += 5f;
                Debug.Log($"   🤝 Zindanda dost entity var (ID: {existingEntityID}): +5 stability");
            }
            // Nötr ise değişiklik yok
        }
        
        // Stability'yi güncelle
        dungeonData.stability += stabilityChange;
        
        // Stability 0-100 aralığında sınırla
        dungeonData.stability = Mathf.Clamp(dungeonData.stability, 0f, 100f);
    }
    
    /// <summary>
    /// Dungeon stability'sini entity ilişkilerine göre hesapla (eski metod - geriye dönük uyumluluk için)
    /// </summary>
    private void CalculateDungeonStability(DungeonData dungeonData)
    {
        if (dungeonData.registeredEntityIDs.Count == 0)
        {
            dungeonData.stability = 50f;
            return;
        }
        
        float baseStability = 50f;
        float friendBonus = 0f;
        float enemyPenalty = 0f;
        
        // Her entity çifti için ilişkileri kontrol et
        for (int i = 0; i < dungeonData.registeredEntityIDs.Count; i++)
        {
            int entityID1 = dungeonData.registeredEntityIDs[i];
            
            for (int j = i + 1; j < dungeonData.registeredEntityIDs.Count; j++)
            {
                int entityID2 = dungeonData.registeredEntityIDs[j];
                
                // Dost kontrolü
                if (EntityRelations.Friends.ContainsKey(entityID1) && 
                    EntityRelations.Friends[entityID1].Contains(entityID2))
                {
                    friendBonus += 5f; // Her dost ilişkisi +5 stability
                }
                
                // Düşman kontrolü
                if (EntityRelations.Enemies.ContainsKey(entityID1) && 
                    EntityRelations.Enemies[entityID1].Contains(entityID2))
                {
                    enemyPenalty += 10f; // Her düşman ilişkisi -10 stability
                }
            }
        }
        
        float calculatedStability = baseStability + friendBonus - enemyPenalty;
        
        // Stability 0-100 aralığında sınırla
        dungeonData.stability = Mathf.Clamp(calculatedStability, 0f, 100f);
    }
    
    /// <summary>
    /// Tüm dungeon'ların ortalama stability'sini hesapla
    /// </summary>
    public float GetAverageStability()
    {
        // NULL KONTROLÜ EKLE
        if (dungeonDatabase == null || dungeonDatabase.dungeons == null || dungeonDatabase.dungeons.Count == 0)
        {
            Debug.LogWarning("⚠️ DungeonDatabase henüz yüklenmedi veya boş!");
            return 50f;
        }
        
        float totalStability = 0f;
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            totalStability += dungeon.stability;
        }
        
        return totalStability / dungeonDatabase.dungeons.Count;
    }
    
    /// <summary>
    /// Gün sonu stability kaydı oluştur
    /// </summary>
    public void RecordEndOfDayStability()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            DailyStabilityRecord record = new DailyStabilityRecord(today, dungeon.stability);
            record.events.Add($"Gün sonu stability: {dungeon.stability:F2}");
            dungeon.dailyStabilityRecords.Add(record);
            
            // Son 30 günü tut (daha eski kayıtları sil)
            if (dungeon.dailyStabilityRecords.Count > 30)
            {
                dungeon.dailyStabilityRecords.RemoveAt(0);
            }
        }
        
        dungeonDatabase.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        SaveDungeonDatabase();
        
        Debug.Log($"📅 Gün sonu stability kayıtları oluşturuldu. Ortalama Stability: {GetAverageStability():F2}");
    }
    
    /// <summary>
    /// Belirli bir dungeon'ın stability'sini al
    /// </summary>
    public float GetDungeonStability(string dungeonID)
    {
        if (dungeonDataDict.ContainsKey(dungeonID))
        {
            return dungeonDataDict[dungeonID].stability;
        }
        return 50f; // Varsayılan değer
    }
    
    /// <summary>
    /// Belirli bir dungeon'ın verisini al
    /// </summary>
    public DungeonData GetDungeonData(string dungeonID)
    {
        if (dungeonDataDict.ContainsKey(dungeonID))
        {
            return dungeonDataDict[dungeonID];
        }
        return null;
    }
    
    /// <summary>
    /// JSON dosyasından veritabanını yükle
    /// PauseManager sistemi kullanılıyorsa onu kullan, yoksa eski sistemi kullan
    /// </summary>
    public void LoadDungeonDatabase()
    {
        // PauseManager sistemi kullanılıyorsa, onu kullan
        PauseManager pauseManager = FindObjectOfType<PauseManager>();
        if (pauseManager != null && !string.IsNullOrEmpty(pauseManager.GetCurrentSaveSlot()))
        {
            string saveSlot = pauseManager.GetCurrentSaveSlot();
            string saveFolderPath = Path.Combine(Application.dataPath, "Saves");
            string dungeonDatabasePath = Path.Combine(saveFolderPath, $"DungeonDatabase_{saveSlot}.json");
            
            if (File.Exists(dungeonDatabasePath))
            {
                try
                {
                    string jsonData = File.ReadAllText(dungeonDatabasePath);
                    dungeonDatabase = JsonUtility.FromJson<DungeonDatabase>(jsonData);
                    
                    if (dungeonDatabase == null)
                    {
                        dungeonDatabase = new DungeonDatabase();
                    }
                    
                    // Dictionary'yi doldur
                    dungeonDataDict.Clear();
                    foreach (var dungeon in dungeonDatabase.dungeons)
                    {
                        dungeonDataDict[dungeon.dungeonID] = dungeon;
                    }
                    
                    Debug.Log($"📂 Dungeon veritabanı yüklendi (PauseManager - Slot {saveSlot}): {dungeonDatabase.dungeons.Count} dungeon bulundu");
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogError($"❌ Dungeon veritabanı yüklenirken hata: {e.Message}");
                }
            }
        }
        
        // Eski sistem - Geriye dönük uyumluluk için
        string filePath = GetSaveFilePath();
        
        if (File.Exists(filePath))
        {
            try
            {
                string jsonData = File.ReadAllText(filePath);
                dungeonDatabase = JsonUtility.FromJson<DungeonDatabase>(jsonData);
                
                if (dungeonDatabase == null)
                {
                    dungeonDatabase = new DungeonDatabase();
                }
                
                // Dictionary'yi doldur
                dungeonDataDict.Clear();
                foreach (var dungeon in dungeonDatabase.dungeons)
                {
                    dungeonDataDict[dungeon.dungeonID] = dungeon;
                }
                
                Debug.Log($"📂 Dungeon veritabanı yüklendi (Eski sistem): {dungeonDatabase.dungeons.Count} dungeon bulundu");
            }
            catch (Exception e)
            {
                Debug.LogError($"❌ Dungeon veritabanı yüklenirken hata: {e.Message}");
                dungeonDatabase = new DungeonDatabase();
            }
        }
        else
        {
            dungeonDatabase = new DungeonDatabase();
            Debug.Log("📝 Yeni dungeon veritabanı oluşturuldu");
        }
    }
    
    /// <summary>
    /// Veritabanını JSON dosyasına kaydet
    /// PauseManager sistemi kullanılıyorsa onu kullan, yoksa eski sistemi kullan
    /// </summary>
    public void SaveDungeonDatabase()
    {
        // PauseManager sistemi kullanılıyorsa, onu kullan
        PauseManager pauseManager = FindObjectOfType<PauseManager>();
        if (pauseManager != null && !string.IsNullOrEmpty(pauseManager.GetCurrentSaveSlot()))
        {
            // PauseManager.SaveGame() çağrılacak, burada sadece eski sistemi koruyoruz
            // PauseManager zaten DungeonDatabase'i kaydediyor
            Debug.Log("📝 PauseManager sistemi kullanılıyor, SaveDungeonDatabase atlandı");
            return;
        }
        
        // Eski sistem - Geriye dönük uyumluluk için
        try
        {
            dungeonDatabase.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string jsonData = JsonUtility.ToJson(dungeonDatabase, true);
            string filePath = GetSaveFilePath();
            
            File.WriteAllText(filePath, jsonData);
            Debug.Log("📝 Dungeon veritabanı kaydedildi (Eski sistem)");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Dungeon veritabanı kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// Kayıt dosyasının tam yolunu al
    /// </summary>
    private string GetSaveFilePath()
    {
          return Path.Combine(Application.dataPath, SAVE_FILE_PATH);
    }
    
    /// <summary>
    /// Tüm dungeon durumunu Debug.Log ile göster
    /// </summary>
    private void LogDungeonStatus()
    {
        Debug.Log("═══════════════════════════════════════════════════");
        Debug.Log("🏛️ DUNGEON VERİTABANI DURUMU");
        Debug.Log("═══════════════════════════════════════════════════");
        
        if (dungeonDatabase.dungeons.Count == 0)
        {
            Debug.Log("⚠️ Henüz dungeon bulunmuyor");
            return;
        }
        
        Debug.Log($"📊 Toplam Dungeon Sayısı: {dungeonDatabase.dungeons.Count}");
        Debug.Log($"📅 Son Güncelleme: {dungeonDatabase.lastUpdateDate}");
        Debug.Log($"📈 Ortalama Stability: {GetAverageStability():F2}");
        Debug.Log("");
        
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            Debug.Log($"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Debug.Log($"🏛️ Dungeon: {dungeon.dungeonName} ({dungeon.dungeonID})");
            Debug.Log($"📊 Stability: {dungeon.stability:F2}");
            Debug.Log($"👥 Kayıtlı Entity Sayısı: {dungeon.registeredEntityIDs.Count}");
            
            if (dungeon.registeredEntityIDs.Count > 0)
            {
                Debug.Log($"📋 Kayıtlı Entity'ler:");
                foreach (int entityID in dungeon.registeredEntityIDs)
                {
                    Debug.Log($"   • {((EntityName)entityID)} (ID: {entityID})");
                }
            }
            
            if (dungeon.dailyStabilityRecords.Count > 0)
            {
                Debug.Log($"📅 Son Stability Kayıtları:");
                int recordCount = Mathf.Min(5, dungeon.dailyStabilityRecords.Count);
                for (int i = dungeon.dailyStabilityRecords.Count - recordCount; i < dungeon.dailyStabilityRecords.Count; i++)
                {
                    var record = dungeon.dailyStabilityRecords[i];
                    Debug.Log($"   • {record.date}: {record.stability:F2}");
                }
            }
        }
        
        Debug.Log("═══════════════════════════════════════════════════");
    }
    
    /// <summary>
    /// Yeni oyun başlat - Tüm dungeon verilerini sıfırla
    /// </summary>
    public void StartNewGame()
    {
        // Tüm dungeon'ları varsayılan değerlere sıfırla
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            dungeon.stability = 50f; // Başlangıç stability
            dungeon.registeredEntityIDs.Clear();
            dungeon.dailyStabilityRecords.Clear();
        }
        
        // PauseManager sistemi kullanılıyor, burada kayıt yapmaya gerek yok
        // PauseManager.SaveGame() çağrılacak
        
        Debug.Log("🆕 Dungeon verileri sıfırlandı - Yeni oyun başlatıldı!");
    }
    
    /// <summary>
    /// DungeonDatabase'i al (PauseManager için)
    /// </summary>
    public DungeonDatabase GetDungeonDatabase()
    {
        return dungeonDatabase;
    }
    
    /// <summary>
    /// DungeonDatabase'i set et (PauseManager için)
    /// </summary>
    public void SetDungeonDatabase(DungeonDatabase newDatabase)
    {
        if (newDatabase == null)
        {
            Debug.LogWarning("⚠️ DungeonDatabase null!");
            return;
        }
        
        dungeonDatabase = newDatabase;
        
        // Dictionary'yi güncelle
        dungeonDataDict.Clear();
        foreach (var dungeon in dungeonDatabase.dungeons)
        {
            dungeonDataDict[dungeon.dungeonID] = dungeon;
        }
        
        Debug.Log($"📂 DungeonDatabase yüklendi: {dungeonDatabase.dungeons.Count} dungeon bulundu");
    }
}
