using System.Reflection;
using UnityEngine;

// 몬스터를 움직이는 발판(MovingPlatform)에 태웁니다. (팀원 MovingPlatform은 올라탄 플레이어만 같이 옮기므로 몬스터용으로 추가)
// 발판 위에 서 있는 동안 발판이 움직인 만큼 몬스터도 옮기고, 몬스터의 '처음 자리'(순찰·복귀 기준)도 같이 옮겨서
// 순찰하다 제자리로 돌아오려고 발판 밖으로 걸어 나가지 않게 함. 발판에서 떨어지면(혈류 등) 더 이상 안 옮김.
public class PlatformRider : MonoBehaviour
{
    public MovingPlatform platform;

    static readonly FieldInfo HomeField = typeof(EnemyBase).GetField("homePosition", BindingFlags.Instance | BindingFlags.NonPublic);
    Rigidbody2D body, platformBody;
    Collider2D bodyCollider, platformCollider;
    EnemyBase mob;
    Vector2 lastPlatformPos;

    void Start()
    {
        body = GetComponent<Rigidbody2D>();
        mob = GetComponent<EnemyBase>();
        foreach (Collider2D c in GetComponents<Collider2D>()) if (!c.isTrigger) { bodyCollider = c; break; }
        if (platform != null)
        {
            platformBody = platform.GetComponent<Rigidbody2D>();
            platformCollider = platform.GetComponent<Collider2D>();
            lastPlatformPos = platformBody != null ? platformBody.position : (Vector2)platform.transform.position;
        }
    }

    void FixedUpdate()
    {
        if (platform == null || body == null || mob == null || mob.IsDead) return;
        Vector2 now = platformBody != null ? platformBody.position : (Vector2)platform.transform.position;
        Vector2 delta = now - lastPlatformPos;
        lastPlatformPos = now;
        if (delta == Vector2.zero || !OnPlatform()) return;
        body.position += delta;
        if (HomeField != null) HomeField.SetValue(mob, (Vector2)HomeField.GetValue(mob) + delta);
    }

    // 발판 윗면 위에 서 있는지 (발이 윗면 근처, 가로로 겹침)
    bool OnPlatform()
    {
        if (bodyCollider == null || platformCollider == null) return false;
        Bounds a = bodyCollider.bounds, p = platformCollider.bounds;
        if (a.max.x < p.min.x || a.min.x > p.max.x) return false;
        return Mathf.Abs(a.min.y - p.max.y) < 0.3f;
    }
}
