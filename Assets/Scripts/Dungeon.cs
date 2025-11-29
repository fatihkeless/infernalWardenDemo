using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Dungeon : MonoBehaviour, IPointerClickHandler
{
    public GameObject DungeonObject;
    public Text DungeonName;
    
    [Header("Confirmation Panel")]
    public GameObject confirmationPanel; // Unity'den atanacak onay paneli
    public Button yesButton; // Yes button
    public Button noButton; // No button
    
    // Static selectedEntity referansı (başka yerden set edilebilir)
    public static EntityData selectedEntity = null;
    private string dungeonID;
    private DungeonLocation dungeonLocationType;
    private List<Button> dungeonButtons = new List<Button>();
    public GameObject DungeonMapObj;
    
    // Spawn edilen prefab'leri takip etmek için
    private static List<GameObject> spawnedPrefabs = new List<GameObject>();

    // Start is called before the first frame update
    void Start()
    {
       
        DungeonObject = this.gameObject;

        DungeonMapObj = GameObject.FindGameObjectWithTag("DungeonMap");
        
        dungeonID = gameObject.name;
        
        // Tag'den DungeonLocation'ı belirle
        ParseDungeonLocationFromTag();
        
        // Child'lardaki button'ları bul ve onClick event'lerine bağla
        SetupDungeonButtons();
        
        // Confirmation panel button'larını ayarla
        SetupConfirmationButtons();
        
        // Başlangıçta confirmation panel'i kapat
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Confirmation panel button'larını ayarla
    /// </summary>
    private void SetupConfirmationButtons()
    {
        if (yesButton != null)
        {
            yesButton.onClick.RemoveAllListeners();
            yesButton.onClick.AddListener(OnYesButtonClicked);
        }
        
        if (noButton != null)
        {
            noButton.onClick.RemoveAllListeners();
            noButton.onClick.AddListener(OnNoButtonClicked);
        }
    }
    
    /// <summary>
    /// Child GameObject'lerindeki button'ları bul ve onClick event'lerine bağla
    /// </summary>
    private void SetupDungeonButtons()
    {
        dungeonButtons.Clear();
        
        // GetChild(0) ve GetChild(2) içindeki button'ları bul
        if (transform.childCount > 0)
        {
            // GetChild(0) içindeki button'ları bul
            Button button0 = transform.GetChild(0).GetComponent<Button>();
            if (button0 != null)
            {
                button0.onClick.AddListener(HandleDungeonClick);
                dungeonButtons.Add(button0);
                Debug.Log($"✅ GetChild(0) button bulundu ve bağlandı: {transform.GetChild(0).name}");
            }
            
            // GetChild(0) altındaki tüm child'larda button ara
            FindButtonsInChildren(transform.GetChild(0));
        }
        
        if (transform.childCount > 2)
        {
            // GetChild(2) içindeki button'ları bul
            Button button2 = transform.GetChild(2).GetComponent<Button>();
            if (button2 != null)
            {
                button2.onClick.AddListener(HandleDungeonClick);
                dungeonButtons.Add(button2);
                Debug.Log($"✅ GetChild(2) button bulundu ve bağlandı: {transform.GetChild(2).name}");
            }
            
            // GetChild(2) altındaki tüm child'larda button ara
            FindButtonsInChildren(transform.GetChild(2));
        }
        
        // Tüm child'larda recursive olarak button ara
        Button[] allButtons = GetComponentsInChildren<Button>(true);
        foreach (Button btn in allButtons)
        {
            if (!dungeonButtons.Contains(btn))
            {
                btn.onClick.AddListener(HandleDungeonClick);
                dungeonButtons.Add(btn);
                Debug.Log($"✅ Button bulundu ve bağlandı: {btn.gameObject.name}");
            }
        }
        
        Debug.Log($"📌 Toplam {dungeonButtons.Count} button bulundu ve bağlandı.");
    }
    
    /// <summary>
    /// Belirli bir transform altındaki tüm button'ları bul
    /// </summary>
    private void FindButtonsInChildren(Transform parent)
    {
        Button[] buttons = parent.GetComponentsInChildren<Button>(true);
        foreach (Button btn in buttons)
        {
            if (btn.transform != parent && !dungeonButtons.Contains(btn))
            {
                btn.onClick.AddListener(HandleDungeonClick);
                dungeonButtons.Add(btn);
                Debug.Log($"✅ Child button bulundu ve bağlandı: {btn.gameObject.name}");
            }
        }
    }
    
    /// <summary>
    /// Component destroy edildiğinde listener'ları temizle
    /// </summary>
    private void OnDestroy()
    {
        foreach (Button btn in dungeonButtons)
        {
            if (btn != null)
            {
                btn.onClick.RemoveListener(HandleDungeonClick);
            }
        }
        dungeonButtons.Clear();
    }
    
    /// <summary>
    /// GameObject'in tag'inden DungeonLocation enum değerini parse et
    /// </summary>
    private void ParseDungeonLocationFromTag()
    {
        string tag = gameObject.tag;
        
        // Tag'i DungeonLocation enum'ına çevir
        if (System.Enum.TryParse<DungeonLocation>(tag, true, out DungeonLocation location))
        {
            dungeonLocationType = location;
        }
        else
        {
            // Tag yoksa veya parse edilemezse, GameObject isminden dene
            string nameWithoutSpaces = gameObject.name.Replace(" ", "");
            if (System.Enum.TryParse<DungeonLocation>(nameWithoutSpaces, true, out DungeonLocation locationFromName))
            {
                dungeonLocationType = locationFromName;
            }
            else
            {
                Debug.LogWarning($"⚠️ Dungeon '{dungeonID}' için geçerli bir DungeonLocation bulunamadı. Tag: '{tag}'");
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        // Stability slider'ı güncelle
        
    }
    
    /// <summary>
    /// Dungeon'a tıklandığında çağrılır - Onay panelini aç
    /// Button onClick ve IPointerClickHandler için ortak metod
    /// </summary>
    private void HandleDungeonClick()
    {
        Debug.Log($"🖱️ Dungeon tıklandı: {dungeonID}");
        
        // Şu anki selectedEntity'yi kullan (GameManager'dan geliyor)
        if (selectedEntity == null)
        {
            Debug.LogWarning("⚠️ Seçili entity yok! GameManager henüz entity yüklemedi. Lütfen bir saniye bekleyin.");
            return;
        }
        
        if (DungeonManager.Instance == null)
        {
            Debug.LogError("❌ DungeonManager bulunamadı!");
            return;
        }
        
        if (GameManager.Instance == null)
        {
            Debug.LogError("❌ GameManager bulunamadı!");
            return;
        }
        
        Debug.Log($"✅ Entity hazır: {((EntityName)selectedEntity.ID)} → {dungeonID} dungeon'ına yerleştirilecek");
        
        // Confirmation panel'i aç
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(true);
            Debug.Log($"❓ Onay paneli açıldı: Entity {((EntityName)selectedEntity.ID)} → {dungeonID}");
        }
        else
        {
            Debug.LogWarning("⚠️ Confirmation panel atanmamış! Direkt kayıt yapılıyor.");
            // Panel yoksa direkt kaydet (fallback)
            ConfirmEntityPlacement();
        }
    }
    
    /// <summary>
    /// Yes button'a basıldığında - Entity'yi kaydet
    /// </summary>
    private void OnYesButtonClicked()
    {
        Debug.Log($"✅ Yes button tıklandı - Entity kaydediliyor");
        
        // Confirmation panel'i kapat
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
        
        // Entity'yi kaydet
        ConfirmEntityPlacement();
    }
    
    /// <summary>
    /// No button'a basıldığında - İptal et ve prefab'leri temizle
    /// </summary>
    private void OnNoButtonClicked()
    {
        Debug.Log($"❌ No button tıklandı - İptal ediliyor");
        
        // Confirmation panel'i kapat
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
        
        // Spawn edilmiş prefab'leri temizle
        ClearSpawnedPrefabs();
        
        // DungeonMap'i kapat (tekrar dungeon seçilebilir)
        if (DungeonMapObj != null)
        {
            DungeonMapObj.SetActive(false);
        }
        
        Debug.Log($"🔄 İptal edildi. Başka bir dungeon seçilebilir.");
    }
    
    /// <summary>
    /// Entity'yi dungeon'a kaydet (Yes button sonrası)
    /// </summary>
    private void ConfirmEntityPlacement()
    {
        if (selectedEntity == null)
        {
            Debug.LogWarning("⚠️ Seçili entity yok!");
            return;
        }
        
        // Entity'nin bu dungeon'a uygun olup olmadığını kontrol et
        bool isCorrectDungeon = CheckIfEntityBelongsToDungeon(selectedEntity);
        
        if (isCorrectDungeon)
        {
            Debug.Log($"✅ Entity {((EntityName)selectedEntity.ID)} doğru dungeon'a ({dungeonID}) yerleştirildi!");
        }
        else
        {
            Debug.LogWarning($"⚠️ Entity {((EntityName)selectedEntity.ID)} yanlış veya alakasız bir dungeon'a ({dungeonID}) yerleştirildi!");
        }
        
        // Entity'yi dungeon'a kaydet ve stability'yi hesapla
        DungeonManager.Instance.RegisterEntityToDungeon(
            dungeonID, 
            selectedEntity.ID, 
            selectedEntity.AcceptableZones, 
            dungeonLocationType
        );

        // Entity yerleştirildikten sonra, bir sonraki seçim için selectedEntity'yi null yap
        selectedEntity = null;
        
        // Spawn edilmiş prefab'leri temizle (kayıt sonrası)
        ClearSpawnedPrefabs();
        
        // Ortalama stability slider'ını güncelle
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateAverageStabilityUI();
            // Bir sonraki entity'ye geç
            GameManager.Instance.OnEntityPlaced();
        }
        
        // DungeonMap'i kapat
        if (DungeonMapObj != null)
        {
            DungeonMapObj.SetActive(false);
        }
    }
    
    /// <summary>
    /// Spawn edilmiş prefab'leri temizle
    /// </summary>
    private void ClearSpawnedPrefabs()
    {
        foreach (GameObject prefab in spawnedPrefabs)
        {
            if (prefab != null)
            {
                Destroy(prefab);
            }
        }
        spawnedPrefabs.Clear();
        Debug.Log($"🗑️ {spawnedPrefabs.Count} prefab temizlendi");
    }
    
    /// <summary>
    /// Prefab spawn edildiğinde bu metodu çağır (public - dışarıdan erişilebilir)
    /// </summary>
    public static void RegisterSpawnedPrefab(GameObject prefab)
    {
        if (prefab != null && !spawnedPrefabs.Contains(prefab))
        {
            spawnedPrefabs.Add(prefab);
            Debug.Log($"📦 Prefab kaydedildi: {prefab.name}");
        }
    }
    
    /// <summary>
    /// IPointerClickHandler interface'i için
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        HandleDungeonClick();
    }
    
    /// <summary>
    /// Entity'nin bu dungeon'a ait olup olmadığını kontrol et
    /// </summary>
    private bool CheckIfEntityBelongsToDungeon(EntityData entity)
    {
        if (entity.AcceptableZones == null || entity.AcceptableZones.Count == 0)
        {
            return false;
        }
        
        // Entity'nin DungeonLocation listesinde bu dungeon'ın tipi var mı?
        return entity.AcceptableZones.Contains(dungeonLocationType);
    }
    
    /// <summary>
    /// Bu dungeon'ın DungeonLocation tipini döndür
    /// </summary>
    public DungeonLocation GetDungeonLocationType()
    {
        return dungeonLocationType;
    }
    
    /// <summary>
    /// Dışarıdan selectedEntity'yi set etmek için
    /// </summary>
    public static void SetSelectedEntity(EntityData entity)
    {
        selectedEntity = entity;
        if (entity != null)
        {
            Debug.Log($"🎯 Seçili Entity: {((EntityName)entity.ID)} (ID: {entity.ID})");
        }
        else
        {
            Debug.Log("🎯 Seçili Entity kaldırıldı");
        }

       
    }
}
