using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Manages dynamic crossfading background music:
/// - Calm Harbor theme in Menu / Dock / Shop
/// - Distinct per-level stereo soundtrack for each of the 5 crossings (Levels 1..5)
/// - 10 distinct sound effects routed through AudioMixer.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private AudioMixer mixer;
    private AudioSource harborMusicSource;
    private AudioSource sailingMusicSource;
    private AudioSource sfxSource;

    private AudioClip musicHarbor;
    private AudioClip musicSailingFallback;
    private readonly AudioClip[] levelMusicClips = new AudioClip[10];

    private AudioClip sfxLaunch;
    private AudioClip sfxCoin;
    private AudioClip sfxTide;
    private AudioClip sfxImpact;
    private AudioClip sfxUpgrade;
    private AudioClip sfxClick;
    private AudioClip sfxWin;
    private AudioClip sfxLose;
    private AudioClip sfxJump;
    private AudioClip sfxBomb;

    private bool sailingMode;
    private float sailingBlend; // 0 = harbor theme, 1 = active level track
    private int currentLevelNum = 1;

    public float MasterVolume { get; private set; } = 0.9f;
    public float MusicVolume { get; private set; } = 0.75f;
    public float SFXVolume { get; private set; } = 0.9f;

    public void Initialize(SaveData save)
    {
        Instance = this;

        var theme = BreakwaterAssetTheme.Load();

        mixer = Resources.Load<AudioMixer>("Audio/BreakwaterMixer");
        musicHarbor = (theme != null && theme.menuMusicClip != null)
            ? theme.menuMusicClip
            : Resources.Load<AudioClip>("Audio/music_harbor");

        musicSailingFallback = (theme != null && theme.sailingMusicClip != null)
            ? theme.sailingMusicClip
            : Resources.Load<AudioClip>("Audio/music_sailing");

        // Load distinct soundtrack for each level (Levels 1..10)
        for (int i = 0; i < levelMusicClips.Length; i++)
        {
            AudioClip overrideClip = (theme != null && theme.levelMusicClips != null && i < theme.levelMusicClips.Length)
                ? theme.levelMusicClips[i]
                : null;
            levelMusicClips[i] = overrideClip != null
                ? overrideClip
                : Resources.Load<AudioClip>($"Audio/music_level_{i + 1:00}");
        }

        sfxLaunch = Resources.Load<AudioClip>("Audio/sfx_launch");
        sfxCoin = Resources.Load<AudioClip>("Audio/sfx_coin");
        sfxTide = Resources.Load<AudioClip>("Audio/sfx_tide");
        sfxImpact = Resources.Load<AudioClip>("Audio/sfx_impact");
        sfxUpgrade = Resources.Load<AudioClip>("Audio/sfx_upgrade");
        sfxClick = Resources.Load<AudioClip>("Audio/sfx_click");
        sfxWin = Resources.Load<AudioClip>("Audio/sfx_win");
        sfxLose = Resources.Load<AudioClip>("Audio/sfx_lose");
        sfxJump = Resources.Load<AudioClip>("Audio/sfx_jump");
        sfxBomb = Resources.Load<AudioClip>("Audio/sfx_bomb");

        harborMusicSource = gameObject.AddComponent<AudioSource>();
        harborMusicSource.loop = true;
        harborMusicSource.playOnAwake = false;

        sailingMusicSource = gameObject.AddComponent<AudioSource>();
        sailingMusicSource.loop = true;
        sailingMusicSource.playOnAwake = false;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;

        if (mixer != null)
        {
            var musicGroups = mixer.FindMatchingGroups("Music");
            if (musicGroups.Length > 0)
            {
                harborMusicSource.outputAudioMixerGroup = musicGroups[0];
                sailingMusicSource.outputAudioMixerGroup = musicGroups[0];
            }

            var sfxGroups = mixer.FindMatchingGroups("SFX");
            if (sfxGroups.Length > 0) sfxSource.outputAudioMixerGroup = sfxGroups[0];
        }

        if (save != null)
        {
            ApplyVolumes(save.masterVolume, save.musicVolume, save.sfxVolume);
        }
        else
        {
            ApplyVolumes(0.9f, 0.75f, 0.9f);
        }

        PlayMusic();
    }

    public void SetLevelMusic(int levelNumber)
    {
        currentLevelNum = Mathf.Clamp(levelNumber, 1, levelMusicClips.Length);
        AudioClip desired = GetClipForLevel(currentLevelNum);
        if (sailingMusicSource != null && desired != null && sailingMusicSource.clip != desired)
        {
            sailingMusicSource.clip = desired;
            sailingMusicSource.time = 0f;
            if (sailingMode) sailingMusicSource.Play();
        }
    }

    public void SetSailingMode(bool isSailing, int levelNumber = -1)
    {
        if (levelNumber > 0)
        {
            currentLevelNum = Mathf.Clamp(levelNumber, 1, levelMusicClips.Length);
        }
        sailingMode = isSailing;

        AudioClip desired = GetClipForLevel(currentLevelNum);
        if (isSailing && sailingMusicSource != null && desired != null)
        {
            if (sailingMusicSource.clip != desired)
            {
                sailingMusicSource.clip = desired;
                sailingMusicSource.time = 0f;
                sailingMusicSource.Play();
            }
            else if (!sailingMusicSource.isPlaying)
            {
                sailingMusicSource.Play();
            }
        }
    }

    private AudioClip GetClipForLevel(int levelNumber)
    {
        int idx = Mathf.Clamp(levelNumber - 1, 0, levelMusicClips.Length - 1);
        return levelMusicClips[idx] != null ? levelMusicClips[idx] : musicSailingFallback;
    }

    private void Update()
    {
        float target = (sailingMode && GetClipForLevel(currentLevelNum) != null) ? 1f : 0f;
        if (!Mathf.Approximately(sailingBlend, target))
        {
            sailingBlend = Mathf.MoveTowards(sailingBlend, target, Time.unscaledDeltaTime * 1.15f);
            UpdateMusicSourceVolumes();
        }
    }

    public void ApplyVolumes(float master, float music, float sfx)
    {
        MasterVolume = Mathf.Clamp01(master);
        MusicVolume = Mathf.Clamp01(music);
        SFXVolume = Mathf.Clamp01(sfx);

        if (mixer != null)
        {
            mixer.SetFloat("MasterVolume", ToDecibels(MasterVolume));
            mixer.SetFloat("MusicVolume", ToDecibels(MusicVolume));
            mixer.SetFloat("SFXVolume", ToDecibels(SFXVolume));
        }

        UpdateMusicSourceVolumes();

        if (sfxSource != null)
        {
            sfxSource.volume = mixer == null ? MasterVolume * SFXVolume : 1f;
        }
    }

    private void UpdateMusicSourceVolumes()
    {
        float baseVol = 0.74f * (mixer == null ? MasterVolume * MusicVolume : 1f);
        if (harborMusicSource != null)
        {
            harborMusicSource.volume = baseVol * (1f - sailingBlend);
        }
        if (sailingMusicSource != null)
        {
            sailingMusicSource.volume = baseVol * sailingBlend;
        }
    }

    public void PlayMusic()
    {
        if (harborMusicSource != null && musicHarbor != null)
        {
            if (harborMusicSource.clip != musicHarbor) harborMusicSource.clip = musicHarbor;
            if (!harborMusicSource.isPlaying) harborMusicSource.Play();
        }
        AudioClip lvlClip = GetClipForLevel(currentLevelNum);
        if (sailingMusicSource != null && lvlClip != null)
        {
            if (sailingMusicSource.clip != lvlClip) sailingMusicSource.clip = lvlClip;
            if (!sailingMusicSource.isPlaying) sailingMusicSource.Play();
        }
        UpdateMusicSourceVolumes();
    }

    public void PlayLaunch() => PlaySFX(sfxLaunch, 1f);
    public void PlayCoin(int streak = 0) => PlaySFX(sfxCoin, 1f + Mathf.Min(streak, 6) * 0.04f);
    public void PlayTide(bool high) => PlaySFX(sfxTide, high ? 1.12f : 0.88f);
    public void PlayImpact() => PlaySFX(sfxImpact, Random.Range(0.92f, 1.08f));
    public void PlayUpgrade() => PlaySFX(sfxUpgrade, 1f);
    public void PlayClick() => PlaySFX(sfxClick, Random.Range(0.96f, 1.04f));
    public void PlayWin() => PlaySFX(sfxWin, 1f);
    public void PlayLose() => PlaySFX(sfxLose, 1f);
    public void PlayJump() => PlaySFX(sfxJump, 1f);
    public void PlayBomb() => PlaySFX(sfxBomb, 1f);

    private void PlaySFX(AudioClip clip, float pitch)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip);
    }

    private static float ToDecibels(float linear)
    {
        if (linear <= 0.0001f) return -80f;
        return Mathf.Log10(linear) * 20f;
    }
}
