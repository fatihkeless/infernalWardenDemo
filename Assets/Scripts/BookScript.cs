using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BookScript : MonoBehaviour
{
    [Header("Page GameObjects")]
    [SerializeField] protected List<GameObject> staticPages = new List<GameObject>(); // Sabit sayfalar (mainText, ashpitText, vb.)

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
    
    // Dinamik olarak eklenen sayfalar (ListGiven eventlerinden gelenler)
    // Not: SerializeField sadece Inspector'da gösterir, runtime'da serialize edilmez
    [SerializeField]  protected List<GameObject> dynamicPages = new List<GameObject>();

    void Awake()
    {
        InitializePages();
    }
    
    /// <summary>
    /// Sayfaları başlat - sabit sayfaları ekle
    /// </summary>
    private void InitializePages()
    {
        // Önce pageList'i temizle
        pageList.Clear();
        
        // Null olan dinamik sayfaları temizle
        for (int i = dynamicPages.Count - 1; i >= 0; i--)
        {
            if (dynamicPages[i] == null)
            {
                dynamicPages.RemoveAt(i);
            }
        }
        
        // Sabit sayfaları listeye ekle (sıralama korunur)
        foreach (GameObject page in staticPages)
        {
            if (page != null)
            {
                pageList.Add(page);
            }
        }
        
        // Mevcut dinamik sayfaları da listeye ekle (eğer varsa ve null değilse)
        foreach (GameObject dynamicPage in dynamicPages)
        {
            if (dynamicPage != null && !pageList.Contains(dynamicPage))
            {
                pageList.Add(dynamicPage);
            }
        }

        // Tüm sayfaları gizle ve hazırla
        foreach (GameObject page in pageList)
        {
            if (page != null)
            {
                CanvasGroup cg = GetOrAddCanvasGroup(page);
                cg.alpha = 0;
                page.SetActive(false);
            }
        }
        
        Debug.Log($"📖 BookScript başlatıldı. Sabit sayfa sayısı: {staticPages.Count}, Dinamik sayfa sayısı: {dynamicPages.Count}, Toplam: {pageList.Count}");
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
        
        // Kaydedilmiş sayfaları kontrol et ve ekle
        CheckAndAddSavedPages();
    }
    
    /// <summary>
    /// BookScript açıldığında (OnEnable) veya başladığında çağrılır
    /// </summary>
    void OnEnable()
    {
        // Kaydedilmiş sayfaları kontrol et ve ekle
        CheckAndAddSavedPages();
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
    // Not: Bu fonksiyonlar artık index bazlı çalışıyor
    public void JumpToMain() => JumpToPageByIndex(0); // İlk sayfa
    public void JumpToAshpit() => JumpToStaticPage(1); // İkinci sayfa (ashpitText yerine)
    public void JumpToNush() => JumpToStaticPage(2); // Üçüncü sayfa
    public void JumpToVales() => JumpToStaticPage(3); // Dördüncü sayfa
    public void JumpToAurum() => JumpToStaticPage(4); // Beşinci sayfa
    public void JumpToTenebris() => JumpToStaticPage(5); // Altıncı sayfa
    
    /// <summary>
    /// Sabit sayfalara index ile atlama (güvenli)
    /// </summary>
    private void JumpToStaticPage(int staticPageIndex)
    {
        if (staticPageIndex >= 0 && staticPageIndex < staticPages.Count)
        {
            JumpToPage(staticPages[staticPageIndex]);
        }
        else
        {
            Debug.LogWarning($"⚠️ Geçersiz sabit sayfa indexi: {staticPageIndex}");
        }
    }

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

    /// <summary>
    /// Dinamik olarak yeni bir sayfa ekle (ListGiven eventlerinden gelenler için)
    /// Dinamik sayfalar her zaman en sona (en son index) eklenir
    /// GameObject Instantiate edilerek spawn edilir
    /// </summary>
    public void AddDynamicPage(GameObject pagePrefab)
    {
        if (pagePrefab == null)
        {
            Debug.LogWarning("⚠️ Eklenmek istenen sayfa prefab'i null!");
            return;
        }

        // Bu prefab'tan zaten bir sayfa spawn edilmiş mi kontrol et (isim bazlı)
        string pageName = pagePrefab.name;
        foreach (var existingPage in dynamicPages)
        {
            if (existingPage != null)
            {
                // Hem orijinal isim hem de (Clone) eklenmiş halini kontrol et
                string existingName = existingPage.name;
                if (existingName == pageName || existingName == pageName + "(Clone)" || existingName.Replace("(Clone)", "") == pageName)
                {
                    Debug.LogWarning($"⚠️ Bu sayfa zaten kitapta mevcut: {pageName} (Mevcut: {existingName})");
                    return;
                }
            }
        }

        Debug.Log($"📖 Sayfa prefab spawn ediliyor: {pageName}");

        // Prefab'tan yeni GameObject instantiate et (spawn)
        GameObject newPage = Instantiate(pagePrefab);
        
        // Parent'ı ayarla (aynı parent'ta olsun, eğer varsa)
        if (staticPages.Count > 0 && staticPages[0] != null)
        {
            Transform parentTransform = staticPages[0].transform.parent;
            if (parentTransform != null)
            {
                newPage.transform.SetParent(parentTransform, false);
                Debug.Log($"📖 Sayfa parent'a eklendi: {parentTransform.name}");
            }
        }
        
        // İsmi ayarla (Clone eklenmemesi için)
        newPage.name = pageName;

        // CanvasGroup ekle ve başlangıç durumunu ayarla
        CanvasGroup cg = GetOrAddCanvasGroup(newPage);
        cg.alpha = 0;
        newPage.SetActive(false); // Başlangıçta gizli

        // Dinamik sayfaları her zaman en sona ekle (en son index)
        pageList.Add(newPage);
        dynamicPages.Add(newPage);

        int addedIndex = pageList.Count - 1;
        Debug.Log($"✅ Yeni dinamik sayfa spawn edildi ve eklendi: {newPage.name} (Index: {addedIndex}). Toplam sayfa sayısı: {pageList.Count} (Sabit: {staticPages.Count}, Dinamik: {dynamicPages.Count})");
        
        // Debug: Sayfa listesini göster
        Debug.Log($"📋 Sayfa listesi güncellendi. İlk sayfa: {(pageList.Count > 0 ? pageList[0].name : "Yok")}, Son sayfa: {(pageList.Count > 0 ? pageList[pageList.Count - 1].name : "Yok")}");
        
        // Sayfa başarıyla eklendiğini doğrula
        if (!pageList.Contains(newPage))
        {
            Debug.LogError($"❌ HATA: Sayfa pageList'e eklenemedi! {newPage.name}");
        }
        if (!dynamicPages.Contains(newPage))
        {
            Debug.LogError($"❌ HATA: Sayfa dynamicPages'e eklenemedi! {newPage.name}");
        }
    }
    
    /// <summary>
    /// PageList'i dinamik sayfalarla güncelle (oyun yüklendiğinde kullanılır)
    /// </summary>
    public void RefreshPageList()
    {
        // Static sayfaları koru, sadece dynamic sayfaları kontrol et
        // Mevcut pageList'te olmayan dinamik sayfaları ekle
        foreach (GameObject dynamicPage in dynamicPages)
        {
            if (dynamicPage != null && !pageList.Contains(dynamicPage))
            {
                pageList.Add(dynamicPage);
                Debug.Log($"📖 Sayfa listesi yenilendi: {dynamicPage.name} eklendi");
            }
        }
        
        // Null olan sayfaları temizle
        pageList.RemoveAll(page => page == null);
        dynamicPages.RemoveAll(page => page == null);
        
        Debug.Log($"📖 PageList yenilendi. Toplam sayfa sayısı: {pageList.Count} (Sabit: {staticPages.Count}, Dinamik: {dynamicPages.Count})");
    }
    
    /// <summary>
    /// Kaydedilmiş ListGiven eventlerini kontrol et ve eksik sayfaları ekle
    /// BookScript her açıldığında çağrılır
    /// </summary>
    private void CheckAndAddSavedPages()
    {
        // GameManager'ı bul
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("⚠️ GameManager bulunamadı! Sayfa kontrolü atlandı.");
            return;
        }
        
        // DayManager'a erişim için GameManager üzerinden
        DayManager dayManager = DayManager.Instance;
        if (dayManager == null)
        {
            Debug.LogWarning("⚠️ DayManager bulunamadı! Sayfa kontrolü atlandı.");
            return;
        }
        
        var gameState = dayManager.GetGameState();
        if (gameState == null || gameState.acceptedListEvents == null || gameState.acceptedListEvents.Count == 0)
        {
            Debug.Log("📖 Kabul edilmiş ListGiven event yok, sayfa kontrolü atlandı.");
            return;
        }
        
        Debug.Log($"📖 BookScript açıldı. {gameState.acceptedListEvents.Count} kabul edilmiş ListGiven event kontrol ediliyor...");
        
        // Güncel eventleri al
        var currentEvents = dayManager.CurrentDailyEvents;
        
        int addedCount = 0;
        
        foreach (var acceptedEvent in gameState.acceptedListEvents)
        {
            if (string.IsNullOrEmpty(acceptedEvent.bookPageName))
            {
                continue;
            }
            
            // Bu sayfa zaten eklenmiş mi kontrol et
            bool alreadyAdded = false;
            string targetPageName = acceptedEvent.bookPageName;
            
            foreach (var dynamicPage in dynamicPages)
            {
                if (dynamicPage != null)
                {
                    string pageName = dynamicPage.name;
                    if (pageName == targetPageName || 
                        pageName == targetPageName + "(Clone)" || 
                        pageName.Replace("(Clone)", "") == targetPageName)
                    {
                        alreadyAdded = true;
                        break;
                    }
                }
            }
            
            if (alreadyAdded)
            {
                continue; // Zaten eklenmiş, atla
            }
            
            // Matching event'i bul
            DailyEvent matchingEvent = null;
            
            // Önce güncel eventlerde ara
            if (currentEvents != null)
            {
                foreach (var dailyEvent in currentEvents)
                {
                    if (dailyEvent.eventResult == acceptedEvent.eventResult && dailyEvent.bookPage != null)
                    {
                        matchingEvent = dailyEvent;
                        break;
                    }
                }
            }
            
            // Bulunamadıysa tüm routine'lerde ara
            if (matchingEvent == null)
            {
                for (int day = 1; day <= 10; day++)
                {
                    var routine = dayManager.GetRoutineForDay(day);
                    if (routine != null && routine.Events != null)
                    {
                        foreach (var evt in routine.Events)
                        {
                            if (evt.eventResult == acceptedEvent.eventResult && evt.bookPage != null)
                            {
                                matchingEvent = evt;
                                break;
                            }
                        }
                    }
                    if (matchingEvent != null) break;
                }
            }
            
            // Eşleşen event bulunduysa sayfayı ekle
            if (matchingEvent != null && matchingEvent.bookPage != null)
            {
                Debug.Log($"📖 Kaydedilmiş sayfa bulundu ve ekleniyor: {matchingEvent.bookPage.name} (Event: {acceptedEvent.eventResult})");
               
                addedCount++;
            }
            else
            {
                Debug.LogWarning($"⚠️ Matching event bulunamadı: {acceptedEvent.eventResult} (bookPageName: {acceptedEvent.bookPageName})");
            }
        }
        
        if (addedCount > 0)
        {
            RefreshPageList();
            Debug.Log($"✅ BookScript açıldığında {addedCount} sayfa eklendi. Toplam dinamik sayfa: {staticPages.Count}");
        }
        else
        {
            Debug.Log("📖 Tüm kaydedilmiş sayfalar zaten mevcut.");
        }
    }

    /// <summary>
    /// Dinamik olarak eklenen tüm sayfaları al
    /// </summary>
    public List<GameObject> GetDynamicPages()
    {
        return new List<GameObject>(dynamicPages);
    }

    public List<GameObject> GetStaticPages()
    {
        return new List<GameObject>(staticPages);
    }

    /// <summary>
    /// Prefab'tan bir sayfayı statik sayfalara ekle ve pageList içinde uygun yere yerleştir.
    /// Eğer sayfa zaten varsa, mevcut index'i döner.
    /// Dönen değer pageList içindeki index'tir (JumpToPageByIndex ile kullanılabilir).
    /// </summary>
    public int AddStaticPage(GameObject pagePrefab)
    {
        if (pagePrefab == null)
        {
            Debug.LogWarning("⚠️ AddStaticPage: pagePrefab null");
            return -1;
        }

        string pageName = pagePrefab.name;

        // Eğer zaten staticPages içinde varsa, pageList index'ini döndür
        for (int i = 0; i < staticPages.Count; i++)
        {
            var sp = staticPages[i];
            if (sp == null) continue;
            string existing = sp.name.Replace("(Clone)", "");
            if (existing == pageName)
            {
                int existingIndex = pageList.IndexOf(sp);
                if (existingIndex >= 0) return existingIndex;
            }
        }

        // Eğer dinamik sayfalar içinde varsa, statik olarak da ekle (clone edilecek if desired)
        foreach (var dp in dynamicPages)
        {
            if (dp == null) continue;
            string existing = dp.name.Replace("(Clone)", "");
            if (existing == pageName)
            {
                // dp zaten pageList'te olabilir; ek olarak staticPages'e referans ekle
                staticPages.Add(dp);
                int idx = pageList.IndexOf(dp);
                if (idx == -1)
                {
                    pageList.Insert(staticPages.Count - 1, dp);
                    idx = pageList.IndexOf(dp);
                }
                Debug.Log($"📖 AddStaticPage: mevcut dinamik sayfa staticPages'e eklendi: {pageName} -> pageList index {idx}");
                return idx;
            }
        }

        // Yeni instance oluştur
        GameObject newPage = Instantiate(pagePrefab);
        if (staticPages.Count > 0 && staticPages[0] != null)
        {
            Transform parentTransform = staticPages[0].transform.parent;
            if (parentTransform != null)
            {
                newPage.transform.SetParent(parentTransform, false);
            }
        }
        newPage.name = pageName;

        CanvasGroup cg = GetOrAddCanvasGroup(newPage);
        cg.alpha = 0;
        newPage.SetActive(false);

        // Static pages listesine ekle
        staticPages.Add(newPage);

        // pageList içinde statiklerin sonuna insert et
        int insertIndex = staticPages.Count - 1; // 0-based
        if (pageList == null) pageList = new List<GameObject>();
        if (insertIndex >= 0 && insertIndex <= pageList.Count)
        {
            pageList.Insert(insertIndex, newPage);
        }
        else
        {
            pageList.Add(newPage);
            insertIndex = pageList.Count - 1;
        }

        Debug.Log($"✅ AddStaticPage: Yeni statik sayfa eklendi: {pageName} (pageList index: {insertIndex})");
        return insertIndex;
    }

    /// <summary>
    /// StaticPages içindeki index'e göre kitapta atla (pageList index'e dönüştürülür)
    /// </summary>
    public void JumpToStaticPageIndex(int staticPageIndex)
    {
        if (staticPageIndex < 0 || staticPageIndex >= staticPages.Count)
        {
            Debug.LogWarning($"⚠️ JumpToStaticPageIndex: Geçersiz staticPageIndex: {staticPageIndex}");
            return;
        }

        var target = staticPages[staticPageIndex];
        if (target == null)
        {
            Debug.LogWarning($"⚠️ JumpToStaticPageIndex: hedef statik sayfa null: index {staticPageIndex}");
            return;
        }

        // pageList index'ini bul ve JumpToPageByIndex kullan
        int pageIndex = pageList.IndexOf(target);
        if (pageIndex == -1)
        {
            Debug.LogWarning($"⚠️ JumpToStaticPageIndex: hedef pageList'te bulunamadı: {target.name}");
            return;
        }

        JumpToPageByIndex(pageIndex);
    }

    /// <summary>
    /// Kitabı aç ve hedef dinamik sayfaya atla (Transition ile)
    /// Bu method JumpToPage kısıtlamasını atlar ve güvenli bir şekilde geçiş yapar.
    /// </summary>
    public void OpenAndJumpToPage(GameObject targetPage)
    {
        if (targetPage == null)
        {
            Debug.LogWarning("⚠️ OpenAndJumpToPage: targetPage null");
            return;
        }

        RefreshPageList();

        int targetIndex = pageList.IndexOf(targetPage);
        

        gameObject.SetActive(true);

        if (isTransitioning)
        {
            Debug.Log("ℹ️ OpenAndJumpToPage: transition devam ediyor, atlama bekleniyor...");
        }

        StartCoroutine(TransitionToPage(targetIndex));
    }

    /// <summary>
    /// Belirli bir dinamik sayfayı kaldır (opsiyonel - şimdilik kullanılmayacak)
    /// </summary>
    public bool RemoveDynamicPage(GameObject pageToRemove)
    {
        if (pageToRemove == null || !dynamicPages.Contains(pageToRemove))
        {
            return false;
        }

        // Eğer o anda bu sayfadaysak, önce başka bir sayfaya geç
        int indexToRemove = pageList.IndexOf(pageToRemove);
        if (indexToRemove == currentPageIndex && pageList.Count > 1)
        {
            int newIndex = indexToRemove > 0 ? indexToRemove - 1 : 0;
            StartCoroutine(TransitionToPage(newIndex));
        }

        pageList.Remove(pageToRemove);
        dynamicPages.Remove(pageToRemove);

        Debug.Log($"🗑️ Sayfa kaldırıldı: {pageToRemove.name}");
        return true;
    }
}