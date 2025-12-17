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
    
    // Scroll view referansı
    private ScrollRect dialogueScrollRect;
    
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
    
    /// <summary>
    /// Scroll view referansını ayarla
    /// </summary>
    public void SetScrollRect(ScrollRect scrollRect)
    {
        dialogueScrollRect = scrollRect;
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
        int dialogueCount = entity.Dialogue.Count;
        
        for (int i = 0; i < dialogueCount; i++)
        {
            allDialogues += entity.Dialogue[i];
            
            if (i < dialogueCount - 1)
            {
                allDialogues += "\n";
            }
        }
        
        return ReplacePlayerNameTokens(allDialogues);
    }
    
    /// <summary>
    /// Entity'nin dialogue'larını 3 saniye aralıklarla sırayla göster (son dialogue hariç)
    /// Dialoglar birikimli olarak gösterilir (öncekiler silinmez)
    /// </summary>
    public void ShowDialoguesSequentially(Text dialogueText, EntityData entity)
    {
        if (dialogueText == null || entity == null || AnimationManager.Instance == null) return;
        
        // Önceki sequential dialogue coroutine'ini durdur
        if (sequentialDialogueCoroutine != null)
        {
            StopCoroutine(sequentialDialogueCoroutine);
        }
        
        // Text'i temizle
        dialogueText.text = "";
        
        // Yeni sequential dialogue coroutine'ini başlat
        sequentialDialogueCoroutine = StartCoroutine(ShowDialoguesSequentiallyCoroutine(dialogueText, entity));
    }
    
    /// <summary>
    /// Dialogue'ları sırayla gösteren coroutine (birikimli)
    /// </summary>
    private IEnumerator ShowDialoguesSequentiallyCoroutine(Text dialogueText, EntityData entity)
    {
        if (entity == null || entity.Dialogue == null || entity.Dialogue.Count == 0)
        {
            string defaultMessage = ReplacePlayerNameTokens($"{GetEntityDisplayName(entity)} stands silently, waiting...");
            ShowDialogue(dialogueText, defaultMessage);
            yield break;
        }
        
        int dialogueCount = entity.Dialogue.Count;
        string accumulatedText = ""; // Birikimli text
        
        for (int i = 0; i < dialogueCount; i++)
        {
            string dialogue = ReplacePlayerNameTokens(entity.Dialogue[i]);
            
            // Önceki dialogları koru, yeni dialogue'u ekle
           
            
            // Şu ana kadarki tüm dialogları göster
            string currentFullText = accumulatedText + dialogue;
            
            // Dialogue'u typewriter efekti ile göster
            ShowDialogueCumulative(dialogueText, accumulatedText, dialogue);
            
            // Birikimli text'i güncelle
            accumulatedText = currentFullText;
            
            // Typewriter efektinin bitmesini bekle
            yield return StartCoroutine(WaitForTypewriterToComplete(dialogueText));
            
            // Scroll'u en alta kaydır
            ScrollToBottom();
            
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
    /// Birikimli dialogue gösterimi - önceki dialogları koruyarak yenisini ekle
    /// </summary>
    private void ShowDialogueCumulative(Text dialogueText, string previousText, string newDialogue)
    {
        if (dialogueText == null || AnimationManager.Instance == null) return;
        
        // Typewriter efekti kapalıysa direkt göster
        if (!AnimationManager.Instance.useTypewriterEffect)
        {
            dialogueText.text = previousText + (string.IsNullOrEmpty(previousText) ? "" : "\n\n") + newDialogue;
            return;
        }
        
        // Özel birikimli typewriter efekti başlat
        StartCoroutine(CumulativeTypewriterEffect(dialogueText, previousText, newDialogue));
    }
    
    /// <summary>
    /// Birikimli typewriter efekti - sadece yeni dialogue'u animate eder
    /// </summary>
    private IEnumerator CumulativeTypewriterEffect(Text dialogueText, string previousText, string newDialogue)
    {
        if (dialogueText == null || string.IsNullOrEmpty(newDialogue))
        {
            yield break;
        }
        
        dialogueText.supportRichText = true;
        
        // Önceki metni ayarla
        string separator = string.IsNullOrEmpty(previousText) ? "" : "\n";
        
        string[] words = newDialogue.Split(' ');
        string displayedNewText = "";
        
        for (int i = 0; i < words.Length; i++)
        {
            string word = words[i];
            
            if (AnimationManager.Instance.useFadeInEffect)
            {
                float elapsed = 0f;
                float fadeDuration = AnimationManager.Instance.wordFadeDuration;
                
                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / fadeDuration);
                    
                    byte alpha = (byte)(255 * t);
                    string alphaHex = alpha.ToString("X2");
                    
                    Color textColor = dialogueText.color;
                    string colorHex = ColorUtility.ToHtmlStringRGB(textColor);
                    
                    string currentWord = $"<color=#{colorHex}{alphaHex}>{word}</color>";
                    dialogueText.text = previousText + separator + displayedNewText + (i > 0 ? " " : "") + currentWord;
                    
                    // Her frame'de scroll'u güncelle
                    ScrollToBottom();
                    
                    yield return null;
                }
                
                displayedNewText += (i > 0 ? " " : "") + word;
                dialogueText.text = previousText + separator + displayedNewText;
                
                float typewriterSpeed = AnimationManager.Instance.dialogueTypewriterSpeed;
                if (typewriterSpeed > fadeDuration)
                {
                    yield return new WaitForSeconds(typewriterSpeed - fadeDuration);
                }
            }
            else
            {
                displayedNewText += (i > 0 ? " " : "") + word;
                dialogueText.text = previousText + separator + displayedNewText;
                
                // Scroll'u güncelle
                ScrollToBottom();
                
                yield return new WaitForSeconds(AnimationManager.Instance.dialogueTypewriterSpeed);
            }
        }
    }
    
    /// <summary>
    /// Scroll view'i en alta kaydır
    /// </summary>
    private void ScrollToBottom()
    {
        if (dialogueScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            dialogueScrollRect.verticalNormalizedPosition = 0f;
        }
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
        // Not: Birikimli typewriter için ekstra kontrol
        yield return new WaitForSeconds(0.5f); // Minimum bekleme süresi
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
    /// Dialogue'u AnimationManager ile göster (eski method - geriye dönük uyumluluk)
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