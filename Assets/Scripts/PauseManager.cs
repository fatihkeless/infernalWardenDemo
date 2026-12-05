using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.IO;
using System;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }
    
    [Header("UI Buttons")]
    [SerializeField] protected internal Button resume;
    [SerializeField] protected internal Button newGame;
    [SerializeField] protected internal Button load;
    [SerializeField] protected internal Button credits;
    [SerializeField] protected internal Button options;
    [SerializeField] protected internal Button exit;
    
    [Header("Pause Menu")]
    [SerializeField] protected internal GameObject pauseMenuPanel;
    [SerializeField] protected internal Button continueBtn;
    [SerializeField] protected internal Button optionsBtn;
    [SerializeField] protected internal Button mainMenuBtn;
    [SerializeField] protected internal Button exitBtn;
    
    
    [Header("Panels")]
    [SerializeField] protected internal GameObject creditsPanel;
    [SerializeField] protected internal GameObject optionsPanel;
    [SerializeField] protected internal GameObject loadPanel;
    [SerializeField] protected internal GameObject nameInputPanel;
    [SerializeField] protected internal InputField nameInput;
    [SerializeField] protected internal Button nameConfirmButton;
    [SerializeField] protected internal Button nameCancelButton;
    

    
    [Header("New Game Confirmation Panel")]
    [SerializeField] protected internal GameObject newGameConfirmationPanel;
    [SerializeField] protected internal Button newGameYesButton;
    [SerializeField] protected internal Button newGameNoButton;
    
    [Header("Game Over Panel")]
    [SerializeField] protected internal GameObject gameOverPanel;
    [SerializeField] protected internal Button gameOverMainMenuButton;
    [SerializeField] protected internal Button gameOverExitMenuButton;
    
    [Header("Load Panel UI")]
    [SerializeField] protected internal Button loadPanelCloseButton;
    
    [SerializeField] protected internal List<Button> loadButtons = new List<Button>();
    
    [Header("Options Menu Panel")]

    [SerializeField] protected Button fullScreenButton;
    [SerializeField] protected Button windowModeButton;
    [SerializeField] protected Scrollbar MusicScrollBar;
    [SerializeField] protected Scrollbar SfxScrollBar;

    private bool isUpdatingScrollbars = false;
    
    
    [Header("Scene Names")]
    [SerializeField] protected internal string gameSceneName = "GameScene";
    
    // Save/Load dosya yolları - TEK SAVE SLOT SİSTEMİ
    protected internal const string SAVE_FOLDER = "Saves";
    protected internal const string GAME_STATE_FILE = "GameState.json";
    protected internal const string DUNGEON_DATABASE_FILE = "DungeonDatabase.json";
    protected internal const string ENTITY_POOL_FILE = "EntityPool.json";
    protected internal const string PLAYER_NAME_PREF_KEY = "PLAYER_NAME";
    protected internal const string DEFAULT_PLAYER_NAME = "Warden";
    
    protected internal bool isPaused = false;
    protected internal Action pendingNameConfirmAction;
    
    /// <summary>
    /// Kayıtlı oyun var mı kontrol et
    /// </summary>
    public bool HasSavedGame()
    {
        string saveFolderPath = GetSaveFolderPath();
        string gameStatePath = Path.Combine(saveFolderPath, GAME_STATE_FILE);
        return File.Exists(gameStatePath);
    }
    
    /// <summary>
    /// Button durumlarını güncelle (kayıt varsa/yoksa)
    /// </summary>
    private void RefreshButtonStates()
    {
        bool hasSave = HasSavedGame();
        
        // Resume butonu - Sadece kayıt varsa aktif
        if (resume != null)
        {
            resume.interactable = hasSave;
            
            // Buton rengini de değiştir (opsiyonel)
            ColorBlock colors = resume.colors;
            colors.normalColor = hasSave ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
            resume.colors = colors;
        }
        
        // Load butonu - Sadece kayıt varsa aktif
        if (load != null)
        {
            load.interactable = hasSave;
            
            // Buton rengini de değiştir (opsiyonel)
            ColorBlock colors = load.colors;
            colors.normalColor = hasSave ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
            load.colors = colors;
        }
        
        Debug.Log($"🔄 Button durumları güncellendi. Kayıtlı oyun: {(hasSave ? "VAR ✅" : "YOK ❌")}");
    }

    void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    
    void OnEnable()
    {
        // GameObject her aktif olduğunda button durumlarını güncelle
        RefreshButtonStates();
    }
    
    void Start()
    {
        SetupButtons();
        
        // Panelleri başlangıçta kapat
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        
        if (creditsPanel != null)
        {
            creditsPanel.SetActive(false);
        }
        
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
        
        if (loadPanel != null)
        {
            loadPanel.SetActive(false);
        }
        
        if (newGameConfirmationPanel != null)
        {
            newGameConfirmationPanel.SetActive(false);
        }
        
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
        
        if (nameInputPanel != null)
        {
            nameInputPanel.SetActive(false);
        }
        
        // Save klasörünü oluştur
        CreateSaveFolder();
        
        // New Game confirmation button'larını ayarla
        SetupNewGameConfirmationButtons();
        SetupNameInputPanelButtons();
        
        // Options panel button'larını ve scrollbar'ları ayarla
        SetupOptionsPanel();
        
        // Button durumlarını güncelle
        RefreshButtonStates();
        
        // Başlangıç ayarlarını yükle (coroutine ile AudioManager'ın hazır olmasını bekle)
        StartCoroutine(LoadSettingsDelayed());
    }
    
    /// <summary>
    /// New Game confirmation button'larını ayarla
    /// </summary>
    private void SetupNewGameConfirmationButtons()
    {
        if (newGameYesButton != null)
        {
            newGameYesButton.onClick.RemoveAllListeners();
            newGameYesButton.onClick.AddListener(OnNewGameConfirmYes);
        }
        
        if (newGameNoButton != null)
        {
            newGameNoButton.onClick.RemoveAllListeners();
            newGameNoButton.onClick.AddListener(OnNewGameConfirmNo);
        }
    }
    
    private void SetupNameInputPanelButtons()
    {
        if (nameConfirmButton != null)
        {
            nameConfirmButton.onClick.RemoveAllListeners();
            nameConfirmButton.onClick.AddListener(OnNameConfirmClicked);
        }
        
        if (nameCancelButton != null)
        {
            nameCancelButton.onClick.RemoveAllListeners();
            nameCancelButton.onClick.AddListener(OnNameCancelClicked);
        }
    }

    void Update()
    {
        // ESC tuşu ile pause menüyü aç/kapat
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Eğer bir panel açıksa, önce onu kapat
            if (loadPanel != null && loadPanel.activeSelf)
            {
                CloseLoadPanel();
                return;
            }
            
            if (creditsPanel != null && creditsPanel.activeSelf)
            {
                CloseCreditsPanel();
                return;
            }
            
            if (optionsPanel != null && optionsPanel.activeSelf)
            {
                CloseOptionsPanel();
                return;
            }
            
            TogglePauseMenu();
        }
    }
    
    /// <summary>
    /// Buton event'lerini ayarla
    /// </summary>
    private void SetupButtons()
    {
        if (resume != null)
        {
            resume.onClick.RemoveAllListeners();
            resume.onClick.AddListener(OnResumeClicked);
        }
        
        if (newGame != null)
        {
            newGame.onClick.RemoveAllListeners();
            newGame.onClick.AddListener(OnNewGameClicked);
        }
        
        if (load != null)
        {
            load.onClick.RemoveAllListeners();
            load.onClick.AddListener(OnLoadClicked);
        }
        
        if (credits != null)
        {
            credits.onClick.RemoveAllListeners();
            credits.onClick.AddListener(OnCreditsClicked);
        }
        
        if (options != null)
        {
            options.onClick.RemoveAllListeners();
            options.onClick.AddListener(OnOptionsClicked);
        }
        
        if (exit != null)
        {
            exit.onClick.RemoveAllListeners();
            exit.onClick.AddListener(OnExitClicked);
        }
        
        // Load panel kapatma butonu
        if (loadPanelCloseButton != null)
        {
            loadPanelCloseButton.onClick.RemoveAllListeners();
            loadPanelCloseButton.onClick.AddListener(CloseLoadPanel);
        }
        
        // Pause Menu button'ları
        if (continueBtn != null)
        {
            continueBtn.onClick.RemoveAllListeners();
            continueBtn.onClick.AddListener(OnContinueClicked);
        }
        
        if (optionsBtn != null)
        {
            optionsBtn.onClick.RemoveAllListeners();
            optionsBtn.onClick.AddListener(OnOptionsFromPauseClicked);
        }
        
        if (mainMenuBtn != null)
        {
            mainMenuBtn.onClick.RemoveAllListeners();
            mainMenuBtn.onClick.AddListener(OnMainMenuClicked);
        }
        
        if (exitBtn != null)
        {
            exitBtn.onClick.RemoveAllListeners();
            exitBtn.onClick.AddListener(OnExitFromPauseClicked);
        }
        
        // Game Over panel button
        if (gameOverMainMenuButton != null)
        {
            gameOverMainMenuButton.onClick.RemoveAllListeners();
            gameOverMainMenuButton.onClick.AddListener(OnGameOverMainMenuClicked);
        }
        // Game Over panel button
        if (gameOverExitMenuButton != null)
        {
            gameOverExitMenuButton.onClick.RemoveAllListeners();
            gameOverExitMenuButton.onClick.AddListener(OnExitFromPauseClicked);
        }

    }
    
    /// <summary>
    /// Save klasörünü oluştur
    /// </summary>
    private void CreateSaveFolder()
    {
        string saveFolderPath = GetSaveFolderPath();
        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
            Debug.Log($"📁 Save klasörü oluşturuldu: {saveFolderPath}");
        }
        else
        {
            Debug.Log($"📁 Save klasörü zaten var: {saveFolderPath}");
        }
    }
    
    /// <summary>
    /// Save lokasyonunu göster (Debug için)
    /// </summary>
    [ContextMenu("Show Save Location")]
    private void ShowSaveLocation()
    {
        string saveFolderPath = GetSaveFolderPath();
        Debug.Log($"💾 SAVE LOKASYONU:\n{saveFolderPath}\n\nDosyalar:\n- GameState.json\n- DungeonDatabase.json\n- EntityPool.json");
        
        #if UNITY_EDITOR
        // Unity Editor'da klasörü aç
        if (Directory.Exists(saveFolderPath))
        {
            UnityEditor.EditorUtility.RevealInFinder(saveFolderPath);
        } 
        #endif
    }
    
    /// <summary>
    /// Save klasörünün yolunu al
    /// BUILD'lerde Application.persistentDataPath kullanılır (PROFESYONEL)
    /// Windows: C:\Users\<user>\AppData\LocalLow\<CompanyName>\<ProductName>\
    /// Mac: ~/Library/Application Support/<CompanyName>/<ProductName>/
    /// </summary>
    private string GetSaveFolderPath()
    {
        return Path.Combine(Application.persistentDataPath, SAVE_FOLDER);
    }
    
    /// <summary>
    /// Pause menüyü aç/kapat
    /// </summary>
    public void TogglePauseMenu()
    {
        isPaused = !isPaused;
        
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(isPaused);
        }
        
        // Oyun zamanını durdur/devam ettir
        Time.timeScale = isPaused ? 0f : 1f;
        
        Debug.Log(isPaused ? "⏸️ Pause menü açıldı" : "▶️ Pause menü kapatıldı");
    }
    
    /// <summary>
    /// Resume butonu - Kayıtlı oyunu yükle ve devam ettir
    /// </summary>
    private void OnResumeClicked()
    {
        if (!HasSavedGame())
        {
            Debug.LogWarning("⚠️ Kayıtlı oyun bulunamadı! Yeni oyun başlatılıyor...");
            OnNewGameClicked();
            return;
        }
        
        // Kayıt dosyasını yükle
        bool loadSuccess = LoadSavedGame();
        
        // ✅ Yükleme başarısız olduysa (EntityPool boş vs.) GameScene'e geçme
        if (!loadSuccess)
        {
            Debug.LogWarning("⚠️ Kayıt yüklenemedi veya oyun bitti. GameScene'e geçilmiyor.");
            return;
        }
        
        // Pause menüyü kapat ve ana sahneye geç
        Time.timeScale = 1f;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        
        // GameScene'e yükle
        SceneManager.LoadScene(gameSceneName);
        
        Debug.Log($"▶️ Kayıtlı oyun yüklendi");
    }
    
    /// <summary>
    /// New Game butonu - Eğer kayıt varsa onay panelini göster
    /// </summary>
    private void OnNewGameClicked()
    {
        if (HasSavedGame())
        {
            // Kayıt varsa onay panelini göster
            if (newGameConfirmationPanel != null)
            {
                newGameConfirmationPanel.SetActive(true);
                Debug.Log("⚠️ Kayıtlı oyun var! Onay paneli açıldı.");
            }
            else
            {
                Debug.LogWarning("⚠️ New Game Confirmation Panel atanmamış! Direkt yeni oyun başlatılıyor.");
                PromptPlayerNameForNewGame(true);
            }
        }
        else
        {
            // Kayıt yoksa isim sor ve yeni oyun başlat
            PromptPlayerNameForNewGame(false);
        }
    }
    
    /// <summary>
    /// New Game Confirmation - Yes (Eski kayıt silinecek)
    /// </summary>
    private void OnNewGameConfirmYes()
    {
        Debug.Log("✅ Eski kayıt siliniyor ve yeni oyun başlatılıyor...");
        
        // Onay panelini kapat
        if (newGameConfirmationPanel != null)
        {
            newGameConfirmationPanel.SetActive(false);
        }
        
        PromptPlayerNameForNewGame(true);
    }
    
    /// <summary>
    /// New Game Confirmation - No (İptal)
    /// </summary>
    private void OnNewGameConfirmNo()
    {
        Debug.Log("❌ Yeni oyun iptal edildi.");
        
        // Onay panelini kapat
        if (newGameConfirmationPanel != null)
        {
            newGameConfirmationPanel.SetActive(false);
        }
    }
    
    private void PromptPlayerNameForNewGame(bool shouldDeleteExistingSave)
    {
        ShowNameInputPanel(() =>
        {
            if (shouldDeleteExistingSave)
            {
                DeleteSavedGame();
            }
            StartNewGame();
        });
    }
    
    private void ShowNameInputPanel(Action onConfirm)
    {
        if (nameInputPanel == null || nameConfirmButton == null)
        {
            onConfirm?.Invoke();
            return;
        }
        
        pendingNameConfirmAction = onConfirm;
        
        if (nameInput != null)
        {
            string storedName = PlayerPrefs.GetString(PLAYER_NAME_PREF_KEY, string.Empty);
            // nameInput.text = storedName;
            nameInput.Select();
            nameInput.ActivateInputField();
        }
        
        nameInputPanel.SetActive(true);
    }
    
    private void HideNameInputPanel()
    {
        if (nameInputPanel != null)
        {
            nameInputPanel.SetActive(false);
        }
    }
    
    private void OnNameConfirmClicked()
    {
        string enteredName = nameInput != null ? nameInput.text : string.Empty;
        string finalName = string.IsNullOrWhiteSpace(enteredName) ? DEFAULT_PLAYER_NAME : enteredName.Trim();
        
        PlayerPrefs.SetString(PLAYER_NAME_PREF_KEY, finalName);
        PlayerPrefs.Save();
        
        HideNameInputPanel();
        
        var callback = pendingNameConfirmAction;
        pendingNameConfirmAction = null;
        callback?.Invoke();
    }
    
    private void OnNameCancelClicked()
    {
        HideNameInputPanel();
        pendingNameConfirmAction = null;
    }
    
    /// <summary>
    /// Yeni oyunu başlat (sahne yükle)
    /// </summary>
    private void StartNewGame()
    {
        // Sahne yüklendikten sonra yeni oyun başlatılacak
        PendingSaveData.shouldStartNewGame = true;
        
        // GameScene'e yükle
        Time.timeScale = 1f;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        SceneManager.LoadScene(gameSceneName);
        
        Debug.Log($"🆕 Yeni oyun başlatılıyor...");
    }
    
    /// <summary>
    /// Load butonu - Resume ile aynı (tek save slot)
    /// </summary>
    private void OnLoadClicked()
    {
        OnResumeClicked();
    }
    
    /// <summary>
    /// Credits butonu - Credits panelini aç
    /// </summary>
    private void OnCreditsClicked()
    {
        if (creditsPanel != null)
        {
            creditsPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("⚠️ Credits panel atanmamış!");
        }
    }
    
    /// <summary>
    /// Options butonu - Options panelini aç
    /// </summary>
    private void OnOptionsClicked()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
            
            // DÜZELTME: Panel açıldıktan sonra scrollbar'ları güncelle
            StartCoroutine(UpdateScrollbarsDelayed());
        }
        else
        {
            Debug.LogWarning("⚠️ Options panel atanmamış!");
        }
    }

    private IEnumerator UpdateScrollbarsDelayed()
    {
        // 1 frame bekle (panel'in tam açılması için)
        yield return null;
        
        UpdateScrollbars();
    }
    
    /// <summary>
    /// Options panel button'larını ve scrollbar'ları ayarla
    /// </summary>
    private void SetupOptionsPanel()
    {
        // SFX Scrollbar
        if (SfxScrollBar != null)
        {
            SfxScrollBar.onValueChanged.RemoveAllListeners();
            SfxScrollBar.onValueChanged.AddListener(OnSFXVolumeChanged);
            Debug.Log("✅ SFX Scrollbar listener eklendi");
        }
        else
        {
            Debug.LogWarning("⚠️ SFX Scrollbar atanmamış!");
        }
        
        // Music Scrollbar
        if (MusicScrollBar != null)
        {
            MusicScrollBar.onValueChanged.RemoveAllListeners();
            MusicScrollBar.onValueChanged.AddListener(OnMusicVolumeChanged);
            Debug.Log("✅ Music Scrollbar listener eklendi");
        }
        else
        {
            Debug.LogWarning("⚠️ Music Scrollbar atanmamış!");
        }
        
        // Window Mode Button
        if (windowModeButton != null)
        {
            windowModeButton.onClick.RemoveAllListeners();
            windowModeButton.onClick.AddListener(OnWindowModeClicked);
        }
        
        // Fullscreen Button
        if (fullScreenButton != null)
        {
            fullScreenButton.onClick.RemoveAllListeners();
            fullScreenButton.onClick.AddListener(OnFullScreenClicked);
        }
    }
    
    /// <summary>
    /// SFX ses seviyesi değiştiğinde
    /// </summary>
    private void OnSFXVolumeChanged(float value)
{
    // DÜZELTME: Loop önleme
    if (isUpdatingScrollbars)
    {
        return;
    }
    
    if (AudioManager.Instance == null)
    {
        Debug.LogWarning("⚠️ AudioManager bulunamadı! SFX volume ayarlanamadı.");
        return;
    }
    
    AudioManager.Instance.SetSFXVolume(value);
    Debug.Log($"🔊 SFX Volume: {value:F2}");
}
    
    /// <summary>
    /// Müzik ses seviyesi değiştiğinde
    /// </summary>
    private void OnMusicVolumeChanged(float value)
{
    // DÜZELTME: Loop önleme
    if (isUpdatingScrollbars)
    {
        return;
    }
    
    if (AudioManager.Instance == null)
    {
        Debug.LogWarning("⚠️ AudioManager bulunamadı! Music volume ayarlanamadı.");
        return;
    }
    
    AudioManager.Instance.SetMusicVolume(value);
    Debug.Log($"🎵 Music Volume: {value:F2}");
}
    
    /// <summary>
    /// Window mode'a geç
    /// </summary>
    private void OnWindowModeClicked()
    {
        Screen.fullScreen = false;
        Screen.fullScreenMode = FullScreenMode.Windowed;
        PlayerPrefs.SetInt("FULLSCREEN", 0);
        PlayerPrefs.Save();
        Debug.Log($"🪟 Window mode aktif - Resolution: {Screen.width}x{Screen.height}");
    }
    
    /// <summary>
    /// Fullscreen mode'a geç
    /// </summary>
    private void OnFullScreenClicked()
    {
        Screen.fullScreen = true;
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerPrefs.SetInt("FULLSCREEN", 1);
        PlayerPrefs.Save();
        Debug.Log($"🖥️ Fullscreen mode aktif - Resolution: {Screen.width}x{Screen.height}");
    }
    
    /// <summary>
    /// Scrollbar'ları güncelle (mevcut değerleri göster)
    /// </summary>
    private void UpdateScrollbars()
    {
        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("⚠️ AudioManager bulunamadı! Scrollbar'lar güncellenemedi.");
            return;
        }
        
        // DÜZELTME: Event loop'unu önle
        isUpdatingScrollbars = true;
        
        try
        {
            if (SfxScrollBar != null)
            {
                float sfxVolume = AudioManager.Instance.GetSFXVolume();
                SfxScrollBar.value = sfxVolume;
                Debug.Log($"🔊 SFX Scrollbar güncellendi: {sfxVolume:F2}");
            }
            else
            {
                Debug.LogWarning("⚠️ SFX Scrollbar atanmamış!");
            }
            
            if (MusicScrollBar != null)
            {
                float musicVolume = AudioManager.Instance.GetMusicVolume();
                MusicScrollBar.value = musicVolume;
                Debug.Log($"🎵 Music Scrollbar güncellendi: {musicVolume:F2}");
            }
            else
            {
                Debug.LogWarning("⚠️ Music Scrollbar atanmamış!");
            }
        }
        finally
        {
            // DÜZELTME: Flag'i her durumda sıfırla
            isUpdatingScrollbars = false;
        }
    }

    
    /// <summary>
    /// Başlangıç ayarlarını yükle (AudioManager'ın hazır olmasını bekle)
    /// </summary>
    private IEnumerator LoadSettingsDelayed()
    {
        // DÜZELTME: AudioManager'ın hazır olmasını bekle (max 5 saniye)
        float waitTime = 0f;
        while (AudioManager.Instance == null && waitTime < 5f)
        {
            waitTime += Time.deltaTime;
            yield return null;
        }
        
        if (AudioManager.Instance == null)
        {
            Debug.LogError("❌ AudioManager 5 saniye içinde bulunamadı!");
            yield break;
        }
        
        Debug.Log("✅ AudioManager hazır, ayarlar yükleniyor...");
        
        // DÜZELTME: Event loop'unu önle
        isUpdatingScrollbars = true;
        
        try
        {
            // Ses seviyelerini yükle ve scrollbar'ları güncelle
            if (SfxScrollBar != null)
            {
                float sfxVolume = AudioManager.Instance.GetSFXVolume();
                SfxScrollBar.value = sfxVolume;
                Debug.Log($"🔊 SFX başlangıç volume: {sfxVolume:F2}");
            }
            
            if (MusicScrollBar != null)
            {
                float musicVolume = AudioManager.Instance.GetMusicVolume();
                MusicScrollBar.value = musicVolume;
                Debug.Log($"🎵 Music başlangıç volume: {musicVolume:F2}");
            }
        }
        finally
        {
            isUpdatingScrollbars = false;
        }
        
        // Ekran modunu yükle
        int fullscreen = PlayerPrefs.GetInt("FULLSCREEN", 1);
        if (fullscreen == 1)
        {
            Screen.fullScreen = true;
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Debug.Log("🖥️ Fullscreen mode yüklendi");
        }
        else
        {
            Screen.fullScreen = false;
            Screen.fullScreenMode = FullScreenMode.Windowed;
            Debug.Log("🪟 Window mode yüklendi");
        }
    }
    
    /// <summary>
    /// Exit butonu - Oyunu kaydet ve çık
    /// </summary>
    private void OnExitClicked()
    {
        // Oyun durumunu kaydet
        SaveGame();
        
        Debug.Log("💾 Oyun kaydedildi, çıkılıyor...");
        
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
    
    // ========== PAUSE MENU BUTTON HANDLERS ==========
    
    /// <summary>
    /// Continue button (Pause menü) - Oyuna devam et
    /// </summary>
    private void OnContinueClicked()
    {
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        
        // Oyunu devam ettir
        Time.timeScale = 1f;
        isPaused = false;
        
        Debug.Log("▶️ Oyun devam ediyor...");
    }
    
    /// <summary>
    /// Options button (Pause menü) - Options panelini aç
    /// </summary>
    private void OnOptionsFromPauseClicked()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
            // Scrollbar'ları güncelle
            StartCoroutine(UpdateScrollbarsDelayed());
            Debug.Log("⚙️ Options paneli açıldı (Pause menüden)");
        }
        else
        {
            Debug.LogWarning("⚠️ Options panel atanmamış!");
        }
    }
    
    /// <summary>
    /// Main Menu button (Pause menü) - Ana menüye dön
    /// </summary>
    private void OnMainMenuClicked()
    {
        // Oyunu kaydet
        SaveGame();
        
        // Zamanı normale çevir
        Time.timeScale = 1f;
        isPaused = false;
        
        Debug.Log("🏠 Ana menüye dönülüyor...");
        
        // Ana menü sahnesini yükle (MainMenu sahneniz varsa)
        SceneManager.LoadScene("MainScene");
    }
    
    /// <summary>
    /// Exit button (Pause menü) - Oyundan çık
    /// </summary>
    private void OnExitFromPauseClicked()
    {
        // Oyunu kaydet
        SaveGame();
        
        // Zamanı normale çevir
        Time.timeScale = 1f;
        isPaused = false;
        
        Debug.Log("💾 Oyun kaydedildi, çıkılıyor...");
        
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
    
    // ========== GAME OVER (EntityPool Bitişi) ==========
    
    /// <summary>
    /// Oyun sonu ekranını göster (EntityPool bittiğinde)
    /// </summary>
    public void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        
        // Oyunu durdur
        Time.timeScale = 0f;
        
        Debug.Log("🏁 OYUN SONU! Tüm entity'ler kullanıldı. EntityPool bitti.");
    }
    
    /// <summary>
    /// Game Over'dan ana menüye dön
    /// </summary>
    private void OnGameOverMainMenuClicked()
    {
        // Game Over panelini kapat
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
        
        // Zamanı normale çevir
        Time.timeScale = 1f;
        
        // Kayıtları temizle (oyun bitti, yeni oyun için hazırlık)
        DeleteSavedGame();
        
        Debug.Log("🏠 Game Over'dan ana menüye dönülüyor...");
        
        // Ana menü sahnesini yükle
        SceneManager.LoadScene("MainScene");
    }
    
    /// <summary>
    /// Load panelini kapat
    /// </summary>
    private void CloseLoadPanel()
    {
        if (loadPanel != null)
        {
            loadPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Credits panelini kapat
    /// </summary>
    private void CloseCreditsPanel()
    {
        if (creditsPanel != null)
        {
            creditsPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Options panelini kapat
    /// </summary>
    private void CloseOptionsPanel()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Oyun verilerini kaydet (public - dışarıdan çağrılabilir)
    /// TEK SLOT SİSTEMİ - Sadece Saves klasörüne kaydedilir
    /// </summary>
    public void SaveGame()
    {
        if (GameManager.Instance == null || DungeonManager.Instance == null)
        {
            Debug.LogWarning("⚠️ GameManager veya DungeonManager bulunamadı!");
            return;
        }
        
        try
        {
            // GameManager üzerinden kayıt yap
            GameManager.Instance.SaveGameState();
            
            // DungeonManager'ı kaydet
            DungeonManager.Instance.SaveDungeonDatabase();
            
            Debug.Log($"💾 Oyun kaydedildi: GameState, DungeonDatabase, EntityPool");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Oyun kaydedilirken hata: {e.Message}\nStack: {e.StackTrace}");
        }
    }
    
    /// <summary>
    /// Kayıtlı oyunu yükle (TEK SLOT)
    /// </summary>
    /// <returns>Başarıyla yüklendiyse true, EntityPool boşsa veya hata varsa false</returns>
    private bool LoadSavedGame()
    {
        string saveFolderPath = GetSaveFolderPath();
        string gameStatePath = Path.Combine(saveFolderPath, GAME_STATE_FILE);
        string dungeonDatabasePath = Path.Combine(saveFolderPath, DUNGEON_DATABASE_FILE);
        string entityPoolPath = Path.Combine(saveFolderPath, ENTITY_POOL_FILE);
        
        if (!File.Exists(gameStatePath) || !File.Exists(dungeonDatabasePath))
        {
            Debug.LogError($"❌ Kayıt dosyaları bulunamadı!");
            return false;
        }
        
        try
        {
            // GameState'i oku
            string gameStateJson = File.ReadAllText(gameStatePath);
            GameState gameState = JsonUtility.FromJson<GameState>(gameStateJson);
            
            // DungeonDatabase'i oku
            string dungeonDatabaseJson = File.ReadAllText(dungeonDatabasePath);
            DungeonDatabase dungeonDatabase = JsonUtility.FromJson<DungeonDatabase>(dungeonDatabaseJson);
            
            // EntityPool'u oku (yoksa yeni oluştur)
            EntityPool entityPool = null;
            if (File.Exists(entityPoolPath))
            {
                string entityPoolJson = File.ReadAllText(entityPoolPath);
                entityPool = JsonUtility.FromJson<EntityPool>(entityPoolJson);
            }
            
            if (entityPool == null)
            {
                // EntityPool dosyası yok - Bu normaldir (ilk oyun)
                // GameManager yüklendiğinde kendi entityData'sından oluşturacak
                Debug.LogWarning("⚠️ EntityPool dosyası bulunamadı. GameManager yüklendiğinde oluşturulacak.");
                entityPool = new EntityPool(); // Boş pool oluştur, GameManager dolduracak
            }

            if (gameState != null)
            {
                if (gameState.waitlistIDs == null)
                {
                    gameState.waitlistIDs = new System.Collections.Generic.List<int>();
                }
                if (gameState.acceptedListEvents == null)
                {
                    gameState.acceptedListEvents = new System.Collections.Generic.List<AcceptedListEvent>();
                }
            }
            if (entityPool.availableEntityIDs == null)
            {
                entityPool.availableEntityIDs = new System.Collections.Generic.List<int>();
            }
            if (entityPool.usedEntityIDs == null)
            {
                entityPool.usedEntityIDs = new System.Collections.Generic.List<int>();
            }
            if (dungeonDatabase != null)
            {
                if (dungeonDatabase.dungeons == null)
                {
                    dungeonDatabase.dungeons = new System.Collections.Generic.List<DungeonData>();
                }
                if (dungeonDatabase.chaosHistory == null)
                {
                    dungeonDatabase.chaosHistory = new System.Collections.Generic.List<DailyChaosRecord>();
                }
                if (dungeonDatabase.pendingChaosEvents == null)
                {
                    dungeonDatabase.pendingChaosEvents = new System.Collections.Generic.List<string>();
                }
                foreach (DungeonData dungeon in dungeonDatabase.dungeons)
                {
                    if (dungeon == null) continue;
                    if (dungeon.registeredEntityIDs == null)
                    {
                        dungeon.registeredEntityIDs = new System.Collections.Generic.List<int>();
                    }
                    if (dungeon.entityDurations == null)
                    {
                        dungeon.entityDurations = new System.Collections.Generic.List<EntityDuration>();
                    }
                }
            }
            
            if (gameState == null || dungeonDatabase == null)
            {
                Debug.LogError("❌ Kayıt dosyaları boş veya geçersiz!");
                return false;
            }
            
            // ✅ ENTITY POOL BOŞ MU KONTROL ET
            if (entityPool.usedEntityIDs.Count > 0 && !entityPool.HasAvailableEntities())
            {
                Debug.LogError("🏁 OYUN BİTTİ! EntityPool boş - Tüm entity'ler kullanılmış.");
                
                // Game Over panelini göster (eğer varsa)
                if (gameOverPanel != null)
                {
                    gameOverPanel.SetActive(true);
                    Debug.Log("🏁 Game Over paneli gösteriliyor (EntityPool boş)");
                }
                else
                {
                    Debug.LogWarning("⚠️ Oyun bitti ama Game Over paneli atanmamış!");
                }
                
                return false; // GameScene'e GİTME!
            }
            
            // SaveData objesini oluştur
            SaveData saveData = new SaveData();
            saveData.gameState = gameState;
            saveData.dungeonDatabase = dungeonDatabase;
            saveData.entityPool = entityPool;
            
            // Eğer Instance'lar hazırsa direkt yükle
            if (GameManager.Instance != null && DungeonManager.Instance != null)
            {
                GameManager.Instance.SetGameState(gameState);
                DungeonManager.Instance.SetDungeonDatabase(dungeonDatabase);
                GameManager.Instance.SetEntityPool(entityPool);
                Debug.Log($"📂 Kayıt yüklendi: GameState, DungeonDatabase, EntityPool");
            }
            else
            {
                // Instance'lar hazır değilse, static değişkende sakla
                PendingSaveData.pendingSaveData = saveData;
                Debug.Log($"📂 Kayıt verisi hazırlandı, sahne yüklendikten sonra yüklenecek");
            }
            
            return true; // ✅ Başarıyla yüklendi
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Kayıt yüklenirken hata: {e.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Kayıtlı oyunu sil
    /// </summary>
    private void DeleteSavedGame()
    {
        string saveFolderPath = GetSaveFolderPath();
        
        try
        {
            string gameStatePath = Path.Combine(saveFolderPath, GAME_STATE_FILE);
            string dungeonDatabasePath = Path.Combine(saveFolderPath, DUNGEON_DATABASE_FILE);
            string entityPoolPath = Path.Combine(saveFolderPath, ENTITY_POOL_FILE);
            
            if (File.Exists(gameStatePath))
            {
                File.Delete(gameStatePath);
                Debug.Log($"🗑️ Silindi: {GAME_STATE_FILE}");
            }
            
            if (File.Exists(dungeonDatabasePath))
            {
                File.Delete(dungeonDatabasePath);
                Debug.Log($"🗑️ Silindi: {DUNGEON_DATABASE_FILE}");
            }
            
            if (File.Exists(entityPoolPath))
            {
                File.Delete(entityPoolPath);
                Debug.Log($"🗑️ Silindi: {ENTITY_POOL_FILE}");
            }
            
            Debug.Log("✅ Eski kayıtlar temizlendi!");
            
            // Button durumlarını güncelle
            RefreshButtonStates();
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Kayıtlar silinirken hata: {e.Message}");
        }
    }
    
    
    /// <summary>
    /// Bekleyen kayıt verisini yükle (GameManager ve DungeonManager Start'ta çağrılacak)
    /// </summary>
    public static void LoadPendingSaveData()
    {
        if (PendingSaveData.pendingSaveData == null)
        {
            return;
        }
        
        SaveData saveData = PendingSaveData.pendingSaveData;
        
        // Önce veriye bağımlı manager'ları hazırla
        if (GameManager.Instance != null && saveData.entityPool != null)
        {
            GameManager.Instance.SetEntityPool(saveData.entityPool);
        }

        // DungeonManager'a yükle
        if (DungeonManager.Instance != null && saveData.dungeonDatabase != null)
        {
            DungeonManager.Instance.SetDungeonDatabase(saveData.dungeonDatabase);
        }
        
        // Son olarak GameState'i yükle
        if (GameManager.Instance != null && saveData.gameState != null)
        {
            GameManager.Instance.SetGameState(saveData.gameState);
        }
        
        // Bekleyen veriyi temizle
        PendingSaveData.pendingSaveData = null;
        
        Debug.Log($"📂 Bekleyen kayıt yüklendi");
    }
}

// Save Data yapıları
[System.Serializable]
public class SaveData
{
    public GameState gameState;
    public DungeonDatabase dungeonDatabase;
    public EntityPool entityPool;
}

// Bekleyen kayıt verisi için static sınıf
public static class PendingSaveData
{
    public static SaveData pendingSaveData = null;
    public static bool shouldStartNewGame = false; // Yeni oyun başlatılacak mı?
}
