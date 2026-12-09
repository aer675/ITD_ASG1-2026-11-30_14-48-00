using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum SfxType
{
    Click,
    IngredientTap,
    Pour,
    Clear,
    Success,
    Fail,
    Voucher,
    StationAppear,
    Error
}

/// <summary>
/// Persistent audio + haptics helper. Put ONE in ARGameScene (and optionally LoginScene too,
/// duplicates destroy themselves). Call from anywhere: AudioManager.PlaySfx(SfxType.Success);
/// Automatically adds a click sound to every UI Button in each loaded scene.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources (auto-created if left empty)")]
    public AudioSource sfxSource;
    public AudioSource musicSource;

    [Header("SFX Clips")]
    public AudioClip clickClip;
    public AudioClip ingredientTapClip;
    public AudioClip pourClip;
    public AudioClip clearClip;
    public AudioClip successClip;
    public AudioClip failClip;
    public AudioClip voucherClip;
    public AudioClip stationAppearClip;
    public AudioClip errorClip;

    [Header("Music")]
    public AudioClip backgroundMusic;
    [Range(0f, 1f)] public float musicVolume = 0.25f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("Haptics")]
    public bool enableHaptics = true;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();

        sfxSource.playOnAwake = false;
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = musicVolume;

        if (backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.Play();
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        if (Instance != this) return;
        HookAllButtons();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HookAllButtons();
    }

    // Static handler so duplicate/destroyed managers never leave dead listeners behind.
    private static void OnAnyButtonClicked()
    {
        PlaySfx(SfxType.Click);
    }

    private static void HookAllButtons()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button b in buttons)
        {
            b.onClick.RemoveListener(OnAnyButtonClicked); // prevents double-hooking
            b.onClick.AddListener(OnAnyButtonClicked);
        }
    }

    // ---------------- Public API ----------------

    public static void PlaySfx(SfxType type)
    {
        if (Instance == null || Instance.sfxSource == null) return;

        AudioClip clip = Instance.GetClip(type);
        if (clip != null)
        {
            Instance.sfxSource.PlayOneShot(clip, Instance.sfxVolume);
        }
    }

    // Short phone vibration (no-op in the Editor).
    public static void Haptic()
    {
        if (Instance != null && Instance.enableHaptics)
        {
            Handheld.Vibrate();
        }
    }

    private AudioClip GetClip(SfxType type)
    {
        switch (type)
        {
            case SfxType.Click:         return clickClip;
            case SfxType.IngredientTap: return ingredientTapClip;
            case SfxType.Pour:          return pourClip;
            case SfxType.Clear:         return clearClip;
            case SfxType.Success:       return successClip;
            case SfxType.Fail:          return failClip;
            case SfxType.Voucher:       return voucherClip;
            case SfxType.StationAppear: return stationAppearClip;
            case SfxType.Error:         return errorClip;
            default:                    return null;
        }
    }
}
