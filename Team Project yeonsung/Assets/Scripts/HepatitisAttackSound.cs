using UnityEngine;

// HepatitisMonster의 공격 상태가 시작될 때 간염 공격 효과음을 재생합니다.
public class HepatitisAttackSound : MonoBehaviour
{
    private const string AttackSoundResourcePath = "사운드/Enemy/간염공격";

    private EnemyBase enemy;
    private AudioClip attackSound;
    private bool wasAttacking;
    private bool warnedMissingSound;

    private void Awake()
    {
        enemy = GetComponent<EnemyBase>();
        attackSound = Resources.Load<AudioClip>(AttackSoundResourcePath);
        if (attackSound == null)
        {
            Debug.LogWarning("Hepatitis attack sound was not found at Resources/" + AttackSoundResourcePath, this);
            warnedMissingSound = true;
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
        if (attackSound == null)
        {
            if (!warnedMissingSound)
            {
                Debug.LogWarning("Hepatitis attack sound could not be loaded.", this);
                warnedMissingSound = true;
            }
            return;
        }

        SoundManager soundManager = SoundManager.Instance;
        if (soundManager == null)
        {
            GameObject soundManagerObject = new GameObject("SoundManager");
            soundManager = soundManagerObject.AddComponent<SoundManager>();
        }

        soundManager.PlaySE(attackSound, 1.5f);
    }
}