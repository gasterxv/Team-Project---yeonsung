using System.Collections;
using System.Reflection;
using UnityEngine;

// 플레이어 이펙트 (11-29, 속도감 위주). WorldFx가 플레이어에 자동으로 붙임. PlayerController는 안 고치고 상태만 읽음.
// 걷기 발 먼지 / 급하게 방향 바꾸기 / 점프 먼지 / 착지 파편 / 대쉬 바람·잔상 / X 공격 번개 / C 특수공격(모임·꼬리·충격파)
// 맞을 때 번쩍·조각·멈칫 / 회복(F) 빛 모임 → 퍼짐(취소되면 흩어짐)
public class PlayerFx : MonoBehaviour
{
    PlayerController p;
    Rigidbody2D rb;
    SpriteRenderer sr;
    Collider2D body;
    NanoCapsuleUse capsule;
    static readonly FieldInfo HealingField = typeof(NanoCapsuleUse).GetField("HealPotion", BindingFlags.Instance | BindingFlags.NonPublic);

    bool wasGrounded = true, wasDashing, wasAttacking, wasHealing;
    string lastPhase = "";
    float airTime, peakFall, stepTimer, ghostTimer, healTimer;
    int lastHp = int.MinValue, hpAtHealStart;
    float lastVx;

    void Awake()
    {
        p = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        foreach (Collider2D c in GetComponents<Collider2D>()) if (!c.isTrigger) { body = c; break; }
    }

    Vector2 Feet { get { Bounds b = body != null ? body.bounds : new Bounds(transform.position, Vector3.one); return new Vector2(b.center.x, b.min.y); } }
    Vector2 Center { get { return body != null ? (Vector2)body.bounds.center : (Vector2)transform.position; } }
    float Facing { get { return sr != null && sr.flipX ? -1f : 1f; } }

    bool wasDead;

    void Start()
    {
        // 부활하면서 새로 생긴 플레이어 (게임 시작 직후는 빼고)
        if (Time.timeSinceLevelLoad > 2f) StartCoroutine(RespawnFx());
    }

    // 이단 점프 (DoubleJumpAbility가 부름): 발밑 공중에 바람 고리 + 아래로 바람
    public static void AirJump(PlayerController pl)
    {
        PlayerFx fx = pl != null ? pl.GetComponent<PlayerFx>() : null;
        if (fx == null) return;
        Vector2 f = fx.Feet;
        GameFx.RingWave(f, 0.3f, 1.6f, 0.25f, new Color(0.8f, 0.97f, 1f, 0.85f), 0.3f);
        GameFx.RingWave(f + new Vector2(0f, -0.15f), 0.2f, 1.1f, 0.3f, new Color(0.55f, 0.9f, 1f, 0.6f), 0.3f);
        GameFx.Wind(f, Vector2.down, 5, 0.1f, 7f, GameFx.PlayerWhite, 1f);
        GameFx.Flash(f, 0.8f, new Color(0.8f, 0.97f, 1f, 0.6f), 0.1f);
    }

    // 죽을 때: 번쩍 → 몸이 조각으로 부서져 흩어짐
    void DeathFx()
    {
        Vector2 c = Center;
        GameFx.Flash(c, 2.5f, new Color(1f, 1f, 1f, 0.95f), 0.18f);
        GameFx.RingWave(c, 0.3f, 3f, 0.35f, GameFx.PlayerCyan);
        for (int i = 0; i < 16; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized;
            Color col = i % 3 == 0 ? GameFx.PlayerCyan : new Color(0.85f, 0.88f, 0.92f);
            GameFx.Emit(GameFx.Chunks[i % GameFx.Chunks.Length], c + d * 0.2f, d * Random.Range(3f, 7f) + Vector2.up * 2f, Random.Range(0.6f, 1f),
                Random.Range(0.12f, 0.22f), 0.05f, col, new Color(col.r, col.g, col.b, 0f), 12f, 0.5f, false, 1f, Random.Range(0f, 360f), Random.Range(-500f, 500f));
        }
        for (int i = 0; i < 10; i++)
            GameFx.Emit(GameFx.Dot, c, Random.insideUnitCircle * 5f, 0.5f, 0.1f, 0.02f, GameFx.PlayerCyan, new Color(0.5f, 0.9f, 1f, 0f), 2f, 2f);
        GameFx.HitStop(0.12f);
        ScreenShake.Shake(0.3f, 0.3f);
    }

    // 부활할 때: 빛 알갱이가 모이고 → 빛 기둥과 함께 나타남
    IEnumerator RespawnFx()
    {
        Vector2 c = Center;
        for (int i = 0; i < 16; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized;
            GameFx.Emit(GameFx.Dot, c + d * 1.8f, -d * 6f, 0.3f, 0.12f, 0.05f, new Color(0.7f, 0.95f, 1f, 0.3f), GameFx.PlayerCyan);
        }
        yield return new WaitForSeconds(0.25f);
        GameFx.Pillar(Feet, 3f, GameFx.PlayerCyan, 1.1f);
        GameFx.Flash(Center, 1.8f, new Color(0.8f, 0.97f, 1f, 0.8f), 0.2f);
        if (sr != null) GameFx.Ghost(sr, new Color(1f, 1f, 1f, 0.8f), 0.3f, false);
    }

    void LateUpdate()
    {
        if (p != null && p.IsDead != wasDead)
        {
            if (p.IsDead) DeathFx();
            else StartCoroutine(RespawnFx());
            wasDead = p.IsDead;
        }
        if (p == null || p.IsDead) { lastHp = int.MinValue; return; }
        float dt = Time.deltaTime;
        bool grounded = PlayerStateReader.IsGrounded(p);
        bool dashing = PlayerStateReader.IsDashing(p);
        bool attacking = PlayerStateReader.IsAttacking(p);
        string phase = PlayerStateReader.SpecialPhaseName(p);
        Vector2 v = rb != null ? rb.linearVelocity : Vector2.zero;

        // ---------- 걷기 · 방향 바꾸기 ----------
        if (grounded && !dashing && phase == "" && Mathf.Abs(v.x) > 1.2f)
        {
            stepTimer -= dt;
            if (stepTimer <= 0f)
            {
                // [12-03 속도감] 발밑 먼지를 더 자주·더 크게, 뒤로 차고 나가는 느낌
                stepTimer = 0.12f;
                GameFx.Dust(Feet + new Vector2(-Mathf.Sign(v.x) * 0.2f, 0f), 3, -Mathf.Sign(v.x), 2f, 0.36f);
            }
            if (Mathf.Abs(lastVx) > 2f && Mathf.Sign(lastVx) != Mathf.Sign(v.x))
                GameFx.Dust(Feet, 4, Mathf.Sign(lastVx), 2.5f, 0.35f);   // 미끄러지며 방향 전환
        }
        else stepTimer = 0.05f;
        lastVx = v.x;

        // ---------- 점프 · 착지 ----------
        if (!grounded) { airTime += dt; peakFall = Mathf.Max(peakFall, -v.y); }
        if (wasGrounded && !grounded && v.y > 2f && phase == "")
        {
            GameFx.Dust(Feet, 6, 0f, 2.2f, 0.32f);
            GameFx.RingWave(Feet, 0.2f, 1.1f, 0.2f, new Color(1f, 1f, 1f, 0.45f), 0.25f);
        }
        if (!wasGrounded && grounded && airTime > 0.12f && phase == "")
        {
            float power = Mathf.Clamp01((peakFall - 4f) / 14f);
            // [12-03 속도감] 착지 먼지를 양옆으로 더 튀게 + 납작한 고리
            GameFx.Dust(Feet, 7 + Mathf.RoundToInt(power * 5f), 0f, 2.6f + power * 2.5f, 0.38f + power * 0.15f);
            GameFx.Debris(Feet, 4 + Mathf.RoundToInt(power * 7f), 0.4f + power, 55f);
            GameFx.RingWave(Feet, 0.2f, 1.3f + power, 0.22f, new Color(1f, 1f, 1f, 0.4f), 0.22f);
            if (power > 0.7f) ScreenShake.Shake(0.08f, 0.12f);
        }
        if (grounded) { airTime = 0f; peakFall = 0f; }
        wasGrounded = grounded;

        // ---------- 대쉬: 바람 터짐 + 잔상 + 바람 줄기 ----------
        if (dashing)
        {
            float dir = Mathf.Abs(v.x) > 0.5f ? Mathf.Sign(v.x) : Facing;
            if (!wasDashing)
            {
                // [12-03 속도감] 출발할 때 더 크게: 번쩍 + 긴 바람 줄 + 고리
                GameFx.Flash(Center - new Vector2(dir * 0.3f, 0f), 1.4f, new Color(0.8f, 0.95f, 1f, 0.75f), 0.12f);
                GameFx.Wind(Center - new Vector2(dir * 0.4f, 0f), new Vector2(-dir, 0f), 9, 0.45f, 13f, GameFx.PlayerWhite, 1.8f);
                GameFx.RingWave(Center - new Vector2(dir * 0.2f, 0f), 0.3f, 1.6f, 0.18f, new Color(0.75f, 0.95f, 1f, 0.6f), 0.45f, 90f);
                if (grounded) GameFx.Dust(Feet, 6, -dir, 4f, 0.4f);
            }
            ghostTimer -= dt;
            if (ghostTimer <= 0f)
            {
                // 잔상은 더 진하고 오래, 바람 줄은 더 길게
                ghostTimer = 0.02f;
                GameFx.Ghost(sr, new Color(0.5f, 0.88f, 1f, 0.7f), 0.28f);
                GameFx.Wind(Center - new Vector2(dir * 0.3f, 0f), new Vector2(-dir, 0f), 3, 0.5f, 9f, GameFx.PlayerCyan, 1.4f);
            }
        }
        else ghostTimer = 0f;
        wasDashing = dashing;

        // ---------- X 공격: 휘두르는 궤적 ----------
        if (attacking && !wasAttacking) StartCoroutine(SlashAfter(Mathf.Max(0f, p.attackHitDelay * 0.8f)));
        wasAttacking = attacking;

        // ---------- C 특수공격 ----------
        if (phase != lastPhase)
        {
            if (phase == "Hover")
            {
                // 빛이 몸으로 모임
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized;
                    GameFx.Emit(GameFx.Streak, Center + d * 1.4f, -d * 6f, 0.22f, 0.3f, 0.1f, GameFx.PlayerCyan,
                        new Color(1f, 1f, 1f, 0f), 0f, 0f, true, 3f);
                }
                GameFx.Flash(Center, 1.2f, new Color(0.7f, 0.95f, 1f, 0.6f), 0.25f);
            }
            else if (phase == "Landing") SpecialImpact();
            else if (phase == "" && lastPhase == "Dive") SpecialImpact();   // 착지 단계 없이 끝난 경우
        }
        if (phase == "Dive")
        {
            ghostTimer -= dt;
            if (ghostTimer <= 0f)
            {
                ghostTimer = 0.025f;
                GameFx.Ghost(sr, new Color(0.55f, 0.9f, 1f, 0.5f), 0.16f);
                GameFx.Wind(Center + new Vector2(0f, 0.3f), Vector2.up, 2, 0.05f, 9f, GameFx.PlayerWhite, 1.1f);
            }
        }
        lastPhase = phase;

        // ---------- 맞을 때 ----------
        int hp = p.CurrentHealth;
        if (lastHp != int.MinValue && hp < lastHp)
        {
            GameFx.Flash(Center, 1.6f, new Color(1f, 1f, 1f, 0.9f), 0.1f);
            GameFx.HitSpark(Center, 0.9f, Color.white, GameFx.EnemyRed, 8);
            GameFx.BloodDrops(Center, 6, 5f, new Color(1f, 0.35f, 0.4f));
            GameFx.HitStop(0.08f);
            ScreenShake.Shake(0.12f, 0.15f);
        }

        // ---------- 회복 (F): 1초 동안 빛이 모임 → 퍼짐 / 취소되면 흩어짐 ----------
        if (capsule == null) capsule = GetComponent<NanoCapsuleUse>();
        bool healing = capsule != null && HealingField != null && (bool)HealingField.GetValue(capsule);
        if (healing)
        {
            if (!wasHealing) hpAtHealStart = hp;
            healTimer -= dt;
            if (healTimer <= 0f)
            {
                healTimer = 0.045f;
                Vector2 d = Random.insideUnitCircle.normalized;
                GameFx.Emit(GameFx.Dot, Center + d * Random.Range(1.0f, 1.5f), -d * 3.2f, 0.38f, 0.12f, 0.05f,
                    new Color(0.6f, 1f, 0.9f, 0.2f), GameFx.HealTeal, 0f, 0f);
                GameFx.Emit(GameFx.Soft, Center, Vector2.zero, 0.12f, 0.9f, 1.1f,
                    new Color(0.35f, 1f, 0.85f, 0.12f), new Color(0.35f, 1f, 0.85f, 0f));
            }
        }
        else if (wasHealing)
        {
            if (hp > hpAtHealStart)
            {
                GameFx.Flash(Center, 2f, new Color(0.55f, 1f, 0.9f, 0.7f), 0.2f);
                GameFx.RingWave(Center, 0.3f, 2.2f, 0.35f, GameFx.HealTeal);
                for (int i = 0; i < 12; i++)
                    GameFx.Emit(GameFx.Star, Center + Random.insideUnitCircle * 0.5f, new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(2f, 4.5f)),
                        Random.Range(0.4f, 0.7f), 0.22f, 0.08f, GameFx.HealTeal, new Color(1f, 1f, 1f, 0f), -2f, 2f);
            }
            else
            {
                for (int i = 0; i < 10; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized;
                    GameFx.Emit(GameFx.Dot, Center + d * 0.3f, d * Random.Range(3f, 5f), 0.3f, 0.1f, 0.03f,
                        new Color(0.6f, 0.8f, 0.8f, 0.8f), new Color(0.6f, 0.8f, 0.8f, 0f), 4f, 3f);
                }
            }
        }
        wasHealing = healing;
        lastHp = hp;
    }

    // X 공격 = 번개 (11-29 사용자: 주 공격은 베기가 아니라 번개). 앞으로 지지직 뻗는 번개 줄기 2~3개가 두세 번 깜박이며 바뀜
    IEnumerator SlashAfter(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        float dir = Facing;
        Vector2 from = Center + new Vector2(dir * 0.25f, 0.1f);
        // 번개 끝 = 공격 판정 상자(PlayerCommonAttack)의 앞쪽 끝 조금 안쪽 → 보이는 만큼 맞음
        float hitFront = p.commonHitboxOffset.x + 0.5f;
        if (p.commonHitboxPrefab != null)
        {
            BoxCollider2D hb = p.commonHitboxPrefab.GetComponent<BoxCollider2D>();
            float sx = Mathf.Abs(p.commonHitboxPrefab.transform.localScale.x);
            if (hb != null) hitFront = p.commonHitboxOffset.x + (hb.offset.x + hb.size.x * 0.5f) * sx;
        }
        float tipX = transform.position.x + dir * (hitFront - 0.1f);
        float reach = Mathf.Max(0.8f, Mathf.Abs(tipX - from.x));
        Vector2 tip = from + new Vector2(dir * reach, 0f);
        GameFx.Flash(from, 0.9f, new Color(0.75f, 0.95f, 1f, 0.9f), 0.1f);   // 손끝 번쩍
        GameFx.Flash(tip, 1.3f, new Color(0.55f, 0.85f, 1f, 0.7f), 0.14f);   // 끝 번쩍
        for (int flick = 0; flick < 3; flick++)
        {
            int bolts = flick == 0 ? 3 : 2;
            for (int i = 0; i < bolts; i++)
            {
                Vector2 end = tip + new Vector2(Random.Range(-0.15f, 0.25f) * dir, Random.Range(-0.45f, 0.45f));
                GameFx.Lightning(from, end, i == 0 ? 0.16f : 0.1f, 0.07f, 7, 0.5f, null, null, 1);
            }
            // 끝에서 튀는 전기 불꽃
            for (int k = 0; k < 3; k++)
            {
                Vector2 d = new Vector2(dir * Random.Range(0.3f, 1f), Random.Range(-1f, 1f)).normalized;
                GameFx.Emit(GameFx.Streak, tip, d * Random.Range(6f, 10f), 0.1f, 0.18f, 0.06f, Color.white,
                    new Color(0.5f, 0.85f, 1f, 0f), 0f, 8f, true, 3f);
            }
            yield return new WaitForSeconds(0.045f);
        }
    }

    void SpecialImpact()
    {
        Vector2 f = Feet;
        GameFx.Flash(f + new Vector2(0f, 0.3f), 2.2f, new Color(0.8f, 0.97f, 1f, 0.85f), 0.14f);
        GameFx.RingWave(f, 0.4f, 4.5f, 0.35f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.22f);   // 바닥을 따라 퍼지는 충격파
        GameFx.RingWave(f, 0.3f, 2.8f, 0.28f, new Color(1f, 1f, 1f, 0.8f), 0.3f);
        GameFx.Wind(f + new Vector2(0.4f, 0.15f), Vector2.right, 4, 0.12f, 12f, GameFx.PlayerWhite, 1.3f);
        GameFx.Wind(f + new Vector2(-0.4f, 0.15f), Vector2.left, 4, 0.12f, 12f, GameFx.PlayerWhite, 1.3f);
        GameFx.Debris(f, 14, 1f, 65f);
        GameFx.Dust(f, 8, 0f, 4f, 0.45f);
        ScreenShake.Shake(0.25f, 0.22f);
        GameFx.HitStop(0.05f);
    }
}
