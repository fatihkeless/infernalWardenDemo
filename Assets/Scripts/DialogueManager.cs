using System;
using System.Collections;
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
    private const float DIALOGUE_INTERVAL = 3f; // Her dialog arası 3 saniye bekleme
    
    protected string playerName;
    private int currentDialogueIndex = 0;
    private Coroutine sequentialDialogueCoroutine;
    
    // Event: Tüm dialoglar bittiğinde tetiklenir
    public event Action OnDialoguesCompleted;
    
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
    /// Geriye dönük uyumluluk için korunuyor, yeni kod ShowDialoguesSequentially kullanmalı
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
    /// Entity'nin dialogue'larını 3 saniye aralıklarla sırayla göster (son dialogue hariç)
    /// </summary>
    public void ShowDialoguesSequentially(Text dialogueText, EntityData entity)
    {
        if (dialogueText == null || entity == null || AnimationManager.Instance == null) return;
        
        // Önceki sequential dialogue coroutine'ini durdur
        if (sequentialDialogueCoroutine != null)
        {
            StopCoroutine(sequentialDialogueCoroutine);
        }
        
        // Yeni sequential dialogue coroutine'ini başlat
        sequentialDialogueCoroutine = StartCoroutine(ShowDialoguesSequentiallyCoroutine(dialogueText, entity));
    }
    
    /// <summary>
    /// Dialogue'ları sırayla gösteren coroutine
    /// </summary>
    private IEnumerator ShowDialoguesSequentiallyCoroutine(Text dialogueText, EntityData entity)
    {
        if (entity == null || entity.Dialogue == null || entity.Dialogue.Count == 0)
        {
            string defaultMessage = ReplacePlayerNameTokens($"{GetEntityDisplayName(entity)} stands silently, waiting...");
            ShowDialogue(dialogueText, defaultMessage);
            yield break;
        }
        
        int dialogueCount = entity.Dialogue.Count; // Son dialogue hariç
        
        for (int i = 0; i < dialogueCount; i++)
        {
            string dialogue = ReplacePlayerNameTokens(entity.Dialogue[i]);
            
            // Dialogue'u typewriter efekti ile göster
            ShowDialogue(dialogueText, dialogue);
            
            // Typewriter efektinin bitmesini bekle
            yield return StartCoroutine(WaitForTypewriterToComplete(dialogueText));
            
            // 3 saniye bekle (son dialog değilse)
            if (i < dialogueCount - 1)
            {
                yield return new WaitForSeconds(DIALOGUE_INTERVAL);
            }
        }
        
        sequentialDialogueCoroutine = null;
        
        // Tüm dialoglar bitti, event'i tetikle
        OnDialoguesCompleted?.Invoke();
    }
    
    /// <summary>
    /// Typewriter efektinin bitmesini bekleyen coroutine
    /// </summary>
    private IEnumerator WaitForTypewriterToComplete(Text dialogueText)
    {
        if (AnimationManager.Instance == null || dialogueText == null)
        {
            yield break;
        }
        
        // Typewriter efekti kapalıysa, sadece kısa bir bekleme yap
        if (!AnimationManager.Instance.useTypewriterEffect)
        {
            yield return new WaitForSeconds(0.1f);
            yield break;
        }
        
        // Typewriter coroutine'inin bitmesini bekle
        while (AnimationManager.Instance.IsTypewriterActive(dialogueText))
        {
            yield return null;
        }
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
    
    /// <summary>
    /// Aktif sequential dialogue coroutine'ini durdur
    /// </summary>
    public void StopSequentialDialogues()
    {
        if (sequentialDialogueCoroutine != null)
        {
            StopCoroutine(sequentialDialogueCoroutine);
            sequentialDialogueCoroutine = null;
        }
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

