using UnityEngine;

// [12-03 팀원 요청 '속도감'] 떨어질 때만 중력을 조금 더 세게 → 점프가 둥실거리지 않고 탁탁 끊기는 느낌.
// 올라가는 높이(점프 높이)는 그대로라 맵 높이는 그대로 넘을 수 있음. 떨어지는 시간만 짧아짐
// (걷기 6.5 → 7.1로 빨라져서 옆으로 가는 거리는 거의 같음).
// 대쉬·C 공격·넉백·땅 위에서는 손대지 않음. 팀원 PlayerController는 고치지 않음. WorldFx가 플레이어에 붙임.
[DefaultExecutionOrder(100)]   // PlayerController가 속도를 정한 뒤에 더함
public class PlayerFallBoost : MonoBehaviour
{
    [Tooltip("떨어질 때 중력 배수 (1 = 원래대로)")]
    public float fallGravityMultiplier = 1.4f;
    [Tooltip("가장 빨리 떨어지는 속도")]
    public float maxFallSpeed = 22f;

    PlayerController p;
    Rigidbody2D rb;

    void Awake()
    {
        p = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (p == null || rb == null || p.IsDead || !p.enabled) return;
        if (PlayerStateReader.IsBusy(p) || PlayerStateReader.IsGrounded(p)) return;   // 대쉬·공격·C·넉백 중엔 그대로
        if (rb.gravityScale <= 0f || rb.linearVelocity.y >= 0f) return;
        float extra = Physics2D.gravity.y * rb.gravityScale * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
        float vy = Mathf.Max(rb.linearVelocity.y + extra, -maxFallSpeed);
        if (vy < rb.linearVelocity.y) rb.linearVelocity = new Vector2(rb.linearVelocity.x, vy);
    }
}
