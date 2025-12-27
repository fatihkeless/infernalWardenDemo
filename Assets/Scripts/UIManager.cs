using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tüm UI elementlerini ve button event'lerini yöneten manager
/// Single Responsibility Principle: Sadece UI ile ilgili işlemleri yönetir
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }
    
    #region UI References
    [Header("Entity UI")]
    [SerializeField] protected internal GameObject entityImage;
    [SerializeField] protected internal GameObject entityInfoImage;
    [SerializeField] protected internal Text entityNameText;
    [SerializeField] protected internal Text nameOriginText;
    [SerializeField] protected internal Text elementText;
    [SerializeField] protected internal Text dangerLevelText;
    [SerializeField] protected internal Text dialogueText;
    
    [Header("Day UI")]
    [SerializeField] protected internal Text dayText;
    [SerializeField] protected internal GameObject endOfDayPanel;
    [SerializeField] protected internal Text dayEndInfoText;
    
    [Header("Chaos UI")]
    [SerializeField] protected internal Image averageStabilityFill;
    [SerializeField] protected internal Text averageStabilityText;
    [SerializeField] protected internal Image chaosFillImage;
    
    [Header("Buttons")]
    [SerializeField] protected internal Button rejectButton;
    [SerializeField] protected internal Button acceptButton;
    [SerializeField] protected internal Button waitlistButton;
    [SerializeField] protected internal Button nextEntityButton;
    [SerializeField] protected internal Button nextDayButton;
    [SerializeField] protected internal Button saveExitButton;
    
    [Header("ListGiven Panel")]
    [SerializeField] protected internal GameObject listGivenPanel;
    [SerializeField] protected internal Text listGivenTitleText;
    [SerializeField] protected internal Text listGivenDescriptionText;
    [SerializeField] protected internal Text listGivenEntitiesText;
    [SerializeField] protected internal Button listGivenAcceptButton;
    [SerializeField] protected internal Button listGivenRejectButton;
    
    [Header("Other")]
    [SerializeField] protected internal GameObject dungeonMapObject;
    [SerializeField] protected internal GameObject selectedMinimap;
    
    [Header("Animation Settings")]
    [SerializeField] [Range(0.1f, 2f)] protected internal float entityFadeDuration = 0.5f;
    [SerializeField] protected internal bool useEntityFadeEffect = true;
    #endregion
    
    #region Events
    public event Action OnRejectClicked;
    public event Action OnAcceptClicked;
    public event Action OnWaitlistClicked;
    public event Action OnNextEntityClicked;
    public event Action OnNextDayClicked;
    public event Action OnSaveExitClicked;
    public event Action OnListGivenAcceptClicked;
    public event Action OnListGivenRejectClicked;
    #endregion
    
    #region Properties
    public GameObject EntityImage => entityImage;
    public GameObject EntityInfoImage => entityInfoImage;
    public Text EntityNameText => entityNameText;
    public Text DialogueText => dialogueText;
    public Text DayText => dayText;
    public GameObject EndOfDayPanel => endOfDayPanel;
    public Text DayEndInfoText => dayEndInfoText;
    public Image ChaosFillImage => chaosFillImage;
    public Image AverageStabilityFill => averageStabilityFill;
    public Text AverageStabilityText => averageStabilityText;
    public GameObject DungeonMapObject => dungeonMapObject;
    #endregion
    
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
    }
    
    private void Start()
    {
        SetupButtons();
    }
    
    /// <summary>
    /// Button event'lerini ayarla
    /// </summary>
    private void SetupButtons()
    {
        if (rejectButton != null)
        {
            rejectButton.onClick.RemoveAllListeners();
            rejectButton.onClick.AddListener(() => OnRejectClicked?.Invoke());
        }
        
        if (acceptButton != null)
        {
            acceptButton.onClick.RemoveAllListeners();
            acceptButton.onClick.AddListener(() => OnAcceptClicked?.Invoke());
        }
        
        if (waitlistButton != null)
        {
            waitlistButton.onClick.RemoveAllListeners();
            waitlistButton.onClick.AddListener(() => OnWaitlistClicked?.Invoke());
        }
        
        if (nextEntityButton != null)
        {
            nextEntityButton.onClick.RemoveAllListeners();
            nextEntityButton.onClick.AddListener(() => OnNextEntityClicked?.Invoke());
        }
        
        if (nextDayButton != null)
        {
            nextDayButton.onClick.RemoveAllListeners();
            nextDayButton.onClick.AddListener(() => OnNextDayClicked?.Invoke());
        }
        
        if (saveExitButton != null)
        {
            saveExitButton.onClick.RemoveAllListeners();
            saveExitButton.onClick.AddListener(() => OnSaveExitClicked?.Invoke());
        }
        
        // ListGiven Panel buttons
        if (listGivenAcceptButton != null)
        {
            listGivenAcceptButton.onClick.RemoveAllListeners();
            listGivenAcceptButton.onClick.AddListener(() => OnListGivenAcceptClicked?.Invoke());
        }
        
        if (listGivenRejectButton != null)
        {
            listGivenRejectButton.onClick.RemoveAllListeners();
            listGivenRejectButton.onClick.AddListener(() => OnListGivenRejectClicked?.Invoke());
        }
        
        // ListGiven panel'i başlangıçta kapalı
        if (listGivenPanel != null)
        {
            listGivenPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Entity görsellerini güncelle
    /// </summary>
    public void UpdateEntityVisuals(EntityData entity)
    {
        if (entity == null) return;
        
        if (entityImage != null)
        {
            SpriteRenderer spriteRenderer = entityImage.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = entity.Image;
            }
        }
        
        if (entityInfoImage != null)
        {
            Image image = entityInfoImage.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = entity.Image;
            }
        }
        
        if (entityNameText != null)
        {
            entityNameText.text = GetEntityDisplayName(entity);
        }
    }
    
    /// <summary>
    /// Entity görünürlüğünü ayarla (Fade animasyonu ile)
    /// </summary>
    public void SetEntityVisibility(bool visible)
    {
        if (visible)
        {
            // Fade In - Karakteri göster
            if (useEntityFadeEffect && AnimationManager.Instance != null)
            {
                if (entityImage != null)
                {
                    AnimationManager.Instance.FadeInObject(entityImage, entityFadeDuration);
                }
                
                if (entityInfoImage != null)
                {
                    AnimationManager.Instance.FadeInObject(entityInfoImage, entityFadeDuration);
                }
                
                if (entityNameText != null)
                {
                    AnimationManager.Instance.FadeInObject(entityNameText.gameObject, entityFadeDuration);
                }
            }
            else
            {
                // Animasyon kapalıysa direkt göster
                if (entityImage != null)
                {
                    entityImage.SetActive(true);
                }
                
                if (entityInfoImage != null)
                {
                    entityInfoImage.SetActive(true);
                }
                
                if (entityNameText != null)
                {
                    entityNameText.gameObject.SetActive(true);
                }
            }
        }
        else
        {
            // Fade Out - Karakteri gizle
            if (useEntityFadeEffect && AnimationManager.Instance != null)
            {
                if (entityImage != null)
                {
                    AnimationManager.Instance.FadeOutObject(entityImage, entityFadeDuration);
                }
                
                if (entityInfoImage != null)
                {
                    AnimationManager.Instance.FadeOutObject(entityInfoImage, entityFadeDuration);
                }
                
                if (entityNameText != null)
                {
                    AnimationManager.Instance.FadeOutObject(entityNameText.gameObject, entityFadeDuration);
                }
            }
            else
            {
                // Animasyon kapalıysa direkt gizle
                if (entityImage != null)
                {
                    entityImage.SetActive(false);
                }
                
                if (entityInfoImage != null)
                {
                    entityInfoImage.SetActive(false);
                }
                
                if (entityNameText != null)
                {
                    entityNameText.gameObject.SetActive(false);
                }
            }
            
            // Dialogue text'i temizle
            if (dialogueText != null)
            {
                dialogueText.text = "";
            }
        }
    }
    
    /// <summary>
    /// Button'ları aktif/pasif yap (animasyonlu)
    /// </summary>
    public void SetButtonsInteractable(bool interactable, bool includeNextButton = false)
    {
        AnimationManager animManager = AnimationManager.Instance;
        
        if (rejectButton != null)
        {
            rejectButton.interactable = interactable;
            
            if (animManager != null)
            {
                if (interactable)
                    animManager.FadeInButton(rejectButton.gameObject);
                else
                    animManager.FadeOutButton(rejectButton.gameObject);
            }
            else
            {
                rejectButton.gameObject.SetActive(interactable);
            }
        }
        
        if (acceptButton != null)
        {
            acceptButton.interactable = interactable;
            
            if (animManager != null)
            {
                if (interactable)
                    animManager.FadeInButton(acceptButton.gameObject);
                else
                    animManager.FadeOutButton(acceptButton.gameObject);
            }
            else
            {
                acceptButton.gameObject.SetActive(interactable);
            }
        }
        
        if (waitlistButton != null)
        {
            waitlistButton.interactable = interactable;
            
            if (animManager != null)
            {
                if (interactable)
                    animManager.FadeInButton(waitlistButton.gameObject);
                else
                    animManager.FadeOutButton(waitlistButton.gameObject);
            }
            else
            {
                waitlistButton.gameObject.SetActive(interactable);
            }
        }
        
        if (includeNextButton && nextEntityButton != null)
        {
            nextEntityButton.interactable = !interactable;
            
            if (animManager != null)
            {
                if (!interactable) // NextButton entity gizliyken aktif
                    animManager.FadeInButton(nextEntityButton.gameObject);
                else
                    animManager.FadeOutButton(nextEntityButton.gameObject);
            }
            else
            {
                nextEntityButton.gameObject.SetActive(!interactable);
            }
        }
    }
    
    /// <summary>
    /// Accept ve Reject butonlarını tamamen gizle/göster (SetActive kullanarak)
    /// </summary>
    public void HideDecisionButtons(bool hide)
    {
        if (rejectButton != null)
        {
            rejectButton.gameObject.SetActive(!hide);
        }
        
        if (acceptButton != null)
        {
            acceptButton.gameObject.SetActive(!hide);
        }
        
        if (waitlistButton != null)
        {
            waitlistButton.gameObject.SetActive(!hide);
        }
        
        Debug.Log($"🔘 Decision buttons {(hide ? "gizlendi" : "gösterildi")}");
    }
    
    /// <summary>
    /// Gün UI'sini güncelle
    /// </summary>
    public void UpdateDayUI(int currentDay)
    {
        if (dayText != null)
        {
            dayText.text = currentDay.ToString();
        }
    }
    
    /// <summary>
    /// Chaos UI'yi güncelle (End of Day'de gösterilir - averageStabilityFill)
    /// </summary>
    public void UpdateChaosUI(float chaosValue, float maxChaos = 100f)
    {
        float normalized = Mathf.Clamp01(chaosValue / maxChaos);
        
        if (averageStabilityFill != null)
        {
            averageStabilityFill.fillAmount = normalized;
        }
        
        if (averageStabilityText != null)
        {
            averageStabilityText.text = $"Chaos Points: {chaosValue:F1}";
        }
    }
    
    /// <summary>
    /// Temperature UI'yi güncelle (Her placement'ta güncellenir - chaosFillImage)
    /// </summary>
    public void UpdateTemperatureUI(float temperatureValue, float maxTemp = 100f)
    {
        float normalized = Mathf.Clamp01(temperatureValue / maxTemp);
        
        if (chaosFillImage != null)
        {
            chaosFillImage.fillAmount = normalized;
        }
        
        Debug.Log($"🌡️ Temperature UI güncellendi: {temperatureValue:F1} / {maxTemp:F1} ({normalized * 100f:F1}%)");
    }
    
    /// <summary>
    /// Gün sonu bilgilerini güncelle
    /// </summary>
    public void UpdateDayEndInfo(string info)
    {
        if (dayEndInfoText != null)
        {
            dayEndInfoText.text = info;
        }
    }
    
    /// <summary>
    /// Entity display name'i al
    /// </summary>
    private string GetEntityDisplayName(EntityData entity)
    {
        if (entity == null) return "Unknown";
        
        string rawName = entity.Name != EntityName.Null
            ? entity.Name.ToString()
            : ((EntityName)entity.ID).ToString();
        
        return rawName.Replace("_", "'");
    }
    
    /// <summary>
    /// Dungeon haritasını aç/kapat
    /// </summary>
    public void SetDungeonMapActive(bool active)
    {
        if (dungeonMapObject != null)
        {
            dungeonMapObject.SetActive(active);
        }
    }
    
    /// <summary>
    /// End of day panelini aç/kapat
    /// </summary>
    public void SetEndOfDayPanelActive(bool active)
    {
        if (endOfDayPanel != null)
        {
            endOfDayPanel.SetActive(active);
        }
    }
    
    /// <summary>
    /// Chaos fill image'i göster/gizle
    /// </summary>
    public void SetChaosFillActive(bool active)
    {
        if (chaosFillImage != null)
        {
            chaosFillImage.gameObject.SetActive(active);
        }
    }
    
    /// <summary>
    /// ListGiven panel'ini göster
    /// </summary>
    public void ShowListGivenPanel(string title, string description, List<EntityName> entityList)
    {
        if (listGivenPanel == null)
        {
            Debug.LogWarning("⚠️ ListGiven Panel atanmamış!");
            return;
        }
        
        // Title
        if (listGivenTitleText != null)
        {
            listGivenTitleText.text = title;
        }
        
        // Description
        if (listGivenDescriptionText != null)
        {
            listGivenDescriptionText.text = description;
        }
        
        // Entity List
        if (listGivenEntitiesText != null && entityList != null)
        {
            string entityListText = "Listedeki kişiler:\n";
            for (int i = 0; i < entityList.Count; i++)
            {
                string entityName = entityList[i].ToString().Replace("_", "'");
                entityListText += $"{i + 1}. {entityName}\n";
            }
            listGivenEntitiesText.text = entityListText;
        }
        
        listGivenPanel.SetActive(true);
        // For ListGiven flow we do NOT show Yes/No buttons — this panel is informational only
        if (listGivenAcceptButton != null)
        {
            listGivenAcceptButton.gameObject.SetActive(false);
            listGivenAcceptButton.interactable = false;
        }
        if (listGivenRejectButton != null)
        {
            listGivenRejectButton.gameObject.SetActive(false);
            listGivenRejectButton.interactable = false;
        }

        Debug.Log($"📋 ListGiven Panel açıldı: {title}");
    }
    
    /// <summary>
    /// ListGiven panel'ini gizle
    /// </summary>
    public void HideListGivenPanel()
    {
        if (listGivenPanel != null)
        {
            listGivenPanel.SetActive(false);
            Debug.Log("📋 ListGiven Panel kapatıldı");
        }
    }
}

