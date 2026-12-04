using UnityEngine;
using UnityEngine.SceneManagement;

// 어느 씬에서 시작하더라도 하나만 생성되는 공용 2D 오디오 재생기.
public sealed class GameAudio : MonoBehaviour
{
    private static GameAudio instance;
    private GameAudioSettings settings;
    private AudioSource musicSource;
    private AudioSource effectsSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize() => GetInstance();

    private static GameAudio GetInstance()
    {
        if (instance == null)
            new GameObject(nameof(GameAudio)).AddComponent<GameAudio>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        settings = Resources.Load<GameAudioSettings>("GameAudioSettings");
        musicSource = CreateSource(true);
        effectsSource = CreateSource(false);
        if (settings != null)
        {
            musicSource.volume = settings.musicVolume;
            effectsSource.volume = settings.effectsVolume;
        }
        else
        {
            Debug.LogWarning("GameAudioSettings를 찾을 수 없어 소리를 재생하지 못합니다.");
        }
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
        RefreshMusic();
    }

    private AudioSource CreateSource(bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        return source;
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        // 이전 씬의 효과음이 마을이나 다음 미니게임까지 이어지지 않게 한다.
        effectsSource.Stop();
        RefreshMusic();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RefreshMusic();

    private void RefreshMusic()
    {
        AudioClip clip = null;
        if (settings != null)
        {
            clip = SceneManager.GetActiveScene().name switch
            {
                "startscene" => settings.startMusic,
                "CoreGameplay" => settings.villageMusic,
                "DietMinigame" => settings.dietMusic,
                _ => null
            };
        }
        SetMusic(clip);
    }

    private void SetMusic(AudioClip clip)
    {
        if (musicSource.clip == clip && (clip == null || musicSource.isPlaying)) return;
        musicSource.Stop();
        musicSource.clip = clip;
        if (clip != null) musicSource.Play();
    }

    public static void PlayExerciseMusic()
    {
        if (SceneManager.GetActiveScene().name != "ExerciseMinigame") return;
        var audio = GetInstance();
        if (audio.settings != null) audio.SetMusic(audio.settings.exerciseMusic);
    }

    public static void StopExerciseMusic()
    {
        if (instance == null || instance.settings == null) return;
        if (instance.musicSource.clip == instance.settings.exerciseMusic)
            instance.SetMusic(null);
    }

    private void PlayEffect(AudioClip clip)
    {
        if (clip != null) effectsSource.PlayOneShot(clip);
    }

    public static void PlayFoodAdded()
    {
        var audio = GetInstance();
        if (audio.settings != null) audio.PlayEffect(audio.settings.foodAdded);
    }

    public static void PlaySmallSuccess()
    {
        var audio = GetInstance();
        if (audio.settings != null) audio.PlayEffect(audio.settings.smallSuccess);
    }

    public static void PlayBigSuccess()
    {
        var audio = GetInstance();
        if (audio.settings == null) return;
        // 확인 버튼 효과음이 남아 있으면 정리하고 결과 효과음을 재생한다.
        audio.effectsSource.Stop();
        audio.PlayEffect(audio.settings.bigSuccess);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }
}
