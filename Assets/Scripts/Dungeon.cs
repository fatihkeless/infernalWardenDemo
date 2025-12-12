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
    public GameObject fullPanel; // Unity'den atanacak onay paneli
    public Button yesButton; // Yes button
    public Button noButton; // No button
    
    private static Dungeon activeDungeon;
    private static bool confirmationButtonsInitialized = false;
    private static Button globalYesButton;
    private static Button globalNoButton;
    private Coroutine fullPanelCoroutine;
    
    // Static selectedEntity referansı (başka yerden set edilebilir)
    public static EntityData selectedEntity = null;
    private string dungeonID;
    private DungeonLocation dungeonLocationType;
    private List<Button> dungeonButtons = new List<Button>();
    public GameObject DungeonMapObj;
    
    // Spawn edilen prefab'leri takip etmek için
    private static List<GameObject> spawnedPrefabs = new List<GameObject>();

    public int dungeonSlot;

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
        
        // Başlangıçta panelleri kapat
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
        
        if (fullPanel != null)
        {
            fullPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Confirmation panel button'larını ayarla
    /// </summary>
    private void SetupConfirmationButtons()
    {
        if (confirmationButtonsInitialized)
        {
            return;
        }
        
        if (yesButton == null || noButton == null)
        {
            Debug.LogWarning("⚠️ Confirmation buttons atanmamış!");
            return;
        }
        
        globalYesButton = yesButton;
        globalNoButton = noButton;
        
        globalYesButton.onClick.RemoveAllListeners();
        globalNoButton.onClick.RemoveAllListeners();
        
        globalYesButton.onClick.AddListener(OnGlobalYesButtonClicked);
        globalNoButton.onClick.AddListener(OnGlobalNoButtonClicked);
        
        confirmationButtonsInitialized = true;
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
        // Chaos değerleri sadece raporlanıyor
        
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
        
        activeDungeon = this;
        
        if (IsDungeonFull())
        {
            Debug.Log($"⚠️ Dungeon dolu: {dungeonID}. Yeni entity kabul edilmiyor.");
            ShowFullPanelFeedback();
            return;
        }
        
        Debug.Log($"✅ Entity hazır: {GetEntityDisplayName(selectedEntity)} → {dungeonID} dungeon'ına yerleştirilecek");
        
        // Confirmation panel'i aç
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(true);
            Debug.Log($"❓ Onay paneli açıldı: Entity {GetEntityDisplayName(selectedEntity)} → {dungeonID}");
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
    private static void OnGlobalYesButtonClicked()
    {
        if (activeDungeon == null)
        {
            Debug.LogWarning("⚠️ Onaylanacak aktif dungeon yok!");
            return;
        }
        
        Debug.Log("✅ Yes button tıklandı - Entity kaydediliyor");
        activeDungeon.HideConfirmationPanel();
        activeDungeon.ConfirmEntityPlacement();
    }
    
    /// <summary>
    /// No button'a basıldığında - İptal et ve prefab'leri temizle
    /// </summary>
    private static void OnGlobalNoButtonClicked()
    {
        if (activeDungeon == null)
        {
            Debug.LogWarning("⚠️ İptal edilecek aktif dungeon yok!");
            return;
        }
        
        Debug.Log($"❌ No button tıklandı - İptal ediliyor");
        activeDungeon.HideConfirmationPanel();
        activeDungeon.ClearSpawnedPrefabs();
        
        if (activeDungeon.DungeonMapObj != null)
        {
            activeDungeon.DungeonMapObj.SetActive(false);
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
        
        // Entity'nin bu dungeon'daki zone türünü belirle
        string zoneType = "Unknown";
        if (selectedEntity.BestZone != null && selectedEntity.BestZone.Contains(dungeonLocationType))
        {
            zoneType = "Best Zone";
        }
        else if (selectedEntity.AcceptableZones != null && selectedEntity.AcceptableZones.Contains(dungeonLocationType))
        {
            zoneType = "Acceptable Zone";
        }
        else if (selectedEntity.ForbiddenZones != null && selectedEntity.ForbiddenZones.Contains(dungeonLocationType))
        {
            zoneType = "Forbidden Zone";
        }
        else
        {
            zoneType = "Unlisted Zone";
        }
        
        Debug.Log($"✅ Entity {GetEntityDisplayName(selectedEntity)} → {dungeonID} ({zoneType}) yerleştirildi!");
        
        // Entity'yi geçici olarak sakla (null yapmadan önce)
        EntityData placedEntity = selectedEntity;
        
        // Entity'yi dungeon'a kaydet ve chaos değişimini uygula
        DungeonManager.Instance.RegisterEntityToDungeon(
            dungeonID, 
            selectedEntity, 
            dungeonLocationType
        );

        // Entity yerleştirildikten sonra, bir sonraki seçim için selectedEntity'yi null yap
        selectedEntity = null;
        
        // Spawn edilmiş prefab'leri temizle (kayıt sonrası)
        ClearSpawnedPrefabs();
        
        if (GameManager.Instance != null)
        {
            // Entity dungeon'a yerleştirildi - ListGiven kontrolü için
            GameManager.Instance.OnEntityAccepted(placedEntity);
            
            // Bir sonraki entity'ye geç
            GameManager.Instance.OnEntityPlaced();
        }
        
        // DungeonMap'i kapat
        if (DungeonMapObj != null)
        {
            DungeonMapObj.SetActive(false);
        }
    }
    
    private void HideConfirmationPanel()
    {
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
    }
    
    private bool IsDungeonFull()
    {
        if (dungeonSlot <= 0 || DungeonManager.Instance == null)
        {
            return false;
        }
        
        DungeonData data = DungeonManager.Instance.GetDungeonData(dungeonID);
        int registeredCount = data != null ? data.registeredEntityIDs.Count : 0;
        return registeredCount >= dungeonSlot;
    }
    
    private void ShowFullPanelFeedback()
    {
        if (fullPanel == null)
        {
            return;
        }
        
        if (fullPanelCoroutine != null)
        {
            StopCoroutine(fullPanelCoroutine);
        }
        
        fullPanel.SetActive(true);
        fullPanelCoroutine = StartCoroutine(HideFullPanelAfterDelay(2f));
    }
    
    private IEnumerator HideFullPanelAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (fullPanel != null)
        {
            fullPanel.SetActive(false);
        }
        
        fullPanelCoroutine = null;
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
    /// Best Zone, Acceptable Zone veya Forbidden Zone'da olabilir (hepsi geçerli yerleştirme)
    /// </summary>
    private bool CheckIfEntityBelongsToDungeon(EntityData entity)
    {
        if (entity == null)
        {
            return false;
        }
        
        // Best Zone'da mı?
        if (entity.BestZone != null && entity.BestZone.Contains(dungeonLocationType))
        {
            return true;
        }
        
        // Acceptable Zone'da mı?
        if (entity.AcceptableZones != null && entity.AcceptableZones.Contains(dungeonLocationType))
        {
            return true;
        }
        
        // Forbidden Zone'da mı?
        if (entity.ForbiddenZones != null && entity.ForbiddenZones.Contains(dungeonLocationType))
        {
            return true;
        }
        
        // Hiçbir listede yoksa, "unlisted" zone olarak kabul edilir (yine de yerleştirilebilir)
        return true;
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
            Debug.Log($"🎯 Seçili Entity: {GetEntityDisplayName(entity)} (ID: {entity.ID})");
        }
        else
        {
            Debug.Log("🎯 Seçili Entity kaldırıldı");
        }

       
    }


    public static string GetEntityDisplayName(EntityData entity)
    {
        if (entity == null)
        {
            return "Unknown";
        }
        
        string rawName = entity.Name != EntityName.Null
            ? entity.Name.ToString()
            : ((EntityName)entity.ID).ToString();
        
        return NormalizeEntityName(rawName);
    }
    
    private static string NormalizeEntityName(string rawName)
    {
        if (string.IsNullOrEmpty(rawName))
        {
            return rawName;
        }
        
        return rawName.Replace("_", "'");
    }
}
