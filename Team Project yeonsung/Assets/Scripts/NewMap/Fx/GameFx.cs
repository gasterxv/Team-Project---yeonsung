using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 게임 이펙트 도구 (11-29). 그림 파일 없이 코드로 만든 부드러운 그림(먼지·파편·바람 줄기·궤적·충격파·별)을 띄움.
// 도트가 아닌 부드러운 느낌. 나중에 작가님 이펙트 그림이 오면 Sprites의 그림만 바꿔 끼우면 됨.
// - 게임 시간으로 움직여서 '멈칫(HitStop)' 중엔 이펙트도 같이 멈춤
// - 플레이어·보스·몬스터·발판·문 이펙트는 PlayerFx / BossFx / MonsterHitFeedback / WorldFx가 상태를 보고 부름 (팀원 파일은 안 고침)
public class GameFx : MonoBehaviour
{
    // ---------------- 색 ----------------
    public static readonly Color PlayerCyan = new Color(0.55f, 0.9f, 1f, 1f);
    public static readonly Color PlayerWhite = new Color(0.92f, 0.98f, 1f, 1f);
    public static readonly Color FloorDust = new Color(0.93f, 0.62f, 0.68f, 0.85f);
    public static readonly Color FloorChunk = new Color(0.62f, 0.16f, 0.26f, 1f);
    public static readonly Color FloorChunk2 = new Color(0.85f, 0.38f, 0.46f, 1f);
    public static readonly Color Blood = new Color(0.78f, 0.06f, 0.12f, 1f);
    public static readonly Color EnemyRed = new Color(1f, 0.25f, 0.3f, 1f);
    public static readonly Color InfectPurple = new Color(0.72f, 0.3f, 0.95f, 1f);
    public static readonly Color HealTeal = new Color(0.35f, 1f, 0.85f, 1f);

    // ---------------- 그림 (코드로 만든 것) ----------------
    public static Sprite Soft, Dot, Streak, Ring, Slash, Star, Bolt;
    public static Sprite[] Chunks;

    static GameFx inst;
    public static GameFx I
    {
        get
        {
            if (inst == null)
            {
                GameObject g = new GameObject("[이펙트]");
                DontDestroyOnLoad(g);
                inst = g.AddComponent<GameFx>();
            }
            return inst;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { _ = I; }

    // ---------------- 입자 ----------------
    class P
    {
        public SpriteRenderer r;
        public Vector2 pos, vel;
        public float gravity, drag, life, age, size0, size1, stretch, rot, rotVel;
        public Color c0, c1;
        public bool align;
        public Transform follow; public Vector2 followOffset;    // 따라다니기 (별 등)
        public float orbitR, orbitSpeed, orbitAngle;              // 빙글빙글 (스턴 별)
        public Vector2 squash = Vector2.one;                      // 가로·세로 비율 (납작한 충격파)
    }

    readonly List<P> live = new List<P>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    int frontLayer, backLayer;

    void Awake()
    {
        inst = this;
        MakeSprites();
        frontLayer = LayerOr("Fx", "Player");
        backLayer = LayerOr("Player", "Default");
        gameObject.AddComponent<WorldFx>();
        gameObject.AddComponent<AmbientFx>();
        gameObject.AddComponent<SkillIcons>();
    }

    static int LayerOr(string a, string b)
    {
        foreach (SortingLayer l in SortingLayer.layers) if (l.name == a) return l.id;
        foreach (SortingLayer l in SortingLayer.layers) if (l.name == b) return l.id;
        return 0;
    }

    SpriteRenderer Take(Sprite s, bool behind, int order)
    {
        SpriteRenderer r = pool.Count > 0 ? pool.Pop() : null;
        if (r == null)
        {
            GameObject g = new GameObject("fx");
            g.transform.SetParent(transform, false);
            r = g.AddComponent<SpriteRenderer>();
        }
        r.gameObject.SetActive(true);
        r.sprite = s;
        r.flipX = r.flipY = false;
        r.sortingLayerID = behind ? backLayer : frontLayer;
        r.sortingOrder = behind ? 10 + order : 100 + order;
        return r;
    }

    // 입자 하나 띄우기. 크기는 칸 단위, 색은 처음→끝 (끝 알파 0이면 서서히 사라짐)
    public static void Emit(Sprite s, Vector2 pos, Vector2 vel, float life, float size0, float size1,
        Color c0, Color c1, float gravity = 0f, float drag = 0f, bool align = false, float stretch = 1f,
        float rot = 0f, float rotVel = 0f, bool behind = false, int order = 0, Vector2? squash = null)
    {
        GameFx g = I;
        P p = new P
        {
            r = g.Take(s, behind, order), pos = pos, vel = vel, life = Mathf.Max(0.01f, life),
            size0 = size0, size1 = size1, c0 = c0, c1 = c1, gravity = gravity, drag = drag,
            align = align, stretch = stretch, rot = rot, rotVel = rotVel, squash = squash ?? Vector2.one
        };
        g.live.Add(p);
        g.Apply(p, 0f);
    }

    // 이미 있는 그림(플레이어 잔상 등)을 복사해서 띄우기
    public static void Ghost(SpriteRenderer src, Color c0, float life, bool behind = true)
    {
        if (src == null || src.sprite == null) return;
        GameFx g = I;
        P p = new P
        {
            r = g.Take(src.sprite, behind, -1), pos = src.transform.position, life = life,
            size0 = 1f, size1 = 1f, c0 = c0, c1 = new Color(c0.r, c0.g, c0.b, 0f), stretch = 1f
        };
        p.r.flipX = src.flipX;
        p.squash = new Vector2(Mathf.Abs(src.transform.lossyScale.x), Mathf.Abs(src.transform.lossyScale.y));
        g.live.Add(p);
        g.Apply(p, 0f);
    }

    // 무언가 주위를 도는 입자 (스턴 별)
    public static void Orbit(Sprite s, Transform follow, Vector2 offset, float radius, float speed, float startAngle,
        float life, float size, Color c)
    {
        GameFx g = I;
        P p = new P
        {
            r = g.Take(s, false, 5), follow = follow, followOffset = offset, orbitR = radius, orbitSpeed = speed,
            orbitAngle = startAngle, life = life, size0 = size, size1 = size, c0 = c, c1 = new Color(c.r, c.g, c.b, 0f), stretch = 1f
        };
        g.live.Add(p);
        g.Apply(p, 0f);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            P p = live[i];
            p.age += dt;
            if (p.age >= p.life || p.r == null)
            {
                if (p.r != null) { p.r.gameObject.SetActive(false); pool.Push(p.r); }
                live.RemoveAt(i);
                continue;
            }
            p.vel.y -= p.gravity * dt;
            if (p.drag > 0f) p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
            p.pos += p.vel * dt;
            p.rot += p.rotVel * dt;
            Apply(p, p.age / p.life);
        }
    }

    void Apply(P p, float t)
    {
        Vector2 pos = p.pos;
        if (p.orbitR > 0f)
        {
            float a = p.orbitAngle + p.orbitSpeed * p.age;
            Vector2 c = p.follow != null ? (Vector2)p.follow.position + p.followOffset : p.pos;
            pos = c + new Vector2(Mathf.Cos(a) * p.orbitR, Mathf.Sin(a) * p.orbitR * 0.35f);
        }
        float e = 1f - (1f - t) * (1f - t);   // 빨리 커지고 천천히 멈춤
        float size = Mathf.Lerp(p.size0, p.size1, e);
        p.r.transform.position = new Vector3(pos.x, pos.y, 0f);
        float ang = p.align && p.vel.sqrMagnitude > 0.0001f ? Mathf.Atan2(p.vel.y, p.vel.x) * Mathf.Rad2Deg : p.rot;
        p.r.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        p.r.transform.localScale = new Vector3(size * p.stretch * p.squash.x, size * p.squash.y, 1f);
        p.r.color = Color.Lerp(p.c0, p.c1, t);
    }

    // ---------------- 멈칫 (때리는 손맛) ----------------
    float stopUntil;
    Coroutine stopping;
    public static void HitStop(float seconds)
    {
        GameFx g = I;
        if (seconds <= 0f) return;
        if (g.stopping != null) { g.stopUntil = Mathf.Max(g.stopUntil, Time.unscaledTime + seconds); return; }
        if (Time.timeScale < 0.99f) return;   // 다른 일(일시정지 등)로 이미 시간이 바뀌어 있으면 건드리지 않음
        g.stopUntil = Time.unscaledTime + seconds;
        g.stopping = g.StartCoroutine(g.StopRoutine());
    }
    const float StopScale = 0.03f;
    IEnumerator StopRoutine()
    {
        Time.timeScale = StopScale;
        // 멈칫 중에 설정 창 등으로 시간이 0이 되면, 창이 닫혀 시간이 돌아올 때까지 기다렸다가
        // (창이 '멈칫 속도'를 되돌려 놓아도) 정상 속도로 돌려놓음
        while (Time.unscaledTime < stopUntil || Time.timeScale == 0f) yield return null;
        if (Mathf.Approximately(Time.timeScale, StopScale)) Time.timeScale = 1f;
        stopping = null;
    }

    public static void Run(IEnumerator routine) { I.StartCoroutine(routine); }

    static float R(float a, float b) { return Random.Range(a, b); }
    static Vector2 Dir(float deg) { float r = deg * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(r), Mathf.Sin(r)); }
    static Color A(Color c, float a) { c.a = a; return c; }

    // ================= 자주 쓰는 묶음 =================

    // 발 먼지 몇 덩이 (걷기·점프). side: 먼지가 밀려가는 방향 (-1 왼쪽, 1 오른쪽, 0 양쪽)
    public static void Dust(Vector2 feet, int count, float side, float speed, float size, Color? color = null)
    {
        Color c = color ?? FloorDust;
        for (int i = 0; i < count; i++)
        {
            float s = side != 0f ? side : (i % 2 == 0 ? -1f : 1f);
            Vector2 v = new Vector2(s * speed * R(0.5f, 1.2f), R(0.2f, 0.9f) * speed * 0.5f);
            Emit(Soft, feet + new Vector2(R(-0.1f, 0.1f), R(0f, 0.08f)), v, R(0.25f, 0.45f),
                size * R(0.6f, 0.9f), size * R(1.2f, 1.7f), c, A(c, 0f), -0.6f, 4f);
        }
    }

    // 바닥 파편 튀기기 (착지·충격). power 0~1
    public static void Debris(Vector2 at, int count, float power, float spread = 70f, float up = 90f, Color? c1 = null, Color? c2 = null)
    {
        for (int i = 0; i < count; i++)
        {
            Color c = i % 3 == 0 ? (c2 ?? FloorChunk2) : (c1 ?? FloorChunk);
            Vector2 v = Dir(up + R(-spread, spread)) * R(3f, 7f) * (0.5f + power);
            Emit(Chunks[Random.Range(0, Chunks.Length)], at + new Vector2(R(-0.2f, 0.2f), 0.05f), v, R(0.35f, 0.6f),
                R(0.09f, 0.18f) * (0.8f + power * 0.6f), R(0.05f, 0.1f), c, A(c, 0f), 22f, 1f, false, 1f, R(0, 360), R(-720, 720));
        }
    }

    // 피 방울 (몬스터·보스 죽음, 맞음)
    public static void BloodDrops(Vector2 at, int count, float speed, Color? color = null)
    {
        Color c = color ?? Blood;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Dir(R(0f, 360f)) * speed * R(0.4f, 1.1f) + Vector2.up * speed * 0.3f;
            Emit(Dot, at, v, R(0.35f, 0.65f), R(0.08f, 0.17f), R(0.04f, 0.08f), c, A(c, 0f), 18f, 0.5f, true, 1.6f);
        }
    }

    // 퍼지는 고리 (충격파). squashY < 1 이면 바닥에 납작하게
    public static void RingWave(Vector2 at, float from, float to, float life, Color c, float squashY = 1f, float rot = 0f)
    {
        Emit(Ring, at, Vector2.zero, life, from, to, c, A(c, 0f), 0f, 0f, false, 1f, rot, 0f, false, 3, new Vector2(1f, squashY));
    }

    // 번쩍 (부드러운 빛)
    public static void Flash(Vector2 at, float size, Color c, float life = 0.12f)
    {
        Emit(Soft, at, Vector2.zero, life, size * 0.7f, size * 1.2f, c, A(c, 0f), 0f, 0f, false, 1f, 0f, 0f, false, 2);
    }

    // 타격 불꽃 (맞힌 자리)
    public static void HitSpark(Vector2 at, float scale, Color core, Color edge, int sparks = 8)
    {
        Flash(at, 1.1f * scale, core, 0.1f);
        RingWave(at, 0.3f * scale, 1.3f * scale, 0.18f, A(edge, 0.8f));
        float start = R(0f, 360f);
        for (int i = 0; i < sparks; i++)
        {
            Vector2 d = Dir(start + i * 360f / sparks + R(-15f, 15f));
            Emit(Streak, at + d * 0.1f, d * R(7f, 12f) * scale, R(0.12f, 0.2f), 0.35f * scale, 0.15f * scale,
                i % 2 == 0 ? core : edge, A(edge, 0f), 0f, 9f, true, 3f);
        }
    }

    // 바람 줄기 (대쉬·돌진). dir: 바람이 날아가는 방향
    public static void Wind(Vector2 at, Vector2 dir, int count, float spreadY, float speed, Color c, float length = 1f)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 p = at + new Vector2(R(-0.2f, 0.2f), R(-spreadY, spreadY));
            Emit(Streak, p, dir.normalized * speed * R(0.7f, 1.2f), R(0.12f, 0.22f), 0.32f * length, 0.18f * length,
                A(c, R(0.5f, 0.85f)), A(c, 0f), 0f, 6f, true, R(3f, 5f));
        }
    }

    // 빛 기둥 (체크포인트 저장·부활): 바닥에서 위로 솟는 빛 + 올라가는 알갱이
    public static void Pillar(Vector2 bottom, float height, Color c, float width = 1.2f)
    {
        Vector2 mid = bottom + new Vector2(0f, height * 0.5f);
        Emit(Soft, mid, Vector2.zero, 0.7f, width, width * 1.3f, A(c, 0.55f), A(c, 0f), 0f, 0f, false, 1f, 0f, 0f, false, 1, new Vector2(1f, height / width));
        Emit(Streak, bottom + new Vector2(0f, height * 0.4f), Vector2.up * 6f, 0.45f, width * 0.6f, width * 0.3f, A(Color.white, 0.8f), A(c, 0f),
            0f, 0f, false, height / (width * 0.6f) * 0.8f, 90f, 0f, false, 2);
        RingWave(bottom, 0.3f, width * 2.4f, 0.4f, A(c, 0.8f), 0.25f);
        for (int i = 0; i < 14; i++)
            Emit(Dot, bottom + new Vector2(R(-width * 0.5f, width * 0.5f), R(0f, height * 0.5f)), new Vector2(R(-0.3f, 0.3f), R(2f, 5f)),
                R(0.5f, 0.9f), R(0.06f, 0.12f), 0.02f, A(Color.white, 0.9f), A(c, 0f), -1f, 0.5f);
    }

    // 반짝이 하나 (작은 별이 커졌다 사라짐)
    public static void Sparkle(Vector2 at, float size, Color c, float life = 0.45f)
    {
        Emit(Star, at, Vector2.zero, life, size * 0.3f, size, A(c, 0.95f), A(c, 0f), 0f, 0f, false, 1f, R(0f, 45f), R(-90f, 90f), false, 4);
    }

    // 번개 한 줄기: a에서 b까지 지그재그. 가운데 흰 심 + 바깥 하늘색 빛. 가지를 칠 수도 있음
    public static void Lightning(Vector2 a, Vector2 b, float thickness, float life, int segments = 7, float jitter = 0.35f,
        Color? core = null, Color? glow = null, int branches = 1)
    {
        Color cc = core ?? Color.white, gc = glow ?? new Color(0.45f, 0.85f, 1f, 0.6f);
        Vector2 d = b - a;
        Vector2 n = new Vector2(-d.y, d.x).normalized;
        Vector2 prev = a;
        for (int i = 1; i <= segments; i++)
        {
            float t = (float)i / segments;
            float off = i == segments ? 0f : R(-jitter, jitter) * Mathf.Sin(t * Mathf.PI) * d.magnitude * 0.25f;
            Vector2 cur = a + d * t + n * off;
            Segment(prev, cur, thickness * 3.2f, life * 1.3f, A(gc, gc.a * 0.6f));   // 바깥 빛
            Segment(prev, cur, thickness, life, cc);                                   // 흰 심
            if (branches > 0 && i > 1 && i < segments && Random.value < 0.35f)
            {
                branches--;
                Vector2 bd = Quaternion.Euler(0f, 0f, R(-50f, 50f)) * (d.normalized * d.magnitude * R(0.25f, 0.4f));
                Lightning(cur, cur + bd, thickness * 0.6f, life * 0.8f, 3, jitter, cc, gc, 0);
            }
            prev = cur;
        }
    }

    static void Segment(Vector2 p0, Vector2 p1, float thickness, float life, Color c)
    {
        Vector2 d = p1 - p0;
        float len = d.magnitude + thickness * 0.5f;
        Emit(Bolt, (p0 + p1) * 0.5f, Vector2.zero, life, thickness, thickness, c, A(c, 0f), 0f, 0f, false,
            len / Mathf.Max(0.001f, thickness), Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0f, false, 6);
    }

    // ================= 그림 만들기 =================
    void MakeSprites()
    {
        if (Soft != null) return;
        Soft = Make(64, 64, (u, v) => { float d = Mathf.Sqrt(u * u + v * v); float a = Mathf.Clamp01(1f - d); return a * a; });
        Dot = Make(32, 32, (u, v) => Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * 6f));
        Streak = Make(64, 16, (u, v) =>
        {
            float x = (u + 1f) * 0.5f;                       // 0 = 꼬리, 1 = 머리
            float along = Mathf.Clamp01(x * 1.4f) * Mathf.Clamp01((1f - x) * 6f);
            float across = Mathf.Clamp01(1f - Mathf.Abs(v) * (1.2f + (1f - x)));
            return along * across * across;
        });
        // 번개 마디: 가로로 긴 막대, 위아래만 부드럽게 (마디끼리 이어 붙임)
        Bolt = Make(32, 16, (u, v) => { float a = Mathf.Clamp01(1f - Mathf.Abs(v)); return Mathf.Clamp01(a * a * 1.6f) * Mathf.Clamp01((1f - Mathf.Abs(u)) * 8f); });
        Ring = Make(128, 128, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float band = Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.13f);
            return band * band;
        });
        // 반달 궤적: 원의 오른쪽 부분, 가운데가 두껍고 양끝이 가늘어짐. 기준점 = 원 중심 (플레이어 몸)
        Slash = Make(128, 128, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float ang = Mathf.Atan2(v, u) * Mathf.Rad2Deg;   // 0 = 오른쪽
            if (Mathf.Abs(ang) > 80f) return 0f;
            float k = Mathf.Cos(ang / 80f * Mathf.PI * 0.5f);   // 가운데 1, 끝 0
            float inner = 0.95f - 0.28f * k;
            if (d > 0.97f || d < inner) return 0f;
            float edge = Mathf.Clamp01((0.97f - d) * 25f) * Mathf.Clamp01((d - inner) * 12f);
            float bright = Mathf.Lerp(0.55f, 1f, (d - inner) / Mathf.Max(0.01f, 0.97f - inner));   // 바깥쪽이 밝게
            return edge * k * bright;
        });
        Star = Make(48, 48, (u, v) =>
        {
            float ax = Mathf.Abs(u), ay = Mathf.Abs(v);
            float a = Mathf.Clamp01(1f - (ax * 6f * ay + Mathf.Max(ax, ay)));
            float core = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) * 3f);
            return Mathf.Clamp01(a * 1.5f + core);
        });
        Chunks = new Sprite[3];
        for (int k = 0; k < Chunks.Length; k++)
        {
            float[] lobes = new float[7];
            System.Random rnd = new System.Random(17 + k * 31);
            for (int i = 0; i < lobes.Length; i++) lobes[i] = 0.6f + (float)rnd.NextDouble() * 0.4f;
            Chunks[k] = MakeShaded(32, 32, (u, v) =>
            {
                float ang = (Mathf.Atan2(v, u) / (2f * Mathf.PI) + 1f) % 1f * lobes.Length;
                int i0 = (int)ang % lobes.Length, i1 = (i0 + 1) % lobes.Length;
                float rr = Mathf.Lerp(lobes[i0], lobes[i1], ang - Mathf.Floor(ang));
                float d = Mathf.Sqrt(u * u + v * v);
                return Mathf.Clamp01((rr - d) * 10f);
            });
        }
    }

    delegate float Shape(float u, float v);

    static Sprite Make(int w, int h, Shape f)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(f(u, v)));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);   // 가로 1칸
    }

    // 파편: 왼쪽 위가 밝고 오른쪽 아래가 어두운 덩어리 (입체감)
    static Sprite MakeShaded(int w, int h, Shape f)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                float a = Mathf.Clamp01(f(u, v));
                float light = Mathf.Clamp01(0.75f + (-u + v) * 0.3f);
                float rim = Mathf.Clamp01(f(u * 1.25f, v * 1.25f));     // 가장자리 어둡게
                float l = light * Mathf.Lerp(0.55f, 1f, rim);
                px[y * w + x] = new Color(l, l, l, a);
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
    }
}
