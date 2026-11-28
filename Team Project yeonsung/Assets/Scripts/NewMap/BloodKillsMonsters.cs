using UnityEngine;

// 혈류(BloodFlow)에 같이 붙여서, 몬스터 몸이 혈류에 닿으면 죽게 합니다. (팀원 BloodFlow는 플레이어만 죽이므로 고치지 않고 추가)
// 몬스터의 인식 범위·공격 범위 같은 감지용(트리거) 콜라이더는 무시하고, 몸(일반 콜라이더)이 닿을 때만.
[RequireComponent(typeof(BoxCollider2D))]
public class BloodKillsMonsters : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other) { Kill(other); }
    void OnTriggerStay2D(Collider2D other) { Kill(other); }

    static void Kill(Collider2D other)
    {
        if (other == null || other.isTrigger) return;
        EnemyBase e = other.GetComponentInParent<EnemyBase>();
        if (e == null || e.IsDead) return;
        e.NotifyPlayerAttack(99999);   // 진짜 피격·사망 처리를 거침 (사망 애니메이션, 체크포인트 규칙)
    }
}
