using System.Collections.Generic;
using UnityEngine;

// 이펙트 연결 담당 (11-29). GameFx와 같이 생기고, 0.5초마다 씬을 훑어서
//  - 플레이어에 PlayerFx, 보스에 BossFx를 붙이고 (부활해서 새로 생긴 플레이어도)
//  - 부서지는 발판: 깜빡일 때 부스러기, 부서질 때 파편
//  - 보스방 문·노란 문: 열릴 때 그냥 사라지지 않고 감염 덩어리가 녹아내리듯 흩어짐
// 팀원 파일(BreakablePlatform·BossRoomDoor 등)은 안 고치고 상태만 봄.
public class WorldFx : MonoBehaviour
{
    class Watch { public Component c; public BoxCollider2D box; public SpriteRenderer sr; public bool was, art = true; public Bounds bounds; public float timer; }
    readonly List<Watch> platforms = new List<Watch>();
    readonly List<Watch> doors = new List<Watch>();
    float scanTimer;

    // 나노 캡슐 · 감염핵 · 감염된 혈소판
    class Thing { public Component c; public Vector2 pos; public Bounds bounds; public float timer; public int hp; }
    readonly List<Thing> capsules = new List<Thing>();
    readonly List<Thing> hearts = new List<Thing>();
    readonly List<Thing> platelets = new List<Thing>();
    static readonly System.Reflection.FieldInfo HeartHpField = typeof(InfectionHeart).GetField("infectionHeartHP",
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    float playerScan;

    void OnEnable() { UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneUnloaded; }
    void OnDisable() { UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded; }
    // 씬이 바뀌면 지켜보던 것들이 한꺼번에 사라지므로, '부서짐·주움'으로 착각하지 않게 비움
    void OnSceneUnloaded(UnityEngine.SceneManagement.Scene s)
    {
        platforms.Clear(); doors.Clear(); capsules.Clear(); hearts.Clear(); platelets.Clear();
    }

    void Update()
    {
        scanTimer -= Time.unscaledDeltaTime;
        if (scanTimer <= 0f) { scanTimer = 0.5f; Scan(); }
        playerScan -= Time.unscaledDeltaTime;
        if (playerScan <= 0f)   // 부활한 플레이어에 이펙트를 빨리 붙이려고 더 자주
        {
            playerScan = 0.1f;
            foreach (PlayerController p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                { if (p.GetComponent<PlayerFx>() == null) p.gameObject.AddComponent<PlayerFx>(); if (p.GetComponent<PlayerFallBoost>() == null) p.gameObject.AddComponent<PlayerFallBoost>(); }   // 12-03 떨어질 때 더 빠르게
        }
        UpdatePlatforms();
        UpdateDoors();
        UpdateCapsules();
        UpdateHearts();
        UpdatePlatelets();
    }

    static Bounds BoundsOf(Component c)
    {
        Collider2D col = c.GetComponent<Collider2D>();
        if (col != null && col.enabled) return col.bounds;
        SpriteRenderer r = c.GetComponentInChildren<SpriteRenderer>();
        return r != null ? r.bounds : new Bounds(c.transform.position, Vector3.one);
    }

    // ---------- 나노 캡슐: 떠 있을 때 은은한 반짝 → 주우면 반짝 터짐 ----------
    void UpdateCapsules()
    {
        PlayerController pl = null;
        for (int i = capsules.Count - 1; i >= 0; i--)
        {
            Thing t = capsules[i];
            if (t.c == null || !t.c.gameObject.activeInHierarchy)
            {
                if (pl == null) pl = FindFirstObjectByType<PlayerController>();
                if (pl != null && Vector2.Distance(pl.transform.position, t.pos) < 3f)   // 플레이어가 옆에 있을 때 사라짐 = 주움
                {
                    GameFx.Flash(t.pos, 1.6f, new Color(0.6f, 1f, 0.9f, 0.85f), 0.15f);
                    GameFx.RingWave(t.pos, 0.2f, 1.8f, 0.25f, GameFx.HealTeal);
                    for (int k = 0; k < 8; k++)
                        GameFx.Sparkle(t.pos + Random.insideUnitCircle * 0.5f, Random.Range(0.3f, 0.5f), GameFx.HealTeal, Random.Range(0.3f, 0.5f));
                    for (int k = 0; k < 6; k++)
                        GameFx.Emit(GameFx.Dot, t.pos, new Vector2(Random.Range(-1f, 1f), Random.Range(2f, 4f)), 0.6f, 0.1f, 0.03f,
                            Color.white, new Color(0.4f, 1f, 0.85f, 0f), -1f, 1f);
                }
                capsules.RemoveAt(i);
                continue;
            }
            t.bounds = BoundsOf(t.c);
            t.pos = t.bounds.center;
            t.timer -= Time.deltaTime;
            if (t.timer <= 0f)
            {
                t.timer = Random.Range(0.35f, 0.7f);
                GameFx.Sparkle(t.pos + Random.insideUnitCircle * 0.45f, Random.Range(0.2f, 0.35f), new Color(0.7f, 1f, 0.95f), 0.5f);
            }
        }
    }

    // ---------- 감염핵: 평소 보라 맥박 → 맞을 때 번쩍 → 부서질 때 크게 터짐 ----------
    void UpdateHearts()
    {
        for (int i = hearts.Count - 1; i >= 0; i--)
        {
            Thing t = hearts[i];
            if (t.c == null)
            {
                Vector2 c = t.bounds.center;
                GameFx.Flash(c, 5f, new Color(0.85f, 0.5f, 1f, 0.9f), 0.25f);
                GameFx.RingWave(c, 0.5f, 7f, 0.5f, GameFx.InfectPurple);
                GameFx.RingWave(c, 0.3f, 4.5f, 0.4f, new Color(1f, 0.85f, 1f, 0.8f));
                GameFx.BloodDrops(c, 30, 9f, new Color(0.6f, 0.15f, 0.7f));
                GameFx.Debris(c, 16, 1f, 180f, 90f, new Color(0.5f, 0.1f, 0.35f), GameFx.InfectPurple);
                ScreenShake.Shake(0.45f, 0.4f);
                GameFx.HitStop(0.1f);
                hearts.RemoveAt(i);
                continue;
            }
            if (!t.c.gameObject.activeInHierarchy) continue;
            t.bounds = BoundsOf(t.c);
            int hp = HeartHpField != null ? (int)HeartHpField.GetValue(t.c) : 0;
            if (hp < t.hp)
            {
                GameFx.HitSpark(t.bounds.center, 1.4f, Color.white, GameFx.InfectPurple, 9);
                GameFx.BloodDrops(t.bounds.center, 8, 6f, new Color(0.6f, 0.15f, 0.7f));
                GameFx.HitStop(0.05f);
            }
            t.hp = hp;
            t.timer -= Time.deltaTime;
            if (t.timer <= 0f)
            {
                t.timer = 1.1f;
                GameFx.RingWave(t.bounds.center, Mathf.Max(t.bounds.size.x, 1f) * 0.6f, Mathf.Max(t.bounds.size.x, 1f) * 1.6f, 0.8f,
                    new Color(0.75f, 0.35f, 1f, 0.45f));
                GameFx.Flash(t.bounds.center, Mathf.Max(t.bounds.size.x, 1f) * 1.2f, new Color(0.7f, 0.3f, 0.95f, 0.25f), 0.5f);
            }
        }
    }

    // ---------- 감염된 혈소판(움직이는 발판): 보라색 기운이 살짝 피어오름 ----------
    void UpdatePlatelets()
    {
        foreach (Thing t in platelets)
        {
            if (t.c == null || !t.c.gameObject.activeInHierarchy) continue;
            t.timer -= Time.deltaTime;
            if (t.timer > 0f) continue;
            t.timer = 0.12f;
            Bounds b = BoundsOf(t.c);
            Vector2 at = new Vector2(Random.Range(b.min.x, b.max.x), b.max.y - 0.05f);
            GameFx.Emit(GameFx.Soft, at, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.6f, 1.2f)), Random.Range(0.6f, 0.9f),
                0.2f, Random.Range(0.4f, 0.6f), new Color(0.75f, 0.3f, 0.95f, 0.35f), new Color(0.5f, 0.1f, 0.7f, 0f), -0.3f, 1f);
        }
    }

    void Scan()
    {
        foreach (PlayerController p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            { if (p.GetComponent<PlayerFx>() == null) p.gameObject.AddComponent<PlayerFx>(); if (p.GetComponent<PlayerFallBoost>() == null) p.gameObject.AddComponent<PlayerFallBoost>(); }   // 12-03 떨어질 때 더 빠르게
        foreach (BossController b in FindObjectsByType<BossController>(FindObjectsSortMode.None))
            if (b.GetComponent<BossFx>() == null) b.gameObject.AddComponent<BossFx>();
        foreach (BossRoomController r in FindObjectsByType<BossRoomController>(FindObjectsSortMode.None))
            if (r.GetComponent<BossIntro>() == null) r.gameObject.AddComponent<BossIntro>();   // 보스방 입장 포효 연출

        platforms.RemoveAll(w => w.c == null);
        foreach (BreakablePlatform bp in FindObjectsByType<BreakablePlatform>(FindObjectsSortMode.None))
            if (!platforms.Exists(w => w.c == bp))
            {
                BoxCollider2D box = bp.GetComponent<BoxCollider2D>();
                if (box != null) platforms.Add(new Watch { c = bp, box = box, sr = bp.GetComponent<SpriteRenderer>(), was = box.enabled, bounds = box.bounds });
            }

        foreach (NanoCapsulePickup n in FindObjectsByType<NanoCapsulePickup>(FindObjectsSortMode.None))
            if (!capsules.Exists(t => t.c == n)) capsules.Add(new Thing { c = n, bounds = BoundsOf(n), pos = BoundsOf(n).center });
        foreach (InfectionHeart h in FindObjectsByType<InfectionHeart>(FindObjectsSortMode.None))
            if (!hearts.Exists(t => t.c == h))
                hearts.Add(new Thing { c = h, bounds = BoundsOf(h), hp = HeartHpField != null ? (int)HeartHpField.GetValue(h) : 0 });
        platelets.RemoveAll(t => t.c == null);
        foreach (MovingPlatform m in FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None))
            if (m.name.Contains("감염") && !platelets.Exists(t => t.c == m)) platelets.Add(new Thing { c = m });

        doors.RemoveAll(w => w.c == null);
        foreach (BossRoomDoor d in FindObjectsByType<BossRoomDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!doors.Exists(w => w.c == d)) doors.Add(new Watch { c = d, was = d.IsClosed && d.gameObject.activeInHierarchy, bounds = DoorBounds(d) });
        foreach (InfectedDoor d in FindObjectsByType<InfectedDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!doors.Exists(w => w.c == d)) doors.Add(new Watch { c = d, was = d.gameObject.activeInHierarchy, bounds = DoorBounds(d) });
    }

    static Bounds DoorBounds(Component d)
    {
        bool any = false;
        Bounds b = new Bounds(d.transform.position, Vector3.one);
        foreach (Collider2D c in d.GetComponentsInChildren<Collider2D>(true))
            if (!c.isTrigger && c.enabled && c.gameObject.activeInHierarchy) { if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
        if (!any)
            foreach (SpriteRenderer r in d.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.enabled && r.sprite != null) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        return b;
    }

    // ---------- 부서지는 발판 ----------
    void UpdatePlatforms()
    {
        foreach (Watch w in platforms)
        {
            if (w.c == null) continue;
            bool on = w.box.enabled;
            if (on) w.bounds = w.box.bounds;
            Bounds b = w.bounds;
            // 깜빡이는 중(그림이 흐려짐): 아래로 부스러기
            if (on && w.sr != null && w.sr.color.a < 0.9f)
            {
                w.timer -= Time.deltaTime;
                if (w.timer <= 0f)
                {
                    w.timer = 0.07f;
                    Vector2 at = new Vector2(Random.Range(b.min.x, b.max.x), b.min.y + 0.05f);
                    GameFx.Emit(GameFx.Chunks[Random.Range(0, GameFx.Chunks.Length)], at, new Vector2(Random.Range(-0.5f, 0.5f), -0.5f), 0.5f,
                        Random.Range(0.06f, 0.11f), 0.04f, GameFx.FloorChunk, new Color(0.6f, 0.15f, 0.25f, 0f), 14f, 0f, false, 1f, Random.Range(0f, 360f), Random.Range(-300f, 300f));
                }
            }
            // 부서짐: 파편이 아래로 와르르
            if (w.was && !on)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(b.size.x * 5f), 6, 20);
                for (int i = 0; i < n; i++)
                {
                    Vector2 at = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
                    GameFx.Debris(at, 1, 0.3f, 40f, 90f);
                }
                GameFx.Dust(b.center, 6, 0f, 2f, 0.45f);
            }
            w.was = on;
        }
    }

    // ---------- 문 열림: 녹아내리듯 흩어짐 ----------
    void UpdateDoors()
    {
        foreach (Watch w in doors)
        {
            if (w.c == null) continue;
            bool closed = w.c is BossRoomDoor bd ? bd.IsClosed && bd.gameObject.activeInHierarchy : w.c.gameObject.activeInHierarchy;
            if (closed) { w.bounds = DoorBounds(w.c); w.art = HasArt(w.c); }
            if (w.was && !closed && w.art) Dissolve(w.bounds);   // 그림 없는(안 보이는) 문은 흩어짐 없음 — 보스방 출구 (11-29)
            w.was = closed;
        }
    }

    static bool HasArt(Component d)
    {
        foreach (SpriteRenderer r in d.GetComponentsInChildren<SpriteRenderer>(false))
            if (r.sprite != null) return true;
        return false;
    }

    static void Dissolve(Bounds b)
    {
        int n = Mathf.Clamp(Mathf.RoundToInt(b.size.y * 8f), 12, 50);
        for (int i = 0; i < n; i++)
        {
            Vector2 at = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
            Color c = i % 3 == 0 ? GameFx.InfectPurple : new Color(0.6f, 0.1f, 0.25f);
            GameFx.Emit(GameFx.Chunks[Random.Range(0, GameFx.Chunks.Length)], at, new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-0.5f, 1.5f)),
                Random.Range(0.5f, 0.9f), Random.Range(0.12f, 0.25f), 0.03f, c, new Color(c.r, c.g, c.b, 0f), 6f, 1f, false, 1f, Random.Range(0f, 360f), Random.Range(-200f, 200f));
            if (i % 2 == 0)
                GameFx.Emit(GameFx.Soft, at, new Vector2(0f, Random.Range(0.3f, 1f)), Random.Range(0.5f, 0.8f), 0.4f, 0.9f,
                    new Color(0.75f, 0.35f, 0.9f, 0.45f), new Color(0.75f, 0.35f, 0.9f, 0f));
        }
        GameFx.Flash(b.center, Mathf.Max(b.size.x, b.size.y) * 0.7f, new Color(0.85f, 0.55f, 1f, 0.6f), 0.2f);
    }
}
