using System.Reflection;
using UnityEngine;
using UnityEngine.Video;

// 몬스터 체력 감소와 사망 이벤트를 감지해 전용 사운드를 재생합니다.
public class MonsterDamageDeathSound : MonoBehaviour
{
    private const string HitSoundResourcePath = "사운드/Enemy/몬스터히트";
    private const string DeathSoundResourcePath = "사운드/Enemy/몬스터죽음";

    private static readonly FieldInfo HpField = typeof(EnemyBase).GetField(
        "MonsterCurrentHP", BindingFlags.Instance | BindingFlags.NonPublic);

    private EnemyBase enemy;
    private VideoClip hitSound;
    private VideoClip deathSound;
    private GameObject audioOutputObject;
    private VideoPlayer videoPlayer;
    private AudioSource audioSource;
    private int previousHp = int.MinValue;
    private bool deathSoundPlayed;

    private void Awake()
    {
        enemy = GetComponent<EnemyBase>();
        hitSound = Resources.Load<VideoClip>(HitSoundResourcePath);
        deathSound = Resources.Load<VideoClip>(DeathSoundResourcePath);

        // Keep these effects separate from the Dengue attack sound so overlapping sounds do not cut each other off.
        audioOutputObject = new GameObject("MonsterDamageDeathSoundOutput");
        audioOutputObject.transform.SetParent(transform, false);
        audioSource = audioOutputObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 1f;

        videoPlayer = audioOutputObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.renderMode = VideoRenderMode.APIOnly;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, audioSource);

        if (hitSound == null)
            Debug.LogWarning("Monster hit sound VideoClip was not found at Resources/" + HitSoundResourcePath, this);
        if (deathSound == null)
            Debug.LogWarning("Monster death sound VideoClip was not found at Resources/" + DeathSoundResourcePath, this);
    }

    private void OnEnable()
    {
        if (enemy == null) enemy = GetComponent<EnemyBase>();
        if (enemy != null)
        {
            enemy.Died += OnEnemyDied;
            deathSoundPlayed = enemy.IsDead;
            previousHp = ReadHp();
        }
    }

    private void OnDisable()
    {
        if (enemy != null) enemy.Died -= OnEnemyDied;
        if (videoPlayer != null) videoPlayer.Stop();
        if (audioSource != null) audioSource.Stop();
    }

    private void LateUpdate()
    {
        if (enemy == null) return;

        int currentHp = ReadHp();
        if (previousHp != int.MinValue && currentHp < previousHp)
        {
            if (currentHp <= 0)
                PlayDeathSoundOnce();
            else
                PlaySound(hitSound);
        }

        previousHp = currentHp;
    }

    private int ReadHp()
    {
        if (enemy == null || HpField == null) return int.MinValue;
        return (int)HpField.GetValue(enemy);
    }

    private void OnEnemyDied(EnemyBase _) => PlayDeathSoundOnce();

    private void PlayDeathSoundOnce()
    {
        if (deathSoundPlayed) return;
        deathSoundPlayed = true;
        PlaySound(deathSound);
    }

    private void PlaySound(VideoClip clip)
    {
        if (clip == null || videoPlayer == null || audioSource == null) return;

        videoPlayer.Stop();
        audioSource.Stop();
        videoPlayer.clip = clip;
        videoPlayer.time = 0;
        videoPlayer.Play();
    }
}