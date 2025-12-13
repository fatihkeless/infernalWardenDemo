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

        videoPlayer.loopPointReached += _ => HideUI();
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

    public bool IsPlaying()
    {
        return videoPlayer.isPlaying;
    }
    public bool IsVideoPlaying()
{
    return IsPlaying();
}

    void Update()
    {
        if (!IsPlaying()) return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))
            StopVideo();
    }
}
