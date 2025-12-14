using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

public class VideoManager : MonoBehaviour
{
    public static VideoManager Instance;

    [Header("Video Clips")]
    public VideoClip introVideo;
    public VideoClip chaosEndingVideo;
    public VideoClip kalenEndingVideo;
    public VideoClip khorvarkEndingVideo;

    VideoPlayer videoPlayer;
    RenderTexture renderTexture;

    GameObject videoUI;
    RawImage rawImage;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetupVideoPlayer();
        CreateUI();
    }

    void SetupVideoPlayer()
    {
        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        renderTexture = new RenderTexture(1920, 1080, 0);

        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = renderTexture;
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;

        videoPlayer.loopPointReached += OnVideoFinished;
    }

    void CreateUI()
    {
        videoUI = new GameObject("VideoCanvas");
        DontDestroyOnLoad(videoUI);

        var canvas = videoUI.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        videoUI.AddComponent<CanvasScaler>().uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        videoUI.AddComponent<GraphicRaycaster>();

        var imgObj = new GameObject("VideoImage");
        imgObj.transform.SetParent(videoUI.transform, false);

        rawImage = imgObj.AddComponent<RawImage>();
        rawImage.texture = renderTexture;

        var rt = rawImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        videoUI.SetActive(false);
    }

    public void PlayVideo(VideoClip clip)
    {
        if (clip == null) return;

        Debug.Log($"🎬 PlayVideo çağrıldı: {clip.name}");

        videoUI.SetActive(true);

        videoPlayer.clip = clip;
        videoPlayer.Prepare();
        videoPlayer.prepareCompleted += OnPrepared;
    }

    void OnPrepared(VideoPlayer vp)
    {
        vp.prepareCompleted -= OnPrepared;
        vp.Play();
    }

    // Indicates whether the last PlayAndWait actually started playback
    public bool lastPlayStarted { get; private set; } = false;

    /// <summary>
    /// Plays the clip and waits until it finishes or a timeout occurs.
    /// Sets `lastPlayStarted` true if playback actually started.
    /// Usage: yield return StartCoroutine(VideoManager.Instance.PlayAndWait(clip, 5f));
    /// </summary>
    public IEnumerator PlayAndWait(VideoClip clip, float timeoutSeconds = 10f)
    {
        lastPlayStarted = false;

        if (clip == null)
        {
            Debug.LogWarning("PlayAndWait: clip null");
            yield break;
        }

        PlayVideo(clip);

        float timer = 0f;

        // Wait until video actually starts playing or timeout
        while (!IsPlaying() && timer < timeoutSeconds)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (IsPlaying())
        {
            lastPlayStarted = true;
            // Wait until it stops
            while (IsPlaying())
                yield return null;
        }
        else
        {
            Debug.LogWarning($"PlayAndWait: clip '{clip.name}' did not start within {timeoutSeconds} seconds.");
        }
    }

    public void StopVideo()
    {
        if (!videoPlayer.isPlaying) return;

        videoPlayer.Stop();
        HideUI();
    }

    void HideUI()
    {
        videoUI.SetActive(false);
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        HideUI();

        // Eğer kalen ending oynatıldıysa, oyunu sonlandır / EndOfDemo sahnesine geç
        if (vp != null && vp.clip != null)
        {
            if (vp.clip == kalenEndingVideo)
            {
                Debug.Log("🎬 Kale ending bitti — EndOfDemo sahnesine geçiliyor.");
                // Öncelikle EndOfDemo dene, yoksa MainScene
                try
                {
                    SceneManager.LoadScene("EndOfDemo");
                    return;
                }
                catch { }

                try
                {
                    SceneManager.LoadScene("MainScene");
                    return;
                }
                catch { }
            }
        }
    }

    public bool IsPlaying()
    {
        return videoPlayer.isPlaying;
    }
    public bool IsVideoPlaying()
{
    return IsPlaying();
}

    /// <summary>
    /// Basit isim eşleştirmesi ile tanımlı ending clip'ini oynatır.
    /// Örn: "kalen" → kalenEndingVideo, "chaos" → chaosEndingVideo
    /// </summary>
    public void PlayEndingByName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            Debug.Log("ℹ️ PlayEndingByName: name boş, chaosEndingVideo oynatılıyor.");
            PlayVideo(chaosEndingVideo);
            return;
        }

        string key = name.ToLowerInvariant();
        if (key.Contains("kalen"))
        {
            PlayVideo(kalenEndingVideo);
            return;
        }
        if (key.Contains("khorvark") || key.Contains("khor"))
        {
            PlayVideo(khorvarkEndingVideo);
            return;
        }
        if (key.Contains("chaos"))
        {
            PlayVideo(chaosEndingVideo);
            return;
        }

        // Fallback
        Debug.Log($"ℹ️ PlayEndingByName: bilinmeyen isim '{name}', chaosEndingVideo oynatılıyor.");
        PlayVideo(chaosEndingVideo);
    }

    /// <summary>
    /// Returns a VideoClip by a simple name match (or null if not found)
    /// </summary>
    public VideoClip GetClipByName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string key = name.ToLowerInvariant();
        if (key.Contains("kalen")) return kalenEndingVideo;
        if (key.Contains("khorvark") || key.Contains("khor")) return khorvarkEndingVideo;
        if (key.Contains("chaos")) return chaosEndingVideo;
        return null;
    }

    void Update()
    {
        if (!IsPlaying()) return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))
            StopVideo();
    }
}
