using System.Collections;
using System.Reflection;
using UnityEngine;

// 보스(혈전 바이러스) 이펙트 (11-29). WorldFx가 보스에 자동으로 붙임. 보스 파일(팀원·CP949)은 안 고치고 상태만 읽음.
// 걸음 착지 쿵 / 패턴1 솟구침 먼지·내려찍기 충격파 / 패턴2 예열 불꽃·돌진 먼지 줄·벽 충돌 파편+스턴 별
// 패턴3 부딪힐 때마다 충격 고리 / 맞을 때 번쩍·불꽃·멈칫 / 죽을 때 여러 번 터지다 크게 펑
public class BossFx : MonoBehaviour
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly FieldInfo PhaseField = typeof(BossController).GetField("phase", F);
    static readonly FieldInfo SpinField = typeof(BossController).GetField("pattern2SpinningUp", F);
    static readonly FieldInfo BodyField = typeof(BossController).GetField("bossBodyCollider", F);
    static readonly FieldInfo SpriteField = typeof(BossController).GetField("spriteRenderer", F);
    static readonly FieldInfo MaxField = typeof(BossController).GetField("maxHP", F);
    static readonly FieldInfo BounceField = typeof(BossController).GetField("pattern3BounceCount", F);
    int lastBounces;
    bool enraged;
    float wispTimer;

    BossController b;
    Rigidbody2D rb;
    Collider2D body;
    SpriteRenderer sr;
    BossController.BossState lastState;
    string lastPhase = "";
    Vector2 lastVel;
    int lastHp;
    float trailTimer;
    bool deathDone;
    Coroutine tint;

    void Awake()
    {
        b = GetComponent<BossController>();
        rb = GetComponent<Rigidbody2D>();
        body = BodyField != null ? BodyField.GetValue(b) as Collider2D : null;
        sr = SpriteField != null ? SpriteField.GetValue(b) as SpriteRenderer : null;
        lastState = b.CurrentState;
        lastHp = b.CurrentHP;
        if (sr != null) baseColor = sr.color;
    }
    Color baseColor = Color.white;

    Bounds Box { get { return body != null ? body.bounds : new Bounds(transform.position, Vector3.one * 2f); } }
    Vector2 Feet { get { Bounds x = Box; return new Vector2(x.center.x, x.min.y); } }

    void LateUpdate()
    {
        if (b == null) return;
        BossController.BossState st = b.CurrentState;
        string phase = PhaseField != null ? PhaseField.GetValue(b).ToString() : "";
        Vector2 v = rb != null ? rb.linearVelocity : Vector2.zero;
        Bounds box = Box;

        // ---------- 죽을 때 ----------
        if (st == BossController.BossState.Death)
        {
            if (BossSplitPhase.IsSplitting(b)) return;   // [12-09] 1페이즈 보스는 터지지 않고 분열 (연출은 BossSplitPhase)
            if (!deathDone) { deathDone = true; GameFx.Run(DeathRoutine(box, PeakTime(b.LastDeathSound), b.LastDeathSound != null ? b.LastDeathSound.name : "(없음)")); }
            return;
        }

        // ---------- 체력 반 이하: 화난 상태 (처음에 크게 번쩍 → 계속 붉은 기운) ----------
        int maxHp = MaxField != null ? (int)MaxField.GetValue(b) : 600;
        bool angry = st != BossController.BossState.Waiting && b.CurrentHP <= maxHp / 2;
        if (angry && !enraged)
        {
            enraged = true;
            GameFx.Flash(box.center, 5f, new Color(1f, 0.3f, 0.3f, 0.85f), 0.25f);
            GameFx.RingWave(box.center, 1f, 9f, 0.5f, new Color(1f, 0.2f, 0.25f, 0.9f));
            GameFx.RingWave(box.center, 0.6f, 6f, 0.4f, new Color(1f, 0.7f, 0.7f, 0.8f));
            ScreenShake.Shake(0.35f, 0.4f);
            GameFx.HitStop(0.08f);
        }
        if (angry)
        {
            wispTimer -= Time.deltaTime;
            if (wispTimer <= 0f)
            {
                wispTimer = 0.07f;
                Vector2 at = new Vector2(Random.Range(box.min.x, box.max.x), Random.Range(box.min.y, box.center.y + box.extents.y * 0.6f));
                GameFx.Emit(GameFx.Soft, at, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(1.2f, 2.5f)), Random.Range(0.5f, 0.8f),
                    Random.Range(0.3f, 0.5f), Random.Range(0.6f, 0.9f), new Color(1f, 0.15f, 0.2f, 0.45f), new Color(0.6f, 0f, 0.1f, 0f), -0.5f, 1f);
            }
        }

        // ---------- 걸음(점프) 그림: 뛰는 단계에 맞춰 (12-01 팀원 요청) ----------
        WalkFrames(st, v);

        // ---------- 걸음(점프) 착지: 쿵 ----------
        if (st == BossController.BossState.Walk && lastVel.y < -2f && v.y > -0.3f)
        {
            GameFx.Dust(Feet, 8, 0f, 3f, 0.6f);
            GameFx.Debris(Feet, 6, 0.4f, 60f);
            ScreenShake.Shake(0.1f, 0.15f);
        }

        // ---------- 패턴 1 ----------
        if (st == BossController.BossState.Pattern1 && phase != lastPhase)
        {
            if (phase == "Active")   // 솟구침
            {
                GameFx.Dust(Feet, 10, 0f, 4f, 0.7f);
                GameFx.RingWave(Feet, 0.5f, 3f, 0.3f, new Color(1f, 0.8f, 0.85f, 0.7f), 0.25f);
                GameFx.Wind(Feet + new Vector2(0f, 0.5f), Vector2.down, 6, 0.8f, 8f, GameFx.FloorDust, 1.2f);
            }
            else if (phase == "Recovery")   // 내려찍기
            {
                Vector2 f = Feet;
                GameFx.Flash(f + new Vector2(0f, 0.5f), 4f, new Color(1f, 0.7f, 0.7f, 0.8f), 0.16f);
                GameFx.RingWave(f, 1f, 8f, 0.45f, new Color(1f, 0.55f, 0.6f, 0.9f), 0.2f);
                GameFx.RingWave(f, 0.8f, 5f, 0.35f, new Color(1f, 1f, 1f, 0.8f), 0.25f);
                GameFx.Debris(f, 24, 1f, 70f);
                GameFx.Dust(f, 12, 0f, 6f, 0.8f);
                GameFx.Wind(f + new Vector2(1f, 0.2f), Vector2.right, 5, 0.15f, 14f, GameFx.FloorDust, 1.6f);
                GameFx.Wind(f + new Vector2(-1f, 0.2f), Vector2.left, 5, 0.15f, 14f, GameFx.FloorDust, 1.6f);
                GameFx.HitStop(0.06f);
            }
        }

        // ---------- 패턴 2 ----------
        if (st == BossController.BossState.Pattern2)
        {
            bool spinning = SpinField != null && (bool)SpinField.GetValue(b);
            float back = -Mathf.Sign(b.FacingDirection);
            trailTimer -= Time.deltaTime;
            if (spinning && trailTimer <= 0f)   // 예열: 바닥 긁는 불꽃·먼지
            {
                trailTimer = 0.06f;
                Vector2 f = Feet + new Vector2(back * box.extents.x * 0.6f, 0.05f);
                GameFx.Dust(f, 2, back, 3f, 0.45f);
                for (int i = 0; i < 2; i++)
                    GameFx.Emit(GameFx.Streak, f, new Vector2(back * Random.Range(4f, 8f), Random.Range(2f, 5f)), 0.2f, 0.2f, 0.08f,
                        new Color(1f, 0.85f, 0.6f), new Color(1f, 0.4f, 0.3f, 0f), 12f, 1f, true, 2.5f);
            }
            if (phase == "Active" && trailTimer <= 0f)   // 돌진: 뒤로 먼지 줄 + 바람
            {
                trailTimer = 0.04f;
                float dir = Mathf.Abs(v.x) > 0.5f ? Mathf.Sign(v.x) : -back;
                GameFx.Dust(Feet - new Vector2(dir * box.extents.x * 0.7f, 0f), 2, -dir, 2f, 0.55f);
                GameFx.Wind((Vector2)box.center - new Vector2(dir * box.extents.x, 0f), new Vector2(-dir, 0f), 2, box.extents.y * 0.8f, 10f, GameFx.PlayerWhite, 1.4f);
            }
            if (lastPhase == "Active" && phase == "Recovery")   // 벽 충돌
            {
                float dir = Mathf.Sign(lastVel.x != 0f ? lastVel.x : -back);
                Vector2 hit = new Vector2(dir > 0 ? box.max.x : box.min.x, box.center.y);
                GameFx.Flash(hit, 2.5f, new Color(1f, 0.9f, 0.8f, 0.8f), 0.12f);
                GameFx.RingWave(hit, 0.5f, 3.5f, 0.3f, new Color(1f, 0.6f, 0.6f, 0.9f), 0.45f, 90f);
                GameFx.Debris(hit, 16, 0.9f, 60f, dir > 0 ? 150f : 30f);
                ScreenShake.Shake(0.3f, 0.25f);
                GameFx.HitStop(0.05f);
                for (int i = 0; i < 3; i++)   // 스턴 별
                    GameFx.Orbit(GameFx.Star, transform, new Vector2(box.center.x - transform.position.x, box.max.y - transform.position.y + 0.3f),
                        box.extents.x * 0.6f, 6f, i * 2.09f, 0.9f, 0.4f, new Color(1f, 0.95f, 0.5f));
            }
        }

        // ---------- 패턴 3: 카메라를 뒤로 빼서 보스방 전체 + 부딪힐 때마다 콰광 ----------
        if (st == BossController.BossState.Pattern3)
        {
            BossCamZoom.Want();
            int bounces = BounceField != null ? (int)BounceField.GetValue(b) : 0;
            bool bounced = bounces > lastBounces && lastState == BossController.BossState.Pattern3;
            bool landed = lastPhase == "Active" && phase == "Recovery";
            if ((bounced || landed) && lastVel.sqrMagnitude > 1f)
            {
                Vector2 d = lastVel.normalized;
                Vector2 hit = (Vector2)box.center + Vector2.Scale(d, box.extents);
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                float big = landed ? 1.5f : 1f;
                GameFx.Flash(hit, 4f * big, new Color(1f, 0.9f, 0.85f, 0.9f), 0.14f);
                GameFx.Flash(box.center, 6f * big, new Color(1f, 0.35f, 0.35f, 0.35f), 0.12f);
                GameFx.RingWave(hit, 0.6f, 6f * big, 0.35f, new Color(1f, 0.5f, 0.6f, 0.95f), 0.4f, ang);
                GameFx.RingWave(hit, 0.4f, 4f * big, 0.3f, new Color(1f, 1f, 1f, 0.85f), 0.4f, ang);
                GameFx.Debris(hit, Mathf.RoundToInt(22 * big), 1.3f, 65f, ang + 180f);
                GameFx.Dust(hit, 10, 0f, 5f, 0.9f);
                GameFx.BloodDrops(hit, 8, 7f);
                ScreenShake.Shake(0.55f * big, 0.28f);
                GameFx.HitStop(landed ? 0.09f : 0.045f);
            }
            // 날아가는 동안 잔상
            trailTimer -= Time.deltaTime;
            if (phase == "Active" && sr != null && trailTimer <= 0f && v.sqrMagnitude > 25f)
            {
                trailTimer = 0.05f;
                GameFx.Ghost(sr, new Color(1f, 0.4f, 0.45f, 0.5f), 0.22f);
            }
            lastBounces = bounces;
        }
        else lastBounces = 0;

        // ---------- 맞을 때 ----------
        int hp = b.CurrentHP;
        if (hp < lastHp)
        {
            Vector2 at = box.center;
            PlayerController pl = FindFirstObjectByType<PlayerController>();
            if (pl != null) at = Vector2.Lerp(box.center, box.ClosestPoint(pl.transform.position), 0.8f);
            GameFx.HitSpark(at, 1.4f, Color.white, GameFx.EnemyRed, 10);
            GameFx.BloodDrops(at, 6, 6f);
            GameFx.HitStop(0.045f);
            if (tint != null) StopCoroutine(tint);
            tint = StartCoroutine(Tint());
        }
        lastHp = hp;

        lastState = st;
        lastPhase = phase;
        lastVel = v;
    }

    // 걸음 그림(boss_walk0~5)은 0.5초짜리라 1.4초쯤 걸리는 점프 동안 금방 끝나 공중에서 착지 그림(walk5)이 보였음.
    // 작가님 의도대로 단계별 그림을 직접 고름 (애니메이터가 그린 다음 덮어씀):
    //   뛰기 직전 walk0 → walk1(웅크림) / 뜬 직후 walk2 / 공중 walk3 / 떨어지며 땅 가까이 walk4 / 착지 직후 walk5
    static readonly FieldInfo JumpingField = typeof(BossController).GetField("isWalkJumping", F);
    static readonly FieldInfo WaitField = typeof(BossController).GetField("jumpWaitRemaining", F);
    static Sprite[] walk;
    bool wasJumping;
    float jumpT, landT = 99f;

    void WalkFrames(BossController.BossState st, Vector2 v)
    {
        if (sr == null || JumpingField == null) return;
        if (walk == null)
        {
            walk = new Sprite[6];
            for (int i = 0; i < 6; i++) walk[i] = Resources.Load<Sprite>("image/몬스터/보스/boss_walk" + i);
        }
        bool jumping = (bool)JumpingField.GetValue(b);
        if (jumping && !wasJumping) jumpT = 0f;
        if (!jumping && wasJumping) landT = 0f;
        wasJumping = jumping;
        jumpT += Time.deltaTime; landT += Time.deltaTime;
        if (st != BossController.BossState.Walk) return;

        int frame = -1;
        if (jumping)
        {
            if (jumpT < 0.1f) frame = 2;
            else if (v.y < -2.5f && NearGround()) frame = 4;
            else frame = 3;
        }
        else if (landT < 0.14f) frame = 5;
        else if (WaitField != null)
        {
            float wait = (float)WaitField.GetValue(b);
            if (wait < 0.12f) frame = 1;
            else if (wait < 0.25f) frame = 0;
        }
        if (frame >= 0 && walk[frame] != null) sr.sprite = walk[frame];
    }

    bool NearGround()
    {
        Bounds x = Box;
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x.center.x, x.min.y + 0.05f), Vector2.down, 1.2f, LayerMask.GetMask("Ground"));
        return hit.collider != null && !hit.collider.isTrigger;
    }

    IEnumerator Tint()
    {
        if (sr == null) yield break;
        sr.color = new Color(1f, 0.45f, 0.45f);
        yield return new WaitForSeconds(0.08f);
        sr.color = baseColor;   // [12-09] 분열한 작은 보스는 붉은빛·보랏빛이라 흰색이 아니라 원래 칠한 색으로 되돌림
        tint = null;
    }

    // 죽음 소리에서 가장 크게 터지는 순간(초). 보스죽음 = 약 1.8초, 보스죽음2 = 약 0.1초. 소리를 못 읽으면 1초
    static float PeakTime(AudioClip clip)
    {
        if (clip == null) return 1f;
        if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
        float[] data = new float[clip.samples * clip.channels];
        if (data.Length == 0 || !clip.GetData(data, 0)) return 1f;
        int win = Mathf.Max(1, clip.frequency / 20) * clip.channels;   // 0.05초씩
        float best = -1f; int bestW = 0;
        for (int w = 0; w * win < data.Length; w++)
        {
            double sum = 0; int n = 0;
            for (int k = w * win; k < Mathf.Min(data.Length, (w + 1) * win); k += 4) { sum += data[k] * data[k]; n++; }
            float rms = n > 0 ? (float)System.Math.Sqrt(sum / n) : 0f;
            if (rms > best) { best = rms; bestW = w; }
        }
        return bestW * 0.05f;
    }

    static void SmallPop(Bounds box, float strength)
    {
        Vector2 at = (Vector2)box.center + new Vector2(Random.Range(-box.extents.x, box.extents.x), Random.Range(-box.extents.y, box.extents.y)) * 0.8f;
        GameFx.Flash(at, 1.6f * strength, new Color(1f, 0.6f, 0.6f, 0.8f), 0.12f);
        GameFx.BloodDrops(at, Mathf.RoundToInt(6 * strength), 5f);
        GameFx.RingWave(at, 0.2f, 1.5f * strength, 0.2f, GameFx.EnemyRed);
        ScreenShake.Shake(0.12f * strength, 0.12f);
    }

    // 소리에 맞춰: 크게 터지는 순간까지 작게 여러 번 터지다가(점점 세게) 그 순간 크게 펑, 끝나면 여진 몇 번
    // (보스 오브젝트가 사라져도 이펙트 쪽에서 계속)
    static IEnumerator DeathRoutine(Bounds box, float peak, string soundName = "")
    {
        Debug.Log("[보스 이펙트] 죽음 소리 " + soundName + ", 크게 터지는 순간 " + peak.ToString("0.00") + "초에 펑");
        float t = 0f;
        int before = Mathf.FloorToInt(Mathf.Max(0f, peak - 0.1f) / 0.22f);
        for (int i = 0; i < before; i++)
        {
            yield return new WaitForSeconds(0.22f);
            t += 0.22f;
            SmallPop(box, Mathf.Lerp(0.6f, 1.1f, (float)i / Mathf.Max(1, before)));
        }
        if (peak > t) yield return new WaitForSeconds(peak - t);
        Vector2 c = box.center;
        GameFx.Flash(c, 6f, new Color(1f, 0.9f, 0.9f, 0.95f), 0.25f);
        GameFx.RingWave(c, 1f, 9f, 0.5f, new Color(1f, 0.4f, 0.5f, 0.9f));
        GameFx.RingWave(c, 0.5f, 6f, 0.4f, new Color(1f, 1f, 1f, 0.8f));
        GameFx.BloodDrops(c, 40, 10f);
        GameFx.Debris(c, 18, 1f, 180f, 90f, GameFx.Blood, GameFx.EnemyRed);
        ScreenShake.Shake(0.6f, 0.5f);
        GameFx.HitStop(0.1f);
        // 소리 꼬리(잦아드는 부분)에 맞춰 여진
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(0.14f);
            SmallPop(box, 0.7f - i * 0.15f);
        }
    }
}
