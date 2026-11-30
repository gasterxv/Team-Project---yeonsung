using UnityEngine;

// 중요한 줍는 물건 (11-30 더블 점프 항체): 아주 조금씩 위아래로 둥실 + '중요한 템' 약한 이펙트
//   뒤에서 은은한 빛 · 천천히 도는 빛줄기 · 2.5초마다 퍼지는 옅은 빛 고리 · 위로 올라가는 작은 빛 알갱이 · 가끔 반짝
// 그림(SpriteRenderer)이 꺼지면(주움) 한 번 터지는 빛 + 안내 글자
public class PickupFloat : MonoBehaviour
{
    [Tooltip("위아래로 움직이는 높이 (칸, 아주 조금)")]
    public float bobHeight = 0.1f;
    [Tooltip("한 번 오르내리는 시간 (초)")]
    public float bobTime = 2.4f;
    public Color glowColor = new Color(0.45f, 1f, 0.75f, 0.4f);
    [Tooltip("주웠을 때 화면 가운데 큰 글자 (비우면 안 띄움)")]
    public string pickupTitle = "";
    public string pickupSub = "";

    SpriteRenderer sr, glow, rays;
    Vector3 baseWorld;
    float t, sparkleTimer, ringTimer = 1f, moteTimer;
    bool wasVisible = true;
    static Sprite soft, raySprite;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        baseWorld = transform.position;
        float size = sr != null && sr.sprite != null ? Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y) : 1.2f;
        rays = MakeChild("빛줄기", RaySprite(), size * 2.4f, -2);
        glow = MakeChild("빛", Soft(), size * 1.7f, -1);
    }

    SpriteRenderer MakeChild(string name, Sprite sprite, float worldSize, int orderOffset)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(transform, false);
        SpriteRenderer r = g.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        if (sr != null) { r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + orderOffset; }
        Vector3 ls = transform.lossyScale;
        float k = worldSize / Mathf.Max(0.01f, sprite.bounds.size.x);
        g.transform.localScale = new Vector3(k / Mathf.Abs(ls.x), k / Mathf.Abs(ls.y), 1f);
        return r;
    }

    void Update()
    {
        if (sr == null) return;
        bool visible = sr.enabled;
        if (glow != null) glow.enabled = visible;
        if (rays != null) rays.enabled = visible;
        if (wasVisible && !visible) Collected();
        wasVisible = visible;
        if (!visible) return;

        t += Time.deltaTime;
        // 아주 조금씩 둥실 (세상 기준 칸 단위)
        transform.position = baseWorld + Vector3.up * Mathf.Sin(t / bobTime * Mathf.PI * 2f) * bobHeight;

        float pulse = 0.8f + 0.2f * Mathf.Sin(t * 2.2f);
        glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * pulse);
        rays.transform.localRotation = Quaternion.Euler(0f, 0f, t * 12f);   // 천천히 도는 빛줄기
        rays.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.16f + 0.05f * Mathf.Sin(t * 1.5f));

        Bounds b = sr.bounds;
        // 2.5초마다 옅은 빛 고리
        ringTimer -= Time.deltaTime;
        if (ringTimer <= 0f)
        {
            ringTimer = 2.5f;
            GameFx.RingWave(b.center, b.size.y * 0.35f, b.size.y * 1.2f, 1f, new Color(glowColor.r, glowColor.g, glowColor.b, 0.35f));
        }
        // 위로 올라가는 작은 빛 알갱이
        moteTimer -= Time.deltaTime;
        if (moteTimer <= 0f)
        {
            moteTimer = Random.Range(0.25f, 0.45f);
            Vector2 at = new Vector2(b.center.x + Random.Range(-0.5f, 0.5f) * b.size.x, b.min.y + Random.Range(0f, 0.4f) * b.size.y);
            float size = Random.Range(0.1f, 0.16f);
            GameFx.Emit(GameFx.Soft, at, new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.35f, 0.6f)), Random.Range(1f, 1.5f),
                size, size * 0.5f, new Color(0.7f, 1f, 0.85f, 0.7f), new Color(0.7f, 1f, 0.85f, 0f));
        }
        // 가끔 반짝
        sparkleTimer -= Time.deltaTime;
        if (sparkleTimer <= 0f)
        {
            sparkleTimer = Random.Range(0.6f, 1.1f);
            GameFx.Sparkle(new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y)), 0.28f, new Color(0.85f, 1f, 0.92f));
        }
    }

    void Collected()
    {
        Vector2 c = sr.bounds.center;
        GameFx.RingWave(c, 0.3f, 3f, 0.45f, new Color(0.55f, 1f, 0.8f, 0.9f));
        GameFx.Flash(c, 2.5f, new Color(0.8f, 1f, 0.9f, 0.8f), 0.18f);
        for (int i = 0; i < 6; i++) GameFx.Sparkle(c + Random.insideUnitCircle * 0.8f, 0.45f, new Color(0.8f, 1f, 0.9f));
        if (!string.IsNullOrEmpty(pickupTitle)) ScreenAnnouncer.Show(pickupTitle, pickupSub, 2.2f);
    }

    static Sprite Soft()
    {
        if (soft != null) return soft;
        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float r = new Vector2(x - (s - 1) * 0.5f, y - (s - 1) * 0.5f).magnitude / (s * 0.5f);
                float a = Mathf.Clamp01(1f - r);
                px[y * s + x] = new Color(1f, 1f, 1f, a * a);
            }
        tex.SetPixels(px); tex.Apply();
        soft = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return soft;
    }

    // 부드러운 빛줄기 8개 (가운데에서 바깥으로 흐려짐)
    static Sprite RaySprite()
    {
        if (raySprite != null) return raySprite;
        const int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 d = new Vector2(x - (s - 1) * 0.5f, y - (s - 1) * 0.5f);
                float r = d.magnitude / (s * 0.5f);
                float ang = Mathf.Atan2(d.y, d.x);
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 6f);   // 8갈래
                float a = ray * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 3f);   // 가운데·바깥은 흐리게
                px[y * s + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px); tex.Apply();
        raySprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return raySprite;
    }
}
