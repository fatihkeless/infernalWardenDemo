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
    [Header("UI Buttons")]
    [SerializeField] protected Button resume;
    [SerializeField] protected Button newGame;
    [SerializeField] protected Button load;
    [SerializeField] protected Button credits;
    [SerializeField] protected Button options;
    [SerializeField] protected Button exit;
    
    [Header("Pause Menu")]
    [SerializeField] private GameObject pauseMenuPanel; // Pause menü paneli
    
    [Header("Panels")]
    [SerializeField] private GameObject creditsPanel; // Credits paneli
    [SerializeField] private GameObject optionsPanel; // Options paneli
    [SerializeField] private GameObject loadPanel; // Load paneli (kayıt listesi)
    
    [Header("Load Panel UI")]
    [SerializeField] private Button loadPanelCloseButton; // Load panel kapatma butonu
    
    // Load panel button'ları (otomatik bulunacak)
   [SerializeField]  private List<Button> loadButtons = new List<Button>();
    
    [Header("Scene Names")]
    [SerializeField] private string gameSceneName = "GameScene"; // Ana oyun sahnesi
    
    // Save/Load dosya yolları
    private const string SAVE_FOLDER = "Saves";
    private const string SAVE_FILE_PREFIX = "SaveSlot_";
    private const string GAME_STATE_FILE_PREFIX = "GameState_";
    private const string DUNGEON_DATABASE_FILE_PREFIX = "DungeonDatabase_";
    private const string SAVE_FILE_EXTENSION = ".json";
    private const string LAST_SAVE_FILE = "LastSave.json"; // En son kaydedilen dosya bilgisi
    
    private bool isPaused = false;
    private string currentSaveSlot = ""; // Şu anki kayıt slot'u
    
    /// <summary>
    /// Current save slot'u set et (public)
    /// </summary>
    public void SetCurrentSaveSlot(string saveSlot)
    {
        currentSaveSlot = saveSlot;
    }
    
    /// <summary>
    /// Current save slot'u al (public)
    /// </summary>
    public string GetCurrentSaveSlot()
    {
        return currentSaveSlot;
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
        
        // Save klasörünü oluştur
        CreateSaveFolder();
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
    }
    
    /// <summary>
    /// Save klasörünün yolunu al
    /// </summary>
    private string GetSaveFolderPath()
    {
        return Path.Combine(Application.dataPath, SAVE_FOLDER);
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
    /// Resume butonu - En son kaydedilen oyunu yükle ve devam ettir
    /// </summary>
    private void OnResumeClicked()
    {
        // En son kaydedilen dosyayı bul
        string lastSaveFile = GetLastSaveFile();
        
        if (string.IsNullOrEmpty(lastSaveFile))
        {
            Debug.LogWarning("⚠️ Kayıtlı oyun bulunamadı! Yeni oyun başlatılıyor...");
            OnNewGameClicked();
            return;
        }
        
        // Kayıt dosyasını yükle
        LoadSaveSlot(lastSaveFile);
        
        // Pause menüyü kapat ve ana sahneye geç
        Time.timeScale = 1f;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        
        // GameScene'e yükle
        SceneManager.LoadScene(gameSceneName);
        
        Debug.Log($"▶️ En son kayıt yüklendi: {lastSaveFile}");
    }
    
    /// <summary>
    /// New Game butonu - Yeni oyun başlat (sıfırdan)
    /// </summary>
    private void OnNewGameClicked()
    {
        // Yeni bir kayıt slot'u oluştur
        string newSaveSlot = GenerateNewSaveSlotName();
        currentSaveSlot = newSaveSlot;
        
        // Sahne yüklendikten sonra yeni oyun başlatılacak
        PendingSaveData.shouldStartNewGame = true;
        PendingSaveData.pendingSaveSlot = newSaveSlot;
        
        // GameScene'e yükle
        Time.timeScale = 1f;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        SceneManager.LoadScene(gameSceneName);
        
        Debug.Log($"🆕 Yeni oyun başlatılıyor: {newSaveSlot}");
    }
    
    /// <summary>
    /// Load butonu - Kayıt listesi panelini aç
    /// </summary>
    private void OnLoadClicked()
    {
        if (loadPanel != null)
        {
            loadPanel.SetActive(true);
            RefreshLoadList();
        }
        else
        {
            Debug.LogWarning("⚠️ Load panel atanmamış!");
        }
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
        // Eğer bir kayıt slot'u varsa kaydet, yoksa yeni oluştur
        if (string.IsNullOrEmpty(currentSaveSlot))
        {
            currentSaveSlot = GenerateNewSaveSlotName();
        }
        
        // Oyun durumunu kaydet
        SaveGameData(currentSaveSlot);
        
        Debug.Log("💾 Oyun kaydedildi, çıkılıyor...");
        
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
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
    /// Load panel'in button'larını otomatik bul
    /// </summary>
    private void FindLoadButtons()
    {
        loadButtons.Clear();
        
        if (loadPanel == null)
        {
            Debug.LogWarning("⚠️ Load panel atanmamış!");
            return;
        }
        
        // Load panel'in 1. child'ını bul (index 0)
        if (loadPanel.transform.childCount < 1)
        {
            Debug.LogWarning("⚠️ Load panel'in 1. child'ı bulunamadı!");
            return;
        }
        
        Transform buttonsParent = loadPanel.transform.GetChild(1);
        
        // Bu child'ın içindeki tüm button'ları bul
        Button[] buttons = buttonsParent.GetComponentsInChildren<Button>(true);
        loadButtons.AddRange(buttons);
        
        Debug.Log($"📋 Load panel'de {loadButtons.Count} button bulundu");
    }
    
    /// <summary>
    /// Kayıt listesini yenile - En yeni 3 kayıt tarih sırasına göre gösterilir
    /// </summary>
    private void RefreshLoadList()
    {
        // Button'ları otomatik bul
        FindLoadButtons();
        
        if (loadButtons.Count == 0)
        {
            Debug.LogWarning("⚠️ Load panel'de button bulunamadı!");
            return;
        }
        
        // Tüm kayıt dosyalarını bul (tarih sırasına göre sıralanmış - en yeni en üstte)
        List<SaveSlotInfo> saveSlots = GetAllSaveSlots();
        
        // En fazla 3 kayıt göster
        int maxSlots = Mathf.Min(3, saveSlots.Count);
        
        // Her button'a kayıt bilgisini ata (en fazla 3)
        for (int i = 0; i < Mathf.Min(3, loadButtons.Count); i++)
        {
            Button button = loadButtons[i];
            
            // Önceki listener'ları temizle
            button.onClick.RemoveAllListeners();
            
            if (i < maxSlots && i < saveSlots.Count)
            {
                // Kayıt varsa button'u aktif et ve bilgileri göster
                SaveSlotInfo slotInfo = saveSlots[i];
                button.gameObject.SetActive(true);
                
                // Kayıt dosyasından açılış tarihi ve last save tarihini al
                string openDate = slotInfo.saveDate; // Açılış tarihi
                string lastSaveDate = GetLastSaveDate(slotInfo.saveSlot); // Last save tarihi
                
                // Buton text'ini ayarla - Açılış tarihi ve Last save tarihi
                Text buttonText = button.GetComponentInChildren<Text>();
                TMPro.TextMeshProUGUI tmpText = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                
                string displayText = $"Açılış: {openDate}\nSon Kayıt: {lastSaveDate}";
                
                if (buttonText != null)
                {
                    buttonText.text = displayText;
                }
                else if (tmpText != null)
                {
                    tmpText.text = displayText;
                }
                
                // Buton click event'ini ayarla
                string saveSlot = slotInfo.saveSlot; // Closure için kopyala
                button.onClick.AddListener(() => OnLoadSlotSelected(saveSlot));
            }
            else
            {

                Text buttonText = button.GetComponentInChildren<Text>();
                TMPro.TextMeshProUGUI tmpText = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();

                string displayText = "Empty";
                
                if (buttonText != null)
                {
                    buttonText.text = displayText;
                }
                else if (tmpText != null)
                {
                    tmpText.text = displayText;
                }
            }
        }
        
        if (saveSlots.Count == 0)
        {
            Debug.Log("📂 Kayıtlı oyun bulunamadı");
        }
        else
        {
            Debug.Log($"📂 {saveSlots.Count} kayıt bulundu, en yeni {maxSlots} tanesi gösteriliyor");
        }
    }
    
    /// <summary>
    /// Belirli bir kayıt slot'unun last save tarihini al
    /// </summary>
    private string GetLastSaveDate(string saveSlot)
    {
        string dungeonDatabasePath = Path.Combine(GetSaveFolderPath(), $"{DUNGEON_DATABASE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
        
        if (!File.Exists(dungeonDatabasePath))
        {
            return "Bilinmiyor";
        }
        
        try
        {
            string jsonData = File.ReadAllText(dungeonDatabasePath);
            DungeonDatabase dungeonDatabase = JsonUtility.FromJson<DungeonDatabase>(jsonData);
            
            if (dungeonDatabase != null && !string.IsNullOrEmpty(dungeonDatabase.lastUpdateDate))
            {
                return dungeonDatabase.lastUpdateDate;
            }
            
            // Eğer lastUpdateDate yoksa SaveSlot metadata'dan saveDate'i al
            string saveSlotPath = Path.Combine(GetSaveFolderPath(), $"{SAVE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
            if (File.Exists(saveSlotPath))
            {
                string saveSlotJson = File.ReadAllText(saveSlotPath);
                SaveData saveData = JsonUtility.FromJson<SaveData>(saveSlotJson);
                return saveData != null ? saveData.saveDate : "Bilinmiyor";
            }
            
            return "Bilinmiyor";
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Last save tarihi okunamadı: {e.Message}");
            return "Bilinmiyor";
        }
    }
    
    /// <summary>
    /// Kayıt slot'u seçildiğinde
    /// </summary>
    private void OnLoadSlotSelected(string saveSlot)
    {
        // Seçilen kayıt dosyasını yükle
        LoadSaveSlot(saveSlot);
        
        // Load panelini kapat
        CloseLoadPanel();
        
        // GameScene'e geç
        Time.timeScale = 1f;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        SceneManager.LoadScene(gameSceneName);
        
        Debug.Log($"📂 Kayıt yüklendi ve GameScene'e geçildi: {saveSlot}");
    }
    
    /// <summary>
    /// Tüm kayıt slot'larını al
    /// </summary>
    private List<SaveSlotInfo> GetAllSaveSlots()
    {
        List<SaveSlotInfo> saveSlots = new List<SaveSlotInfo>();
        string saveFolderPath = GetSaveFolderPath();
        
        if (!Directory.Exists(saveFolderPath))
        {
            return saveSlots;
        }
        
        // Tüm kayıt dosyalarını bul (sadece SaveSlot dosyaları)
        string[] files = Directory.GetFiles(saveFolderPath, $"{SAVE_FILE_PREFIX}*{SAVE_FILE_EXTENSION}");
        
        foreach (string filePath in files)
        {
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                string saveSlot = fileName.Replace(SAVE_FILE_PREFIX, "");
                
                // SaveSlot metadata dosyasını oku
                string jsonData = File.ReadAllText(filePath);
                SaveData saveData = JsonUtility.FromJson<SaveData>(jsonData);
                
                if (saveData != null)
                {
                    saveSlots.Add(new SaveSlotInfo
                    {
                        saveSlot = saveSlot,
                        saveName = saveData.saveName,
                        saveDate = saveData.saveDate
                    });
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"❌ Kayıt dosyası okunamadı: {filePath} - {e.Message}");
            }
        }
        
        // Tarihe göre sırala (en yeni en üstte)
        saveSlots = saveSlots.OrderByDescending(s => s.saveDate).ToList();
        
        return saveSlots;
    }
    
    /// <summary>
    /// En son kaydedilen dosyayı al
    /// </summary>
    private string GetLastSaveFile()
    {
        string lastSaveFilePath = Path.Combine(GetSaveFolderPath(), LAST_SAVE_FILE);
        
        if (File.Exists(lastSaveFilePath))
        {
            try
            {
                string jsonData = File.ReadAllText(lastSaveFilePath);
                LastSaveInfo lastSave = JsonUtility.FromJson<LastSaveInfo>(jsonData);
                
                if (lastSave != null && !string.IsNullOrEmpty(lastSave.lastSaveSlot))
                {
                    return lastSave.lastSaveSlot;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"❌ LastSave dosyası okunamadı: {e.Message}");
            }
        }
        
        // Eğer LastSave dosyası yoksa, en son değiştirilen dosyayı bul
        List<SaveSlotInfo> saveSlots = GetAllSaveSlots();
        if (saveSlots.Count > 0)
        {
            return saveSlots[0].saveSlot; // En yeni kayıt
        }
        
        return "";
    }
    
    /// <summary>
    /// Yeni kayıt slot numarası oluştur (1, 2, 3...)
    /// </summary>
    private string GenerateNewSaveSlotName()
    {
        string saveFolderPath = GetSaveFolderPath();
        
        if (!Directory.Exists(saveFolderPath))
        {
            return "1"; // İlk kayıt
        }
        
        // Mevcut kayıt dosyalarını bul
        string[] files = Directory.GetFiles(saveFolderPath, $"{SAVE_FILE_PREFIX}*{SAVE_FILE_EXTENSION}");
        
        if (files.Length == 0)
        {
            return "1"; // İlk kayıt
        }
        
        // En yüksek numarayı bul
        int maxNumber = 0;
        foreach (string filePath in files)
        {
            string fileName = Path.GetFileNameWithoutExtension(filePath);
            string numberStr = fileName.Replace(SAVE_FILE_PREFIX, "");
            
            if (int.TryParse(numberStr, out int number))
            {
                if (number > maxNumber)
                {
                    maxNumber = number;
                }
            }
        }
        
        // Bir sonraki numarayı döndür
        return (maxNumber + 1).ToString();
    }
    
    /// <summary>
    /// Oyun verilerini kaydet (public - dışarıdan çağrılabilir)
    /// Eğer currentSaveSlot varsa onu kullanır, yoksa yeni oluşturur
    /// </summary>
    public void SaveGame()
    {
        // Eğer currentSaveSlot yoksa, yeni oluştur
        if (string.IsNullOrEmpty(currentSaveSlot))
        {
            currentSaveSlot = GenerateNewSaveSlotName();
            Debug.Log($"📝 Yeni kayıt slot'u oluşturuldu: {currentSaveSlot}");
        }
        
        // Oyun verilerini kaydet
        SaveGameData(currentSaveSlot);
    }
    
    /// <summary>
    /// Oyun verilerini kaydet (belirli bir slot'a) - 3 ayrı dosya olarak
    /// </summary>
    private void SaveGameData(string saveSlot)
    {
        if (GameManager.Instance == null || DungeonManager.Instance == null)
        {
            Debug.LogWarning("⚠️ GameManager veya DungeonManager bulunamadı!");
            return;
        }
        
        string saveFolderPath = GetSaveFolderPath();
        
        try
        {
            // 1. SaveSlot metadata dosyası
            SaveData saveData = new SaveData();
            saveData.saveSlot = saveSlot;
            saveData.saveName = $"Kayıt {saveSlot}";
            saveData.saveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            
            string saveSlotJson = JsonUtility.ToJson(saveData, true);
            string saveSlotPath = Path.Combine(saveFolderPath, $"{SAVE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
            File.WriteAllText(saveSlotPath, saveSlotJson);
            
            // 2. GameState dosyası
            GameState gameState = GameManager.Instance.GetGameState();
            string gameStateJson = JsonUtility.ToJson(gameState, true);
            string gameStatePath = Path.Combine(saveFolderPath, $"{GAME_STATE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
            File.WriteAllText(gameStatePath, gameStateJson);
            
            // 3. DungeonDatabase dosyası
            DungeonDatabase dungeonDatabase = DungeonManager.Instance.GetDungeonDatabase();
            dungeonDatabase.lastUpdateDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string dungeonDatabaseJson = JsonUtility.ToJson(dungeonDatabase, true);
            string dungeonDatabasePath = Path.Combine(saveFolderPath, $"{DUNGEON_DATABASE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
            File.WriteAllText(dungeonDatabasePath, dungeonDatabaseJson);
            
            Debug.Log($"💾 Oyun kaydedildi (Slot {saveSlot}): SaveSlot, GameState, DungeonDatabase");
            
            // En son kayıt bilgisini güncelle
            SaveLastSaveInfo(saveSlot);
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Oyun kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// En son kayıt bilgisini kaydet
    /// </summary>
    private void SaveLastSaveInfo(string saveSlot)
    {
        LastSaveInfo lastSave = new LastSaveInfo();
        lastSave.lastSaveSlot = saveSlot;
        lastSave.lastSaveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        
        string jsonData = JsonUtility.ToJson(lastSave, true);
        string lastSaveFilePath = Path.Combine(GetSaveFolderPath(), LAST_SAVE_FILE);
        
        try
        {
            File.WriteAllText(lastSaveFilePath, jsonData);
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ LastSave bilgisi kaydedilirken hata: {e.Message}");
        }
    }
    
    /// <summary>
    /// Kayıt slot'unu yükle - 3 ayrı dosyadan
    /// </summary>
    private void LoadSaveSlot(string saveSlot)
    {
        string saveFolderPath = GetSaveFolderPath();
        
        // 1. SaveSlot metadata dosyası
        string saveSlotPath = Path.Combine(saveFolderPath, $"{SAVE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
        
        // 2. GameState dosyası
        string gameStatePath = Path.Combine(saveFolderPath, $"{GAME_STATE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
        
        // 3. DungeonDatabase dosyası
        string dungeonDatabasePath = Path.Combine(saveFolderPath, $"{DUNGEON_DATABASE_FILE_PREFIX}{saveSlot}{SAVE_FILE_EXTENSION}");
        
        if (!File.Exists(saveSlotPath) || !File.Exists(gameStatePath) || !File.Exists(dungeonDatabasePath))
        {
            Debug.LogError($"❌ Kayıt dosyaları bulunamadı! Slot: {saveSlot}");
            return;
        }
        
        try
        {
            // SaveSlot metadata'yı oku
            string saveSlotJson = File.ReadAllText(saveSlotPath);
            SaveData saveData = JsonUtility.FromJson<SaveData>(saveSlotJson);
            
            // GameState'i oku
            string gameStateJson = File.ReadAllText(gameStatePath);
            GameState gameState = JsonUtility.FromJson<GameState>(gameStateJson);
            
            // DungeonDatabase'i oku
            string dungeonDatabaseJson = File.ReadAllText(dungeonDatabasePath);
            DungeonDatabase dungeonDatabase = JsonUtility.FromJson<DungeonDatabase>(dungeonDatabaseJson);
            
            if (gameState == null || dungeonDatabase == null)
            {
                Debug.LogError("❌ Kayıt dosyaları boş veya geçersiz!");
                return;
            }
            
            // SaveData objesini oluştur (geriye dönük uyumluluk için)
            if (saveData == null)
            {
                saveData = new SaveData();
                saveData.saveSlot = saveSlot;
            }
            saveData.gameState = gameState;
            saveData.dungeonDatabase = dungeonDatabase;
            
            // Eğer Instance'lar hazırsa direkt yükle
            if (GameManager.Instance != null && DungeonManager.Instance != null)
            {
                GameManager.Instance.SetGameState(gameState);
                DungeonManager.Instance.SetDungeonDatabase(dungeonDatabase);
                currentSaveSlot = saveSlot;
                Debug.Log($"📂 Kayıt yüklendi (Slot {saveSlot}): GameState, DungeonDatabase");
            }
            else
            {
                // Instance'lar hazır değilse, static değişkende sakla ve sahne yüklendikten sonra yüklenecek
                PendingSaveData.pendingSaveData = saveData;
                PendingSaveData.pendingSaveSlot = saveSlot;
                Debug.Log($"📂 Kayıt verisi hazırlandı, sahne yüklendikten sonra yüklenecek: {saveSlot}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Kayıt yüklenirken hata: {e.Message}");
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
        string saveSlot = PendingSaveData.pendingSaveSlot;
        
        // GameManager'a yükle
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetGameState(saveData.gameState);
        }
        
        // DungeonManager'a yükle
        if (DungeonManager.Instance != null)
        {
            DungeonManager.Instance.SetDungeonDatabase(saveData.dungeonDatabase);
        }
        
        // PauseManager'da currentSaveSlot'u güncelle
        PauseManager pauseManager = FindObjectOfType<PauseManager>();
        if (pauseManager != null)
        {
            pauseManager.SetCurrentSaveSlot(saveSlot);
        }
        
        // Bekleyen veriyi temizle
        PendingSaveData.pendingSaveData = null;
        PendingSaveData.pendingSaveSlot = "";
        
        Debug.Log($"📂 Bekleyen kayıt yüklendi: {saveSlot}");
    }
}

// Save Data yapıları
[System.Serializable]
public class SaveData
{
    public string saveSlot;
    public string saveName;
    public string saveDate;
    public GameState gameState;
    public DungeonDatabase dungeonDatabase;
}

[System.Serializable]
public class LastSaveInfo
{
    public string lastSaveSlot;
    public string lastSaveDate;
}

[System.Serializable]
public class SaveSlotInfo
{
    public string saveSlot;
    public string saveName;
    public string saveDate;
}

// Bekleyen kayıt verisi için static sınıf
public static class PendingSaveData
{
    public static SaveData pendingSaveData = null;
    public static string pendingSaveSlot = "";
    public static bool shouldStartNewGame = false; // Yeni oyun başlatılacak mı?
}
