using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    private AudioSource audioSource;
    private AudioSource bgmSource;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.42f;

    private void Awake()
    {
        // 중복 사운드 매니저 제거
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 씬이 바뀌어도 유지
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        EnsureBgmSource();
    }

    private void EnsureBgmSource()
    {
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
        }

        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.volume = bgmVolume;
        bgmSource.spatialBlend = 0f;
    }

    // 공격, 피격, 버튼 클릭 등의 효과음
    public void PlaySE(AudioClip clip)
    {
        PlaySE(clip, 1f);
    }

    public void PlaySE(AudioClip clip, float volumeScale)
    {
        if (clip == null)
        {
            Debug.LogWarning(
                "SoundManager: 효과음이 연결되지 않았습니다.", this);
            return;
        }

        audioSource.PlayOneShot(clip, volumeScale);
    }

    // 클리어, 게임오버 등의 일회성 음악
    public void PlayME(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning(
                "SoundManager: 음악이 연결되지 않았습니다.", this);
            return;
        }

        audioSource.clip = clip;
        audioSource.loop = false;
        audioSource.Play();
    }

    // Starts or replaces looping background music.
    public void PlayBGM(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("SoundManager: BGM clip is not assigned.", this);
            return;
        }

        EnsureBgmSource();

        if (bgmSource.clip == clip && bgmSource.isPlaying)
        {
            return;
        }

        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.volume = bgmVolume;
        bgmSource.Play();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
