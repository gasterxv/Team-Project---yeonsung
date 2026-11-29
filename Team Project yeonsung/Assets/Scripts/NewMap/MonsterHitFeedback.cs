using System.Collections;
using System.Reflection;
using UnityEngine;

// 몬스터가 맞을 때마다 빨갛게 반짝이고(감염핵 HitFlash처럼) 맞은 자리에 불꽃이 퍼지는 피격 이펙트를 보여 줍니다.
// 몬스터 프리팹(뎅기·간염)에 붙임. 팀원 EnemyBase·JabMob은 고치지 않고, 체력(MonsterCurrentHP)이 줄어든 순간을 봐서 동작.
// (공격 판정 닿음으로 판단하면 몬스터의 큰 인식 범위에 플레이어 공격이 닿아도 반짝여서, 체력 변화로 판단함)
// 이펙트 그림은 코드로 만든 임시 그림 (나중에 작가님 이펙트가 오면 effectSprite에 넣으면 그 그림을 씀)
public class MonsterHitFeedback : MonoBehaviour
{
    public Color flashColor = new Color(1f, 0.15f, 0.15f);
    [Tooltip("빨갛게 보이는 시간(초)")]
    public float flashTime = 0.08f;
    [Tooltip("반짝이는 횟수")]
    public int flashCount = 2;

    [Header("피격 이펙트")]
    [Tooltip("비워 두면 코드로 만든 불꽃 그림을 씀")]
    public Sprite effectSprite;
    public Color effectColor = new Color(1f, 0.9f, 0.85f);
    public Color effectColor2 = new Color(1f, 0.25f, 0.3f);
    [Tooltip("불꽃 줄기 수")]
    public int sparks = 7;
    [Tooltip("이펙트 크기(칸)")]
    public float effectSize = 1.6f;
    [Tooltip("이펙트 시간(초)")]
    public float effectTime = 0.22f;

    static readonly FieldInfo HpField = typeof(EnemyBase).GetField("MonsterCurrentHP", BindingFlags.Instance | BindingFlags.NonPublic);
    EnemyBase mob;
    SpriteRenderer[] renderers;
    Color[] baseColors;
    int lastHp = int.MinValue;
    Coroutine flashing;

    void Awake()
    {
        mob = GetComponent<EnemyBase>();
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
    }

    void OnEnable() { lastHp = ReadHp(); deadFx = false; lastVel = Vector2.zero; }

    int ReadHp() { return mob != null && HpField != null ? (int)HpField.GetValue(mob) : 0; }

    void LateUpdate()
    {
        if (mob == null) return;
        int hp = ReadHp();
        if (lastHp != int.MinValue && hp < lastHp) OnHit(hp);
        lastHp = hp;
        MotionFx();
    }

    void OnHit(int hpNow)
    {
        if (flashing != null) { StopCoroutine(flashing); SetTint(false); }
        flashing = StartCoroutine(Flash());
        Vector3 c = CenterOf();
        SpawnEffect(c);
        hitTime = Time.time;
        // [11-29 이펙트] 때리는 손맛: 아주 짧게 멈칫. 죽으면 펑 + 피 방울
        if (hpNow <= 0 && !deadFx)
        {
            deadFx = true;
            GameFx.Flash(c, 1.8f, new Color(1f, 0.75f, 0.75f, 0.9f), 0.14f);
            GameFx.RingWave(c, 0.3f, 2.2f, 0.25f, GameFx.EnemyRed);
            GameFx.BloodDrops(c, 14, 7f);
            GameFx.Debris(c, 6, 0.6f, 120f, 90f, GameFx.Blood, GameFx.EnemyRed);
            GameFx.HitStop(0.07f);
        }
        else GameFx.HitStop(0.045f);
    }

    // [11-29 이펙트] 몬스터 움직임 먼지: 점프할 때 발 먼지, 착지할 때 쿵 파편, 바닥에 쓸리며 미끄러질 때(맞고 밀림·간염 착지 후) 먼지 줄
    Rigidbody2D rb;
    Collider2D bodyCol;
    Vector2 lastVel;
    float hitTime = -9f, landTime = -9f, slideTimer, stepTimer;
    bool deadFx;
    string lastMode = "";
    static readonly FieldInfo BehaviorField = typeof(EnemyBase).GetField("behavior", BindingFlags.Instance | BindingFlags.NonPublic);

    void MotionFx()
    {
        if (deadFx) return;
        if (rb == null) { rb = GetComponent<Rigidbody2D>(); if (rb == null) return; }
        if (bodyCol == null) foreach (Collider2D c in GetComponents<Collider2D>()) if (!c.isTrigger) { bodyCol = c; break; }
        if (bodyCol == null || !bodyCol.enabled) return;
        Vector2 v = rb.linearVelocity;
        Bounds b = bodyCol.bounds;
        Vector2 feet = new Vector2(b.center.x, b.min.y);
        float scale = Mathf.Clamp(b.size.x, 0.6f, 2f);
        if (Mathf.Abs(lastVel.y) < 0.5f && v.y > 3f)   // 점프 시작
            GameFx.Dust(feet, 5, 0f, 2f, 0.3f * scale);
        if (lastVel.y < -3f && v.y > -0.5f)            // 착지
        {
            float power = Mathf.Clamp01((-lastVel.y - 3f) / 10f);
            GameFx.Dust(feet, 6, 0f, 2.5f, 0.35f * scale);
            GameFx.Debris(feet, 4 + Mathf.RoundToInt(power * 5f), power, 55f);
            landTime = Time.time;
        }
        // 걸을 때 작은 발 먼지
        stepTimer -= Time.deltaTime;
        if (Mathf.Abs(v.y) < 0.3f && Mathf.Abs(v.x) > 0.8f && stepTimer <= 0f)
        {
            stepTimer = 0.3f;
            GameFx.Dust(feet + new Vector2(-Mathf.Sign(v.x) * b.extents.x * 0.4f, 0f), 1, -Mathf.Sign(v.x), 0.8f, 0.2f * scale);
        }

        // 플레이어를 알아챘을 때 머리 위 반짝 (공격 직전 예고는 사용자 요청으로 뺌)
        string mode = BehaviorField != null ? BehaviorField.GetValue(mob).ToString() : "";
        if (mode == "Chase" && lastMode != "Chase" && lastMode != "")
        {
            Vector2 head = new Vector2(b.center.x, b.max.y + 0.35f);
            GameFx.Sparkle(head, 0.7f, new Color(1f, 0.85f, 0.3f), 0.4f);
            GameFx.Emit(GameFx.Streak, head + new Vector2(0f, 0.1f), Vector2.up * 2f, 0.35f, 0.18f, 0.12f, new Color(1f, 0.9f, 0.4f),
                new Color(1f, 0.6f, 0.2f, 0f), 0f, 4f, false, 3f, 90f);
        }
        lastMode = mode;

        bool sliding = Mathf.Abs(v.y) < 0.4f && Mathf.Abs(v.x) > 2f && (Time.time - hitTime < 0.5f || Time.time - landTime < 0.5f);
        slideTimer -= Time.deltaTime;
        if (sliding && slideTimer <= 0f)
        {
            slideTimer = 0.05f;
            GameFx.Dust(feet + new Vector2(-Mathf.Sign(v.x) * b.extents.x * 0.5f, 0f), 1, -Mathf.Sign(v.x), 1.5f, 0.3f * scale);
            if (Random.value < 0.5f) GameFx.Debris(feet, 1, 0.2f, 30f, v.x > 0 ? 120f : 60f);
        }
        lastVel = v;
    }

    Vector3 CenterOf()
    {
        foreach (Collider2D c in GetComponents<Collider2D>())
            if (!c.isTrigger && c.enabled) return c.bounds.center;
        // 죽으면서 몸 충돌이 꺼진 경우: 그림 가운데
        foreach (SpriteRenderer r in renderers)
            if (r != null && r.enabled && r.sprite != null) return r.bounds.center;
        return transform.position;
    }

    IEnumerator Flash()
    {
        for (int k = 0; k < Mathf.Max(1, flashCount); k++)
        {
            SetTint(true);
            yield return new WaitForSeconds(flashTime);
            SetTint(false);
            yield return new WaitForSeconds(flashTime * 0.7f);
        }
        flashing = null;
    }

    void SetTint(bool red)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Color c = red ? flashColor : baseColors[i];
            c.a = renderers[i].color.a;
            renderers[i].color = c;
        }
    }

    void OnDisable()
    {
        if (renderers != null) SetTint(false);
        flashing = null;
    }

    // ---------------- 피격 이펙트 (불꽃이 퍼졌다 사라짐) ----------------
    static Sprite sparkSprite, ringSprite;

    void SpawnEffect(Vector3 at)
    {
        if (sparkSprite == null) MakeSprites();
        int order = 0;
        foreach (SpriteRenderer r in renderers) if (r != null) order = Mathf.Max(order, r.sortingOrder);
        int layer = renderers.Length > 0 && renderers[0] != null ? renderers[0].sortingLayerID : 0;

        GameObject root = new GameObject("피격 이펙트");
        root.transform.position = new Vector3(at.x, at.y, 0f);
        HitBurst burst = root.AddComponent<HitBurst>();
        burst.life = effectTime;
        // 가운데 번쩍
        burst.Add(MakePart(root.transform, effectSprite != null ? effectSprite : ringSprite, effectColor, layer, order + 2), Vector2.zero, 0f, effectSize * 0.5f, effectSize * 1.1f);
        // 퍼지는 불꽃 줄기
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < sparks; i++)
        {
            float ang = start + i * 360f / sparks + Random.Range(-12f, 12f);
            Vector2 dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            SpriteRenderer s = MakePart(root.transform, sparkSprite, i % 2 == 0 ? effectColor : effectColor2, layer, order + 1);
            s.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            burst.Add(s, dir * effectSize * Random.Range(0.55f, 0.75f), ang, effectSize * 0.5f, effectSize * 0.8f);
        }
    }

    static SpriteRenderer MakePart(Transform parent, Sprite sprite, Color color, int layer, int order)
    {
        GameObject g = new GameObject("조각");
        g.transform.SetParent(parent, false);
        SpriteRenderer r = g.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingLayerID = layer;
        r.sortingOrder = order;
        return r;
    }

    static void MakeSprites()
    {
        // 불꽃 줄기: 가로로 긴 마름모 (가운데 밝고 끝으로 갈수록 투명)
        const int W = 64, H = 26;   // 굵게 (11-29: 너무 가늘어서)
        Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / W * 2f - 1f), v = Mathf.Abs((y + 0.5f) / H * 2f - 1f);
                float a = Mathf.Clamp01(1f - (u + v * 1.2f));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * 1.4f));
            }
        t.Apply();
        sparkSprite = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), W);   // 가로 1칸
        // 가운데 번쩍: 부드러운 동그라미
        const int R = 64;
        Texture2D c = new Texture2D(R, R, TextureFormat.RGBA32, false);
        for (int y = 0; y < R; y++)
            for (int x = 0; x < R; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(R * 0.5f, R * 0.5f)) / (R * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                c.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        c.Apply();
        ringSprite = Sprite.Create(c, new Rect(0, 0, R, R), new Vector2(0.5f, 0.5f), R);   // 지름 1칸
    }
}

// 피격 이펙트 조각들을 바깥으로 밀고 커졌다가 흐려지게 한 뒤 지움
public class HitBurst : MonoBehaviour
{
    public float life = 0.22f;
    readonly System.Collections.Generic.List<SpriteRenderer> parts = new System.Collections.Generic.List<SpriteRenderer>();
    readonly System.Collections.Generic.List<Vector2> moves = new System.Collections.Generic.List<Vector2>();
    readonly System.Collections.Generic.List<Vector2> sizes = new System.Collections.Generic.List<Vector2>();
    readonly System.Collections.Generic.List<Color> colors = new System.Collections.Generic.List<Color>();
    float t;

    public void Add(SpriteRenderer r, Vector2 move, float angle, float size0, float size1)
    {
        parts.Add(r); moves.Add(move); sizes.Add(new Vector2(size0, size1)); colors.Add(r.color);
        r.transform.localScale = Vector3.one * size0;
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / Mathf.Max(0.01f, life));
        float ease = 1f - (1f - k) * (1f - k);
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] == null) continue;
            parts[i].transform.localPosition = moves[i] * ease;
            float s = Mathf.Lerp(sizes[i].x, sizes[i].y, ease);
            bool spark = moves[i] != Vector2.zero;
            parts[i].transform.localScale = spark ? new Vector3(s, s * (1f - k * 0.7f), 1f) : Vector3.one * s;
            Color c = colors[i]; c.a *= 1f - k; parts[i].color = c;
        }
        if (k >= 1f) Destroy(gameObject);
    }
}
