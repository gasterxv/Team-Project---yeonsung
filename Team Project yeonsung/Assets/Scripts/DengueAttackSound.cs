using UnityEngine;
using UnityEngine.Video;

// DengueMonster의 공격 상태가 시작될 때 뎅기 공격 사운드를 재생합니다.
public class DengueAttackSound : MonoBehaviour
{
    private const string AttackSoundResourcePath = "사운드/Enemy/뎅기공격";
    private const float AttackSignalGain = 1.5f;

    [SerializeField, Range(0f, 1f)] private float attackVolume = 1f;

    private EnemyBase enemy;
    private AudioSource audioSource;
    private VideoPlayer videoPlayer;
    private bool wasAttacking;

    private void Awake()
    {
        enemy = GetComponent<EnemyBase>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = attackVolume;

        videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null) videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.renderMode = VideoRenderMode.APIOnly;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, audioSource);
        videoPlayer.clip = Resources.Load<VideoClip>(AttackSoundResourcePath);

        if (videoPlayer.clip == null)
        {
            Debug.LogWarning("Dengue attack sound VideoClip was not found at Resources/" + AttackSoundResourcePath, this);
        }
    }

    private void Update()
    {
        if (enemy == null) return;

        bool isAttacking = enemy.CurrentState == EnemyBase.MonsterState.Attack;
        if (isAttacking && !wasAttacking)
        {
            PlayAttackSound();
        }

        wasAttacking = isAttacking;
    }

    private void PlayAttackSound()
    {
        if (videoPlayer == null || videoPlayer.clip == null) return;

        videoPlayer.Stop();
        audioSource.Stop();
        audioSource.volume = attackVolume;
        videoPlayer.time = 0;
        videoPlayer.Play();
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        // Amplify the MOV audio signal itself because AudioSource.volume is already at its maximum.
        for (int i = 0; i < data.Length; i++)
        {
            float sample = data[i] * AttackSignalGain;
            float magnitude = sample < 0f ? -sample : sample;
            if (magnitude > 0.9f)
            {
                float excess = magnitude - 0.9f;
                magnitude = 0.9f + 0.1f * (excess / (excess + 0.1f));
                sample = sample < 0f ? -magnitude : magnitude;
            }
            data[i] = sample;
        }
    }
    private void OnDisable()
    {
        if (videoPlayer != null) videoPlayer.Stop();
        if (audioSource != null) audioSource.Stop();
        wasAttacking = false;
    }
}