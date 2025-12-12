using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dialogue sistemi yönetimi
/// Single Responsibility Principle: Sadece dialogue gösterimi ve yönetimi
/// </summary>
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }
    
    private const string PLAYER_NAME_PREF_KEY = "PLAYER_NAME";
    protected const float FINAL_DIALOGUE_DURATION = 5F;
    
    protected string playerName;
    private int currentDialogueIndex = 0;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            playerName = PlayerPrefs.GetString(PLAYER_NAME_PREF_KEY);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    #region Dialogue Display
    /// <summary>
    /// Entity'nin dialogue'larını birleştirip göster (son dialogue hariç)
    /// </summary>
    public string GetCombinedDialogues(EntityData entity)
    {
        if (entity == null || entity.Dialogue == null || entity.Dialogue.Count == 0)
        {
            return ReplacePlayerNameTokens($"{GetEntityDisplayName(entity)} stands silently, waiting...");
        }
        
        string allDialogues = "";
        int dialogueCount = entity.Dialogue.Count; // Son dialogue hariç
        
        for (int i = 0; i < dialogueCount; i++)
        {
            allDialogues += entity.Dialogue[i];
            
            if (i < dialogueCount)
            {
                allDialogues += "\n";
            }
        }
        
        return ReplacePlayerNameTokens(allDialogues);
    }
    
    /// <summary>
    /// Son dialogue'u al
    /// </summary>
    public string GetFinalDialogue(EntityData entity, bool isAccepted)
    {
        if (entity == null)
        {
            return "";
        }
        
        string finalLine;
        if (isAccepted)
        {
            if (entity.PlacedSuccess == null)
            {
                return "";
            }
            finalLine = entity.PlacedSuccess;
        }
        else
        {
            if (entity.NotPlaced == null)
            {
                return "";
            }
            finalLine = entity.NotPlaced;
        }
        
        return ReplacePlayerNameTokens(finalLine);
    }
    
    /// <summary>
    /// Dialogue'u AnimationManager ile göster
    /// </summary>
    public void ShowDialogue(Text dialogueText, string text)
    {
        if (dialogueText == null || AnimationManager.Instance == null) return;
        
        AnimationManager.Instance.ShowTextWithTypewriter(dialogueText, text);
    }
    
    /// <summary>
    /// Dialogue index'ini sıfırla
    /// </summary>
    public void ResetDialogueIndex()
    {
        currentDialogueIndex = 0;
    }
    #endregion
    
    #region Token Replacement
    /// <summary>
    /// Player name token'larını değiştir
    /// </summary>
    protected string ReplacePlayerNameTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }
        
        return text.Replace("[PlayerName]", playerName);
    }
    #endregion
    
    #region Helper Methods
    /// <summary>
    /// Entity display name'i al
    /// </summary>
    private string GetEntityDisplayName(EntityData entity)
    {
        if (entity == null) return "Unknown";
        
        string rawName = entity.Name != EntityName.Null
            ? entity.Name.ToString()
            : ((EntityName)entity.ID).ToString();
        
        return NormalizeEntityName(rawName);
    }
    
    /// <summary>
    /// Entity name'i normalize et
    /// </summary>
    private string NormalizeEntityName(string rawName)
    {
        if (string.IsNullOrEmpty(rawName))
        {
            return rawName;
        }
        
        return rawName.Replace("_", "'");
    }
    #endregion
}

