using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Dungeon : MonoBehaviour
{
    public GameObject DungeonObject;
    public string DungeonName;

    public Button dungeonButton;
    
    [Header("Confirmation Panel")]
    public GameObject confirmationPanel;
    public GameObject fullPanel;
    public Button yesButton;
    public Button noButton;

    [Header("MAP SELECTED CARD Panel")]
    public GameObject selectedCardPanel;
    public Image dungeonMapImg;
    public Sprite dungeonMapOrginalImg;
    public Text dungeonNameCard;
    public Button oneDayButton;
    public Button threeDayButton;
    public Button fiveDayButton;
    public Button sevenDayButton;
    public Button placeInDungeon;
    public List<Image> slotImages;
    public Sprite selectedImg;
    public Sprite emptySlot;
    public Sprite busySlot;
    public Sprite lockedSlot;

    // DÜZELTME: activeDungeon yerine currentlyViewedDungeon kullan
    private static Dungeon currentlyViewedDungeon; // Şu anda paneli açık olan dungeon
    private static Button globalYesButton;
    private static Button globalNoButton;
    private static Button globalPlaceInDungeonButton; // Global button referansı
    private Coroutine fullPanelCoroutine;
    
    public static EntityData selectedEntity = null;
    private string dungeonID;
    private DungeonLocation dungeonLocationType;
    private List<Button> dungeonButtons = new List<Button>();
    public GameObject DungeonMapObj;
    
    private static List<GameObject> spawnedPrefabs = new List<GameObject>();
    
    private static Button selectedDayButton = null;
    private static int selectedDayButtonIndex = 0;
    private Sprite[] dayButtonOriginalSprites = new Sprite[4];
    
    public int dungeonSlot;

    void Awake()
    {
        dungeonButton = this.gameObject.GetComponent<Button>();
        DungeonName = gameObject.name;
        dungeonID = GetUniqueDungeonID();
        
        Debug.Log($"🏛️ Dungeon Awake: Name={gameObject.name}, ID={dungeonID}, Tag={gameObject.tag}");
    }

    void Start()
    {
        DungeonObject = this.gameObject;
        DungeonMapObj = GameObject.FindGameObjectWithTag("DungeonMap");
        dungeonButton.onClick.AddListener(selectedMapCardUpdate);
        
        ParseDungeonLocationFromTag();
        SetupConfirmationButtons();
        SetupDayButtons();
        SetupPlaceInDungeonButton();
        
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
        
        if (fullPanel != null)
        {
            fullPanel.SetActive(false);
        }
        
        Debug.Log($"✅ Dungeon başlatıldı: {dungeonID} (Location: {dungeonLocationType})");
    }
    
    private string GetUniqueDungeonID()
    {
        string tag = gameObject.tag;
        
        if (System.Enum.TryParse<DungeonLocation>(tag, true, out DungeonLocation locationFromTag))
        {
            return locationFromTag.ToString();
        }
        
        string nameWithoutSpaces = gameObject.name.Replace(" ", "");
        if (System.Enum.TryParse<DungeonLocation>(nameWithoutSpaces, true, out DungeonLocation locationFromName))
        {
            return locationFromName.ToString();
        }
        
        Debug.LogWarning($"⚠️ Dungeon '{gameObject.name}' için geçerli DungeonLocation bulunamadı!");
        return gameObject.name;
    }
    
    private void SetupConfirmationButtons()
    {
        if (yesButton != null && globalYesButton == null)
        {
            globalYesButton = yesButton;
            globalYesButton.onClick.RemoveAllListeners();
            globalYesButton.onClick.AddListener(OnGlobalYesButtonClicked);
        }
        
        if (noButton != null && globalNoButton == null)
        {
            globalNoButton = noButton;
            globalNoButton.onClick.RemoveAllListeners();
            globalNoButton.onClick.AddListener(OnGlobalNoButtonClicked);
        }
    }
    
    /// <summary>
    /// DÜZELTME: PlaceInDungeon button'unu sadece bir kez ayarla (global)
    /// </summary>
    private void SetupPlaceInDungeonButton()
    {
        if (placeInDungeon != null && globalPlaceInDungeonButton == null)
        {
            globalPlaceInDungeonButton = placeInDungeon;
            globalPlaceInDungeonButton.onClick.RemoveAllListeners();
            globalPlaceInDungeonButton.onClick.AddListener(OnGlobalPlaceInDungeonClicked);
            Debug.Log("✅ Global PlaceInDungeon button ayarlandı");
            
            if (selectedCardPanel != null)
            {
                selectedCardPanel.SetActive(false);
            }
        }
    }
    
    private void SetupDayButtons()
    {
        Button[] dayButtons = { oneDayButton, threeDayButton, fiveDayButton, sevenDayButton };
        
        for (int i = 0; i < dayButtons.Length; i++)
        {
            if (dayButtons[i] != null)
            {
               

                Image buttonImage = dayButtons[i].GetComponent<Image>();
                if (buttonImage != null)
                {
                    dayButtonOriginalSprites[i] = buttonImage.sprite;
                }
                
                int dayIndex = i;
                dayButtons[i].onClick.RemoveAllListeners();
                dayButtons[i].onClick.AddListener(() => OnDayButtonClicked(dayButtons[dayIndex], dayIndex));
            }
        }
        
        
    }
    
    private void OnDayButtonClicked(Button clickedButton, int buttonIndex)
    {
        if (clickedButton == null) return;

        SelectDayButton(clickedButton, buttonIndex);
    }
    
    private void SelectDayButton(Button buttonToSelect, int buttonIndex)
    {
        if (buttonToSelect == null) return;
        
        selectedDayButton = buttonToSelect;
        selectedDayButtonIndex = buttonIndex;
        UpdateAllDungeonDayButtons();
        
        Debug.Log($"📅 Day button seçildi: {buttonToSelect.name} (Index: {buttonIndex})");
    }

    private IEnumerator RefreshDayButtonVisualsAfterFrame()
    {
        yield return null;
        UpdateDayButtonVisuals();
    }
    
    private static void UpdateAllDungeonDayButtons()
    {
        Dungeon[] allDungeons = FindObjectsOfType<Dungeon>();
        foreach (Dungeon dungeon in allDungeons)
        {
            if (dungeon != null)
            {
                dungeon.UpdateDayButtonVisuals();
                dungeon.StartCoroutine(dungeon.RefreshDayButtonVisualsAfterFrame());
            }
        }
    }
    
    private int GetSelectedDayDuration()
    {
        switch (selectedDayButtonIndex)
        {
            case 0: return 1;
            case 1: return 3;
            case 2: return 5;
            case 3: return 7;
            default: return 1;
        }
    }
    
    /// <summary>
    /// DÜZELTME: Global PlaceInDungeon button handler
    /// currentlyViewedDungeon'ı kullanır
    /// </summary>
    private static void OnGlobalPlaceInDungeonClicked()
    {
        if (currentlyViewedDungeon == null)
        {
            Debug.LogWarning("⚠️ Görüntülenen dungeon yok!");
            return;
        }
        
        if (selectedEntity == null)
        {
            Debug.LogWarning("⚠️ Seçili entity yok!");
            return;
        }
        
        if (DungeonManager.Instance == null)
        {
            Debug.LogError("❌ DungeonManager bulunamadı!");
            return;
        }
        
        // DÜZELTME: currentlyViewedDungeon'ı kullan
        if (currentlyViewedDungeon.IsDungeonFull())
        {
            Debug.Log($"⚠️ Dungeon dolu: {currentlyViewedDungeon.dungeonID}");
            currentlyViewedDungeon.ShowFullPanelFeedback();
            return;
        }
        
        Debug.Log($"✅ Place in dungeon: {GetEntityDisplayName(selectedEntity)} → {currentlyViewedDungeon.dungeonID}");
        
        if (currentlyViewedDungeon.confirmationPanel != null)
        {
            currentlyViewedDungeon.confirmationPanel.SetActive(true);
        }
        else
        {
            currentlyViewedDungeon.ConfirmEntityPlacement();
        }
    }
    
    private void ParseDungeonLocationFromTag()
    {
        string tag = gameObject.tag;
        
        if (System.Enum.TryParse<DungeonLocation>(tag, true, out DungeonLocation location))
        {
            dungeonLocationType = location;
        }
        else
        {
            string nameWithoutSpaces = gameObject.name.Replace(" ", "");
            if (System.Enum.TryParse<DungeonLocation>(nameWithoutSpaces, true, out DungeonLocation locationFromName))
            {
                dungeonLocationType = locationFromName;
            }
            else
            {
                Debug.LogWarning($"⚠️ Dungeon '{dungeonID}' için geçerli DungeonLocation bulunamadı. Tag: '{tag}'");
            }
        }
    }

    void Update()
    {
        // Chaos değerleri
    }

    /// <summary>
    /// DÜZELTME: Panel açıldığında currentlyViewedDungeon'ı set et
    /// </summary>
    void selectedMapCardUpdate()
    {
        // Bu dungeon'ı aktif olarak işaretle
        currentlyViewedDungeon = this;
        Debug.Log($"🎯 Görüntülenen dungeon: {dungeonID}");
        
        if (selectedCardPanel != null)
        {
            selectedCardPanel.SetActive(true);
        }
        
        dungeonNameCard.text = DungeonName;
        dungeonMapImg.sprite = dungeonMapOrginalImg;
        
        UpdateDayButtonVisuals();
        
        int registeredEntityCount = 0;
        if (DungeonManager.Instance != null)
        {
            DungeonData dungeonData = DungeonManager.Instance.GetDungeonData(dungeonID);
            if (dungeonData != null)
            {
                registeredEntityCount = dungeonData.registeredEntityIDs.Count;
                Debug.Log($"📊 Dungeon {dungeonID}: {registeredEntityCount}/{dungeonSlot} slot dolu");
            }
        }
        
        for(int i = 0; i < slotImages.Count; i++)
        {
            if(i < dungeonSlot)
            {
                if(i < registeredEntityCount)
                {
                    slotImages[i].sprite = busySlot;
                }
                else
                {
                    slotImages[i].sprite = emptySlot;
                }
            }
            else
            {
                slotImages[i].sprite = lockedSlot;
            }
        }
    }
    
    private void UpdateDayButtonVisuals()
    {
        Button[] dayButtons = { oneDayButton, threeDayButton, fiveDayButton, sevenDayButton };
        
        for (int i = 0; i < dayButtons.Length; i++)
        {
            if (dayButtons[i] != null)
            {
                Image buttonImage = dayButtons[i].GetComponent<Image>();
                if (buttonImage != null)
                {
                    if (i == selectedDayButtonIndex && selectedImg != null)
                    {
                        buttonImage.sprite = selectedImg;
                    }
                    else
                    {
                        if (dayButtonOriginalSprites[i] != null)
                        {
                            buttonImage.sprite = dayButtonOriginalSprites[i];
                        }
                    }
                    buttonImage.SetAllDirty();
                }
            }
        }
    }
    
    private void HandleDungeonClick()
    {
        Debug.Log($"🖱️ Dungeon tıklandı: {dungeonID}");
        
        if (selectedEntity == null)
        {
            Debug.LogWarning("⚠️ Seçili entity yok!");
            return;
        }
        
        currentlyViewedDungeon = this;
        
        if (IsDungeonFull())
        {
            Debug.Log($"⚠️ Dungeon dolu: {dungeonID}");
            ShowFullPanelFeedback();
            return;
        }
        
        Debug.Log($"✅ Entity hazır: {GetEntityDisplayName(selectedEntity)} → {dungeonID}");
        
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(true);
        }
        else
        {
            ConfirmEntityPlacement();
        }
    }
    
    private static void OnGlobalYesButtonClicked()
    {
        if (currentlyViewedDungeon == null)
        {
            Debug.LogWarning("⚠️ Onaylanacak aktif dungeon yok!");
            return;
        }
        
        // Dungeon'a giriş sesi çal
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayDungeonInSound();
        }
        
        if (currentlyViewedDungeon.selectedCardPanel != null)
        {
            currentlyViewedDungeon.selectedCardPanel.SetActive(false);
        }
        
        Debug.Log($"✅ Yes button tıklandı - {currentlyViewedDungeon.dungeonID}");
        currentlyViewedDungeon.HideConfirmationPanel();
        currentlyViewedDungeon.ConfirmEntityPlacement();
    }
    
    private static void OnGlobalNoButtonClicked()
    {
        if (currentlyViewedDungeon == null)
        {
            Debug.LogWarning("⚠️ İptal edilecek aktif dungeon yok!");
            return;
        }
        
        Debug.Log($"❌ No button tıklandı - {currentlyViewedDungeon.dungeonID}");
        currentlyViewedDungeon.HideConfirmationPanel();
        currentlyViewedDungeon.ClearSpawnedPrefabs();
        
        if (currentlyViewedDungeon.confirmationPanel != null)
        {
            currentlyViewedDungeon.confirmationPanel.SetActive(false);
        }
    }
    
    private void ConfirmEntityPlacement()
    {
        if (selectedEntity == null)
        {
            Debug.LogWarning("⚠️ Seçili entity yok!");
            return;
        }
        
        string targetDungeonID = this.dungeonID;
        DungeonLocation targetDungeonLocation = this.dungeonLocationType;
        
        Debug.Log($"🔍 Entity yerleştiriliyor: {GetEntityDisplayName(selectedEntity)} → DungeonID: {targetDungeonID}");
        
        string zoneType = "Unknown";
        if (selectedEntity.BestZone != null && selectedEntity.BestZone.Contains(targetDungeonLocation))
        {
            zoneType = "Best Zone";
        }
        else if (selectedEntity.AcceptableZones != null && selectedEntity.AcceptableZones.Contains(targetDungeonLocation))
        {
            zoneType = "Acceptable Zone";
        }
        else if (selectedEntity.ForbiddenZones != null && selectedEntity.ForbiddenZones.Contains(targetDungeonLocation))
        {
            zoneType = "Forbidden Zone";
        }
        else
        {
            zoneType = "Unlisted Zone";
        }
        
        Debug.Log($"✅ Entity {GetEntityDisplayName(selectedEntity)} → {targetDungeonID} ({zoneType})");
        
        EntityData placedEntity = selectedEntity;
        
        int selectedDurationDays = GetSelectedDayDuration();
        int durationDays = selectedDurationDays + 1;
        
        Debug.Log($"📅 Seçilen süre: {selectedDurationDays} gün, Kaydedilecek süre: {durationDays} gün");
        
        DungeonManager.Instance.RegisterEntityToDungeon(
            targetDungeonID, 
            selectedEntity, 
            targetDungeonLocation,
            durationDays,
            selectedDurationDays
        );

        selectedEntity = null;
        ClearSpawnedPrefabs();
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnEntityAccepted(placedEntity);
            GameManager.Instance.OnEntityPlaced();
        }
        
        if (DungeonMapObj != null)
        {
            DungeonMapObj.SetActive(false);
        }
        
        if (selectedCardPanel != null)
        {
            selectedCardPanel.SetActive(false);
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
    }
    
    public static void RegisterSpawnedPrefab(GameObject prefab)
    {
        if (prefab != null && !spawnedPrefabs.Contains(prefab))
        {
            spawnedPrefabs.Add(prefab);
        }
    }
    
    private bool CheckIfEntityBelongsToDungeon(EntityData entity)
    {
        if (entity == null)
        {
            return false;
        }
        
        if (entity.BestZone != null && entity.BestZone.Contains(dungeonLocationType))
        {
            return true;
        }
        
        if (entity.AcceptableZones != null && entity.AcceptableZones.Contains(dungeonLocationType))
        {
            return true;
        }
        
        if (entity.ForbiddenZones != null && entity.ForbiddenZones.Contains(dungeonLocationType))
        {
            return true;
        }
        
        return true;
    }
    
    public DungeonLocation GetDungeonLocationType()
    {
        return dungeonLocationType;
    }
    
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