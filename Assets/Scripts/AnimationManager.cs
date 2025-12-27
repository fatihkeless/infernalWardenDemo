using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tüm UI animasyonlarını yöneten manager
/// Single Responsibility Principle: Sadece animasyon işlemlerini yönetir
/// </summary>
public class AnimationManager : MonoBehaviour
{
    public static AnimationManager Instance { get; private set; }
    
    #region Animation Settings
    [Header("Dialogue Animation Settings")]
    [SerializeField] [Range(0.001f, 0.3f)] protected internal float dialogueTypewriterSpeed = 0.1f;
    [SerializeField] protected internal bool useTypewriterEffect = true;
    [SerializeField] protected internal bool useFadeInEffect = true;
    [SerializeField] [Range(0.05f, 0.5f)] protected internal float wordFadeDuration = 0.2f;
    
    [Header("Button Animation Settings")]
    [SerializeField] [Range(0.1f, 1f)] protected internal float buttonFadeDuration = 0.3f;
    [SerializeField] protected internal bool useButtonFadeEffect = true;
    
    [Header("Chaos Fill Animation")]
    [SerializeField] protected internal float chaosFillAnimationDuration = 0.75f;
    #endregion
    
    #region Private Fields
    protected internal Dictionary<Text, Coroutine> activeTypewriterCoroutines = new Dictionary<Text, Coroutine>();
    protected internal Dictionary<CanvasGroup, Coroutine> activeButtonFadeCoroutines = new Dictionary<CanvasGroup, Coroutine>();
    protected internal Coroutine chaosFillRoutine;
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
        }
    }
    
    #region Typewriter Animation
    /// <summary>
    /// Text'i typewriter efekti ile göster
    /// </summary>
    public void ShowTextWithTypewriter(Text targetText, string fullText)
    {
        if (targetText == null) return;
        
        // Önceki typewriter coroutine'ini durdur
        if (activeTypewriterCoroutines.ContainsKey(targetText) && activeTypewriterCoroutines[targetText] != null)
        {
            StopCoroutine(activeTypewriterCoroutines[targetText]);
            activeTypewriterCoroutines.Remove(targetText);
        }
        
        // Typewriter efekti kapalıysa direkt göster
        if (!useTypewriterEffect)
        {
            targetText.text = fullText;
            return;
        }
        
        // Yeni typewriter coroutine'ini başlat
        Coroutine newCoroutine = StartCoroutine(TypewriterEffect(targetText, fullText));
        activeTypewriterCoroutines[targetText] = newCoroutine;
    }
    
    /// <summary>
    /// Typewriter efekti coroutine
    /// </summary>
    private IEnumerator TypewriterEffect(Text targetText, string fullText)
    {
        if (targetText == null || string.IsNullOrEmpty(fullText))
        {
            if (targetText != null && activeTypewriterCoroutines.ContainsKey(targetText))
            {
                activeTypewriterCoroutines.Remove(targetText);
            }
            yield break;
        }
        
        targetText.text = "";
        targetText.supportRichText = true;
        
        string[] words = fullText.Split(' ');
        string displayedText = "";
        
        for (int i = 0; i < words.Length; i++)
        {
            string word = words[i];
            
            if (useFadeInEffect)
            {
                float elapsed = 0f;
                
                while (elapsed < wordFadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / wordFadeDuration);
                    
                    byte alpha = (byte)(255 * t);
                    string alphaHex = alpha.ToString("X2");
                    
                    Color textColor = targetText.color;
                    string colorHex = ColorUtility.ToHtmlStringRGB(textColor);
                    
                    string currentWord = $"<color=#{colorHex}{alphaHex}>{word}</color>";
                    targetText.text = displayedText + (i > 0 ? " " : "") + currentWord;
                    
                    yield return null;
                }
                
                displayedText += (i > 0 ? " " : "") + word;
                targetText.text = displayedText;
                
                if (dialogueTypewriterSpeed > wordFadeDuration)
                {
                    yield return new WaitForSeconds(dialogueTypewriterSpeed - wordFadeDuration);
                }
            }
            else
            {
                displayedText += (i > 0 ? " " : "") + word;
                targetText.text = displayedText;
                yield return new WaitForSeconds(dialogueTypewriterSpeed);
            }
        }
        
        if (activeTypewriterCoroutines.ContainsKey(targetText))
        {
            activeTypewriterCoroutines.Remove(targetText);
        }
    }
    
    /// <summary>
    /// Tüm aktif typewriter animasyonlarını durdur
    /// </summary>
    public void StopAllTypewriterEffects()
    {
        foreach (var kvp in activeTypewriterCoroutines)
        {
            if (kvp.Value != null)
            {
                StopCoroutine(kvp.Value);
            }
        }
        activeTypewriterCoroutines.Clear();
    }
    
    /// <summary>
    /// Belirli bir Text için typewriter efektinin devam edip etmediğini kontrol et
    /// </summary>
    public bool IsTypewriterActive(Text targetText)
    {
        if (targetText == null) return false;
        return activeTypewriterCoroutines.ContainsKey(targetText);
    }
    #endregion
    
    #region Button Fade Animation
    /// <summary>
    /// Button'u fade-in efekti ile göster
    /// </summary>
    public void FadeInButton(GameObject buttonObj)
    {
        if (buttonObj == null) return;
        
        buttonObj.SetActive(true);
        
        if (!useButtonFadeEffect) return;
        
        CanvasGroup canvasGroup = buttonObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = buttonObj.AddComponent<CanvasGroup>();
        }
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup) && activeButtonFadeCoroutines[canvasGroup] != null)
        {
            StopCoroutine(activeButtonFadeCoroutines[canvasGroup]);
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
        
        Coroutine fadeCoroutine = StartCoroutine(FadeInCanvasGroup(canvasGroup));
        activeButtonFadeCoroutines[canvasGroup] = fadeCoroutine;
    }
    
    /// <summary>
    /// Button'u fade-out efekti ile gizle
    /// </summary>
    public void FadeOutButton(GameObject buttonObj)
    {
        if (buttonObj == null) return;
        
        CanvasGroup canvasGroup = buttonObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            buttonObj.SetActive(false);
            return;
        }
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup) && activeButtonFadeCoroutines[canvasGroup] != null)
        {
            StopCoroutine(activeButtonFadeCoroutines[canvasGroup]);
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
        
        Coroutine fadeCoroutine = StartCoroutine(FadeOutCanvasGroup(canvasGroup, buttonObj));
        activeButtonFadeCoroutines[canvasGroup] = fadeCoroutine;
    }
    
    private IEnumerator FadeInCanvasGroup(CanvasGroup canvasGroup)
    {
        if (canvasGroup == null) yield break;
        
        canvasGroup.alpha = 0f;
        float elapsed = 0f;
        
        while (elapsed < buttonFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / buttonFadeDuration);
            canvasGroup.alpha = t;
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup))
        {
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
    }
    
    private IEnumerator FadeOutCanvasGroup(CanvasGroup canvasGroup, GameObject targetObj)
    {
        if (canvasGroup == null)
        {
            if (targetObj != null)
            {
                targetObj.SetActive(false);
            }
            yield break;
        }
        
        float elapsed = 0f;
        float startAlpha = canvasGroup.alpha;
        
        while (elapsed < buttonFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / buttonFadeDuration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }
        
        canvasGroup.alpha = 0f;
        
        if (targetObj != null)
        {
            targetObj.SetActive(false);
        }
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup))
        {
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
    }
    #endregion
    
    #region Chaos Fill Animation
    /// <summary>
    /// Chaos fill image'i animasyonlu olarak güncelle
    /// </summary>
    public void AnimateChaosFill(Image chaosFillImage, float targetFill)
    {
        if (chaosFillImage == null) return;
        
        if (chaosFillRoutine != null)
        {
            StopCoroutine(chaosFillRoutine);
        }
        
        chaosFillRoutine = StartCoroutine(AnimateChaosFillCoroutine(chaosFillImage, targetFill));
    }
    
    private IEnumerator AnimateChaosFillCoroutine(Image chaosFillImage, float targetFill)
    {
        if (chaosFillImage == null) yield break;
        
        float startFill = chaosFillImage.fillAmount;
        float duration = Mathf.Max(0.01f, chaosFillAnimationDuration);
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            chaosFillImage.fillAmount = Mathf.Lerp(startFill, targetFill, t);
            yield return null;
        }
        
        chaosFillImage.fillAmount = targetFill;
        chaosFillRoutine = null;
    }
    #endregion
    
    #region Entity Fade Animation
    /// <summary>
    /// GameObject'i fade-in efekti ile göster (entity image'lar için)
    /// </summary>
    public void FadeInObject(GameObject targetObj, float duration = 0.5f)
    {
        if (targetObj == null) return;
        
        targetObj.SetActive(true);
        
        CanvasGroup canvasGroup = targetObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = targetObj.AddComponent<CanvasGroup>();
        }
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup) && activeButtonFadeCoroutines[canvasGroup] != null)
        {
            StopCoroutine(activeButtonFadeCoroutines[canvasGroup]);
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
        
        Coroutine fadeCoroutine = StartCoroutine(FadeInObjectCoroutine(canvasGroup, duration));
        activeButtonFadeCoroutines[canvasGroup] = fadeCoroutine;
    }
    
    /// <summary>
    /// GameObject'i fade-out efekti ile gizle (entity image'lar için)
    /// </summary>
    public void FadeOutObject(GameObject targetObj, float duration = 0.5f, System.Action onComplete = null)
    {
        if (targetObj == null) return;
        
        CanvasGroup canvasGroup = targetObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            targetObj.SetActive(false);
            onComplete?.Invoke();
            return;
        }
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup) && activeButtonFadeCoroutines[canvasGroup] != null)
        {
            StopCoroutine(activeButtonFadeCoroutines[canvasGroup]);
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
        
        Coroutine fadeCoroutine = StartCoroutine(FadeOutObjectCoroutine(canvasGroup, targetObj, duration, onComplete));
        activeButtonFadeCoroutines[canvasGroup] = fadeCoroutine;
    }
    
    private IEnumerator FadeInObjectCoroutine(CanvasGroup canvasGroup, float duration)
    {
        if (canvasGroup == null) yield break;
        
        canvasGroup.alpha = 0f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = t;
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup))
        {
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
    }
    
    private IEnumerator FadeOutObjectCoroutine(CanvasGroup canvasGroup, GameObject targetObj, float duration, System.Action onComplete)
    {
        if (canvasGroup == null)
        {
            if (targetObj != null)
            {
                targetObj.SetActive(false);
            }
            onComplete?.Invoke();
            yield break;
        }
        
        float elapsed = 0f;
        float startAlpha = canvasGroup.alpha;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }
        
        canvasGroup.alpha = 0f;
        
        if (targetObj != null)
        {
            targetObj.SetActive(false);
        }
        
        if (activeButtonFadeCoroutines.ContainsKey(canvasGroup))
        {
            activeButtonFadeCoroutines.Remove(canvasGroup);
        }
        
        onComplete?.Invoke();
    }
    #endregion
}

