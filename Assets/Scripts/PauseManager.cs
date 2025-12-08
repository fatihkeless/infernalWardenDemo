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
    [SerializeField] protected Button resume;
    [SerializeField] protected Button newGame;
    [SerializeField] protected Button load;
    [SerializeField] protected Button credits;
    [SerializeField] protected Button options;
    [SerializeField] protected Button exit;
    
    [Header("Pause Menu")]
    [SerializeField] private GameObject pauseMenuPanel; // Pause menü paneli
    [SerializeField] private Button  continueBtn;
    [SerializeField] private Button  optionsBtn;
    [SerializeField] private Button  mainMenuBtn;
    [SerializeField] private Button  exitBtn;
    
    
    [Header("Panels")]
    [SerializeField] private GameObject creditsPanel; // Credits paneli
    [SerializeField] private GameObject optionsPanel; // Options paneli
    [SerializeField] private GameObject loadPanel; // Load paneli (kayıt listesi)

    [SerializeField] private GameObject nameInputPanel;
    [SerializeField] private InputField nameInput;
    [SerializeField] private Button nameConfirmButton;
    [SerializeField] private Button nameCancelButton;
    

    
    [Header("New Game Confirmation Panel")]
    [SerializeField] private GameObject newGameConfirmationPanel; // Yeni oyun onay paneli
    [SerializeField] private Button newGameYesButton; // Evet butonu (eski kayıt silinecek)
    [SerializeField] private Button newGameNoButton; // Hayır butonu (iptal)
    
    [Header("Game Over Panel")]
    [SerializeField] private GameObject gameOverPanel; // Oyun sonu paneli (EntityPool bittiğinde)
    [SerializeField] private Button gameOverMainMenuButton; // Ana menüye dön butonu
    [SerializeField] private Button gameOverExitMenuButton; // Ana menüye dön butonu
    
    [Header("Load Panel UI")]
    [SerializeField] private Button loadPanelCloseButton; // Load panel kapatma butonu
    
    // Load panel button'ları (otomatik bulunacak)
   [SerializeField]  private List<Button> loadButtons = new List<Button>();
    
    [Header("Scene Names")]
    [SerializeField] private string gameSceneName = "GameScene"; // Ana oyun sahnesi
    
    // Save/Load dosya yolları - TEK SAVE SLOT SİSTEMİ
    private const string SAVE_FOLDER = "Saves";
    private const string GAME_STATE_FILE = "GameState.json";
    private const string DUNGEON_DATABASE_FILE = "DungeonDatabase.json";
    private const string ENTITY_POOL_FILE = "EntityPool.json";
    private const string PLAYER_NAME_PREF_KEY = "PLAYER_NAME";
    private const string DEFAULT_PLAYER_NAME = "Warden";
    
    private bool isPaused = false;
    private Action pendingNameConfirmAction;
    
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
        
        // Button durumlarını güncelle
        RefreshButtonStates();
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
            nameInput.text = storedName;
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
        }
        else
        {
            Debug.LogWarning("⚠️ Options panel atanmamış!");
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
         if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        
        // Oyunu devam ettir
        Time.timeScale = 1f;
        isPaused = false;
        
        Debug.Log("⚙️ Options paneli daha sonra ayarlanacak (Pause menüden)");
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
        
        string saveFolderPath = GetSaveFolderPath();
        
        try
        {
            // 1. GameState dosyası
            GameState gameState = GameManager.Instance.GetGameState();
            if (gameState == null)
            {
                Debug.LogError("❌ GameState null!");
                return;
            }
            
            string gameStateJson = JsonUtility.ToJson(gameState, true);
            string gameStatePath = Path.Combine(saveFolderPath, GAME_STATE_FILE);
            File.WriteAllText(gameStatePath, gameStateJson);
            
            // 2. DungeonDatabase dosyası
            DungeonDatabase dungeonDatabase = DungeonManager.Instance.GetDungeonDatabase();
            if (dungeonDatabase == null)
            {
                Debug.LogError("❌ DungeonDatabase null!");
                return;
            }
            
            dungeonDatabase.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string dungeonDatabaseJson = JsonUtility.ToJson(dungeonDatabase, true);
            string dungeonDatabasePath = Path.Combine(saveFolderPath, DUNGEON_DATABASE_FILE);
            File.WriteAllText(dungeonDatabasePath, dungeonDatabaseJson);
            
            // 3. EntityPool dosyası
            EntityPool entityPool = GameManager.Instance.GetEntityPool();
            if (entityPool == null)
            {
                Debug.LogError("❌ EntityPool null!");
                return;
            }
            
            entityPool.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string entityPoolJson = JsonUtility.ToJson(entityPool, true);
            string entityPoolPath = Path.Combine(saveFolderPath, ENTITY_POOL_FILE);
            File.WriteAllText(entityPoolPath, entityPoolJson);
            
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
            
            if (gameState == null || dungeonDatabase == null)
            {
                Debug.LogError("❌ Kayıt dosyaları boş veya geçersiz!");
                return false;
            }
            
            // ✅ ENTITY POOL BOŞ MU KONTROL ET
            if (!entityPool.HasAvailableEntities())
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
        
        // GameManager'a yükle
        if (GameManager.Instance != null && saveData.gameState != null)
        {
            GameManager.Instance.SetGameState(saveData.gameState);
        }
        
        // DungeonManager'a yükle
        if (DungeonManager.Instance != null && saveData.dungeonDatabase != null)
        {
            DungeonManager.Instance.SetDungeonDatabase(saveData.dungeonDatabase);
        }
        
        // EntityPool'u yükle
        if (GameManager.Instance != null && saveData.entityPool != null)
        {
            GameManager.Instance.SetEntityPool(saveData.entityPool);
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
