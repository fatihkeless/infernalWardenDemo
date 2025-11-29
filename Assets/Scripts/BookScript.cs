using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BookScript : MonoBehaviour
{
    [Header("Page GameObjects")]
    [SerializeField] protected GameObject mainText;
    [SerializeField] protected GameObject ashpitText;
    [SerializeField] protected GameObject nushText;
    [SerializeField] protected GameObject valesText;
    [SerializeField] protected GameObject aurumText;
    [SerializeField] protected GameObject tenebrisText;

    [Header("Navigation Buttons")]
    [SerializeField] protected Button previousButton;
    [SerializeField] protected Button nextButton;

    [Header("Jump Buttons (Only active on Main page)")]
    [SerializeField] protected List<Button> jumpButtons = new List<Button>();

    [Header("Settings")]
    [SerializeField] protected float fadeDuration = 0.5f;

    protected List<GameObject> pageList = new List<GameObject>();
    protected int currentPageIndex = 0;
    protected bool isTransitioning = false;

    void Awake()
    {
        // Sayfaları listeye ekle (sıralama)
        pageList.Add(mainText);
        pageList.Add(ashpitText);
        pageList.Add(nushText);
        pageList.Add(valesText);
        pageList.Add(aurumText);
        pageList.Add(tenebrisText);

        // Tüm sayfaları gizle
        foreach (GameObject page in pageList)
        {
            if (page != null)
            {
                CanvasGroup cg = GetOrAddCanvasGroup(page);
                cg.alpha = 0;
                page.SetActive(false);
            }
        }
    }

    void Start()
    {
        // İlk sayfayı göster
        if (pageList.Count > 0 && pageList[0] != null)
        {
            ShowPage(0);
        }

        // Buton eventlerini ayarla
        if (previousButton != null)
            previousButton.onClick.AddListener(PreviousPage);
        
        if (nextButton != null)
            nextButton.onClick.AddListener(NextPage);

        // Jump butonlarını saydam yap
        SetJumpButtonsTransparent();

        UpdateButtonStates();
    }

    void Update()
    {
        // Klavye kısayolları (opsiyonel)
        if (!isTransitioning)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow))
                PreviousPage();
            
            if (Input.GetKeyDown(KeyCode.RightArrow))
                NextPage();
        }
    }

    public void NextPage()
    {
        if (isTransitioning) return;
        
        int nextIndex = (currentPageIndex + 1) % pageList.Count;
        StartCoroutine(TransitionToPage(nextIndex));
    }

    public void PreviousPage()
    {
        if (isTransitioning) return;
        
        int prevIndex = (currentPageIndex - 1 + pageList.Count) % pageList.Count;
        StartCoroutine(TransitionToPage(prevIndex));
    }

    protected IEnumerator TransitionToPage(int newPageIndex)
    {
        isTransitioning = true;

        GameObject currentPage = pageList[currentPageIndex];
        GameObject newPage = pageList[newPageIndex];

        // Fade out mevcut sayfa
        if (currentPage != null)
        {
            yield return StartCoroutine(FadeOut(currentPage));
            currentPage.SetActive(false);
        }

        // Yeni sayfayı aktif et ve fade in
        currentPageIndex = newPageIndex;
        
        if (newPage != null)
        {
            newPage.SetActive(true);
            yield return StartCoroutine(FadeIn(newPage));
        }

        UpdateButtonStates();
        isTransitioning = false;
    }

    protected void ShowPage(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= pageList.Count) return;

        GameObject page = pageList[pageIndex];
        if (page != null)
        {
            page.SetActive(true);
            CanvasGroup cg = GetOrAddCanvasGroup(page);
            cg.alpha = 1;
        }

        currentPageIndex = pageIndex;
    }

    protected IEnumerator FadeIn(GameObject page)
    {
        CanvasGroup cg = GetOrAddCanvasGroup(page);
        float elapsed = 0;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(0, 1, elapsed / fadeDuration);
            yield return null;
        }

        cg.alpha = 1;
    }

    protected IEnumerator FadeOut(GameObject page)
    {
        CanvasGroup cg = GetOrAddCanvasGroup(page);
        float elapsed = 0;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(1, 0, elapsed / fadeDuration);
            yield return null;
        }

        cg.alpha = 0;
    }

    protected CanvasGroup GetOrAddCanvasGroup(GameObject obj)
    {
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = obj.AddComponent<CanvasGroup>();
        }
        return cg;
    }

    protected void UpdateButtonStates()
    {
        // Döngüsel navigasyon olduğu için butonlar her zaman aktif
        if (previousButton != null)
            previousButton.interactable = true;

        if (nextButton != null)
            nextButton.interactable = true;

        // Jump butonları sadece Main sayfada (index 0) aktif
        UpdateJumpButtonsState();
    }

    protected void SetJumpButtonsTransparent()
    {
        foreach (Button btn in jumpButtons)
        {
            if (btn != null)
            {
                // Butonun Image componentini saydam yap
                Image btnImage = btn.GetComponent<Image>();
                if (btnImage != null)
                {
                    Color color = btnImage.color;
                    color.a = 0f; // Tamamen saydam
                    btnImage.color = color;
                }
            }
        }
    }

    protected void UpdateJumpButtonsState()
    {
        bool isMainPage = (currentPageIndex == 0);

        foreach (Button btn in jumpButtons)
        {
            if (btn != null)
            {
                btn.interactable = isMainPage;
            }
        }
    }

    // Unity Inspector'dan butonlara atanacak fonksiyonlar
    public void JumpToMain() => JumpToPage(mainText);
    public void JumpToAshpit() => JumpToPage(ashpitText);
    public void JumpToNush() => JumpToPage(nushText);
    public void JumpToVales() => JumpToPage(valesText);
    public void JumpToAurum() => JumpToPage(aurumText);
    public void JumpToTenebris() => JumpToPage(tenebrisText);

    // Belirli bir sayfaya atlama (GameObject referansı ile)
    public void JumpToPage(GameObject targetPage)
    {
        // Sadece Main sayfadayken (index 0) çalışsın
        if (currentPageIndex != 0)
        {
            Debug.Log("Jump butonları sadece ana sayfada çalışır!");
            return;
        }

        if (isTransitioning || targetPage == null) return;

        int targetIndex = pageList.IndexOf(targetPage);
        
        if (targetIndex == -1)
        {
            Debug.LogWarning("Hedef sayfa listede bulunamadı!");
            return;
        }

        if (targetIndex == currentPageIndex)
        {
            Debug.Log("Zaten bu sayfadasınız.");
            return;
        }

        StartCoroutine(TransitionToPage(targetIndex));
    }

    // Index ile atlama (opsiyonel)
    public void JumpToPageByIndex(int pageIndex)
    {
        if (isTransitioning) return;

        if (pageIndex < 0 || pageIndex >= pageList.Count)
        {
            Debug.LogWarning("Geçersiz sayfa indexi!");
            return;
        }

        if (pageIndex == currentPageIndex)
        {
            Debug.Log("Zaten bu sayfadasınız.");
            return;
        }

        StartCoroutine(TransitionToPage(pageIndex));
    }
}