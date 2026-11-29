using System.Collections;
using System.Reflection;
using UnityEngine;

// 보스방 입장 연출 (11-29). 플레이어가 보스방에 들어와 문이 닫히면(BossRoomController.playerEntered)
//   플레이어는 잠깐 멈춤 → 보스가 웅크렸다가 포효(몸이 커졌다 줄며 떨림, 붉은 충격 고리, 화면 흔들림) → 바로 보스전 시작
// 예전엔 보스를 3번 때려야 시작했는데, 이제 포효가 끝나면 바로 시작. (팀원 BossRoomController·보스 파일은 안 고치고 상태만 읽음)
// WorldFx가 보스방 장치에 자동으로 붙임.
public class BossIntro : MonoBehaviour
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly FieldInfo EnteredField = typeof(BossRoomController).GetField("playerEntered", F);
    static readonly FieldInfo BossField = typeof(BossRoomController).GetField("boss", F);
    static readonly FieldInfo SpriteField = typeof(BossController).GetField("spriteRenderer", F);
    static readonly FieldInfo BodyField = typeof(BossController).GetField("bossBodyCollider", F);
    static readonly MethodInfo ChangeStateMethod = typeof(BossController).GetMethod("ChangeState", F);

    BossRoomController room;
    bool wasEntered;
    Coroutine running;

    void Awake() { room = GetComponent<BossRoomController>(); }

    void Update()
    {
        if (room == null || EnteredField == null) return;
        bool entered = (bool)EnteredField.GetValue(room);
        if (entered && !wasEntered && running == null)
        {
            BossController boss = BossField != null ? BossField.GetValue(room) as BossController : null;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (boss != null && player != null && boss.CurrentState == BossController.BossState.Waiting)
                running = StartCoroutine(Intro(boss, player));
        }
        wasEntered = entered;
    }

    IEnumerator Intro(BossController boss, PlayerController player)
    {
        Rigidbody2D prb = player.GetComponent<Rigidbody2D>();
        Animator pa = player.GetComponent<Animator>();
        SpriteRenderer art = SpriteField != null ? SpriteField.GetValue(boss) as SpriteRenderer : null;
        Collider2D body = BodyField != null ? BodyField.GetValue(boss) as Collider2D : null;
        Transform t = art != null && art.transform != boss.transform ? art.transform : null;
        Vector3 baseScale = t != null ? t.localScale : Vector3.one;
        Vector3 basePos = t != null ? t.localPosition : Vector3.zero;

        player.enabled = false;   // 플레이어 멈춤 (꺼지면서 대쉬·공격 상태도 깨끗이 정리됨)
        int idle = Animator.StringToHash("Base Layer.Player_Idle");
        if (pa != null && pa.HasState(0, idle)) pa.Play(idle, 0, 0f);
        try
        {
            // 1) 잠깐 노려봄
            yield return Hold(prb, 0.35f);

            // 2) 웅크림 + 우르릉 (돌진음이 시작 후 약 1.2초에 가장 커서 포효 절정과 맞음)
            PlaySound("사운드/Boss/보스돌진음");
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.4f)
            {
                if (t != null) t.localScale = Vector3.Scale(baseScale, new Vector3(Mathf.Lerp(1f, 1.1f, k), Mathf.Lerp(1f, 0.85f, k), 1f));
                KeepStill(prb);
                yield return null;
            }

            // 3) 포효: 몸이 커지며 떨리고, 입에서 붉은 충격 고리, 바람이 사방으로, 화면 흔들림
            float roar = 1.2f, ringTimer = 0f;
            for (float time = 0f; time < roar; time += Time.deltaTime)
            {
                float k = time / roar;
                float swell = 1f + 0.14f * Mathf.Sin(Mathf.Min(1f, k * 4f) * Mathf.PI * 0.5f) * (1f - k * 0.4f);
                if (t != null)
                {
                    t.localScale = Vector3.Scale(baseScale, new Vector3(swell + 0.03f * Mathf.Sin(time * 60f), swell, 1f));
                    t.localPosition = basePos + (Vector3)(Random.insideUnitCircle * 0.06f);
                }
                ringTimer -= Time.deltaTime;
                if (ringTimer <= 0f)
                {
                    ringTimer = 0.16f;
                    Bounds b = body != null ? body.bounds : new Bounds(boss.transform.position, Vector3.one * 2f);
                    Vector2 mouth = new Vector2(b.center.x + Mathf.Sign(boss.FacingDirection) * b.extents.x * 0.4f, b.center.y + b.extents.y * 0.2f);
                    GameFx.RingWave(mouth, 0.8f, 7f, 0.45f, new Color(1f, 0.35f, 0.4f, 0.75f));
                    GameFx.Wind(mouth, new Vector2(Mathf.Sign(boss.FacingDirection), Random.Range(-0.4f, 0.4f)), 3, 1.2f, 14f, new Color(1f, 0.8f, 0.85f), 1.6f);
                    GameFx.Dust(new Vector2(b.center.x, b.min.y), 3, 0f, 3f, 0.6f);
                    ScreenShake.Shake(0.22f, 0.2f);
                }
                KeepStill(prb);
                yield return null;
            }

            // 4) 원래 모습으로 → 보스전 시작
            if (t != null) { t.localScale = baseScale; t.localPosition = basePos; }
            yield return Hold(prb, 0.15f);
            if (boss != null && boss.CurrentState == BossController.BossState.Waiting && ChangeStateMethod != null)
                ChangeStateMethod.Invoke(boss, new object[] { BossController.BossState.Walk });
        }
        finally
        {
            if (t != null) { t.localScale = baseScale; t.localPosition = basePos; }
            if (player != null) player.enabled = true;
            running = null;
        }
    }

    static IEnumerator Hold(Rigidbody2D rb, float seconds)
    {
        for (float time = 0f; time < seconds; time += Time.deltaTime) { KeepStill(rb); yield return null; }
    }

    // 옆으로는 안 움직이게 (떨어지는 중이면 떨어지는 건 그대로)
    static void KeepStill(Rigidbody2D rb)
    {
        if (rb != null) rb.linearVelocity = new Vector2(0f, Mathf.Min(0f, rb.linearVelocity.y));
    }

    static void PlaySound(string path)
    {
        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null && SoundManager.Instance != null) SoundManager.Instance.PlaySE(clip);
    }
}
