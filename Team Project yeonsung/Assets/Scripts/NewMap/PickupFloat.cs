using UnityEngine;

// 줍는 물건 그림을 둥실둥실 띄우고 뒤에서 빛나게 함 (11-30 더블 점프 항체). 그림(SpriteRenderer)이 꺼지면(주움) 한 번 터지는 빛 + 안내 글자
public class PickupFloat : MonoBehaviour
{
    public float bobHeight = 0.12f;
    public float bobTime = 1.6f;
    public Color glowColor = new Color(0.45f, 1f, 0.75f, 0.45f);
    [Tooltip("주웠을 때 화면 가운데 큰 글자 (비우면 안 띄움)")]
    public string pickupTitle = "";
    public string pickupSub = "";

    SpriteRenderer sr, glow;
    Vector3 basePos;
    float t, sparkleTimer;
    bool wasVisible = true;
    static Sprite soft;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        basePos = transform.localPosition;
        GameObject g = new GameObject("빛");
        g.transform.SetParent(transform, false);
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = Soft();
        if (sr != null) { glow.sortingLayerID = sr.sortingLayerID; glow.sortingOrder = sr.sortingOrder - 1; }
        float s = sr != null ? Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y) * 1.6f : 1.5f;
        g.transform.localScale = Vector3.one * s;
    }

    void Update()
    {
        if (sr == null) return;
        bool visible = sr.enabled;
        if (glow != null) glow.enabled = visible;
        if (wasVisible && !visible) Collected();
        wasVisible = visible;
        if (!visible) return;

        t += Time.deltaTime;
        transform.localPosition = basePos + Vector3.up * Mathf.Sin(t / bobTime * Mathf.PI * 2f) * bobHeight;
        float pulse = 0.75f + 0.25f * Mathf.Sin(t * 3f);
        glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * pulse);

        sparkleTimer -= Time.deltaTime;
        if (sparkleTimer <= 0f)
        {
            sparkleTimer = Random.Range(0.35f, 0.7f);
            Bounds b = sr.bounds;
            GameFx.Sparkle(new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y)), 0.3f, new Color(0.8f, 1f, 0.9f));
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
}
