using UnityEngine;

public class BossHurtbox : MonoBehaviour
{
    [SerializeField] private BossController owner;
    [SerializeField] private string playerAttackTag = "PlayerAttack";

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (owner == null)
            return;

        if (!other.CompareTag(playerAttackTag))
            return;

        if (other.TryGetComponent<PlayerHitbox>(out var hitbox))
        {
            // [11-30 bug fix] the boss body sensor (BossSensor) also takes this same attack, so one C/X used to hit twice.
            // Share one record: each attack hitbox damages the boss only once.
            if (BossSensor.AlreadyHit(owner, hitbox))
                return;

            int damageValue = hitbox.GiveDamage();

            owner.NotifyPlayerAttack(damageValue);
        }
    }
}