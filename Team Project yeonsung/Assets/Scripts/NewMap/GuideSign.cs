using UnityEngine;
using UnityEngine.UI;

// 안내 팻말 (11-29). 맵 곳곳의 떠 있던 안내 글자 대신, 필요한 자리에 팻말을 세움.
// 플레이어가 가까이 오면 팻말이 빛나고, 화면 오른쪽 위에 조작법 설명창이 스르륵 내려옴 (멀어지면 올라가 사라짐).
// 설명 한 줄 = "키 키|설명" (키는 띄어쓰기로 여러 개, 키 없이 "|설명"이면 작은 도움말 줄)
// 팻말 그림·자리는 메뉴 "Tools/새맵/24. 안내 팻말 세우기"가 만듦.
public class GuideSign : MonoBehaviour
{
    public string title = "조작법";
    [TextArea] public string[] rows = { "← →|이동" };
    [Tooltip("플레이어가 이 안(가로·세로 칸)에 오면 설명창이 뜸")]
    public Vector2 range = new Vector2(2.6f, 3f);
    [Tooltip("팻말 빛·설명창 테두리 색 (기본 청록. 빨강 = '아직 못 가는 길' 같은 경고 팻말)")]
    public Color accent = new Color(0.4f, 1f, 0.95f);

    static GuideSign current;   // 지금 설명창에 보여 주는 팻말 (가장 가까운 것)
    float currentDist;

    SpriteRenderer glow;
    float glowAmount, timer;
    static PlayerController player;
    static float nextFind;
    static Sprite softSprite;

    void Start()
    {
        GameObject g = new GameObject("팻말 빛");
        g.transform.SetParent(transform, false);
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = Soft();
        SpriteRenderer me = GetComponent<SpriteRenderer>();
        if (me != null)
        {
            glow.sortingLayerID = me.sortingLayerID;
            glow.sortingOrder = me.sortingOrder - 1;
            Bounds b = me.bounds;
            // 판(위쪽) 가운데 뒤
            g.transform.position = new Vector3(b.center.x, b.min.y + b.size.y * 0.77f, 0f);
            float s = b.size.x * 2.6f / Mathf.Max(0.01f, transform.lossyScale.x);
            g.transform.localScale = new Vector3(s, s * 0.75f, 1f);

            // 12-04 네온: 팻말 모양 그대로 팻말 색으로 칠한 사본을 조금 크게 뒤에 깔아 테두리가 네온처럼 빛나게
            GameObject n = new GameObject("네온 테두리");
            n.transform.SetParent(transform, false);
            neon = n.AddComponent<SpriteRenderer>();
            neon.sprite = me.sprite;
            neon.sortingLayerID = me.sortingLayerID;
            neon.sortingOrder = me.sortingOrder - 1;
            // 판 가운데를 기준으로 키움 (기준점이 받침 아래라서 그냥 키우면 위로 밀림)
            Vector3 board = new Vector3(b.center.x, b.min.y + b.size.y * 0.77f, 0f);
            n.transform.localScale = Vector3.one * 1.16f;
            n.transform.position = transform.position + (transform.position - board) * 0.16f;
            boardCenter = board;
            boardTop = b.max.y;
            boardWidth = b.size.x;
        }
        GuidePanel.Ensure();
    }

    // 네온 효과 상태
    SpriteRenderer neon;
    Vector3 boardCenter;
    float boardTop, boardWidth, nextFlicker = 2f, flickerUntil, nextMote = 0.5f;
    bool wasShown;

    void OnDisable() { if (current == this) current = null; }

    void Update()
    {
        if (player == null && Time.unscaledTime >= nextFind)
        {
            player = FindFirstObjectByType<PlayerController>();
            nextFind = Time.unscaledTime + 1f;
        }
        bool near = false;
        float dist = float.MaxValue;
        if (player != null && player.isActiveAndEnabled)
        {
            Vector2 d = (Vector2)player.transform.position - (Vector2)transform.position;
            near = Mathf.Abs(d.x) < range.x && d.y > -1f && d.y < range.y;
            dist = Mathf.Abs(d.x);
        }

        if (near && (current == null || current == this || dist < current.currentDist)) { current = this; currentDist = dist; }
        else if (!near && current == this) current = null;

        bool shown = current == this;
        glowAmount = Mathf.MoveTowards(glowAmount, shown ? 1f : 0f, Time.deltaTime * 4f);
        timer += Time.deltaTime;
        // 네온처럼 가끔 짧게 깜빡 (몇 초에 한 번, 0.06~0.12초)
        if (timer >= nextFlicker)
        {
            flickerUntil = timer + Random.Range(0.06f, 0.12f);
            nextFlicker = timer + Random.Range(2.5f, 6f);
        }
        float flick = timer < flickerUntil ? 0.35f : 1f;
        if (glow != null)
        {
            float idle = 0.45f + 0.12f * Mathf.Sin(timer * 2.4f);   // 멀리서도 숨 쉬듯 빛남 → 읽을 것이 있다는 표시
            glow.color = new Color(accent.r, accent.g, accent.b, Mathf.Lerp(idle, 0.9f, glowAmount) * flick);
        }
        if (neon != null)
        {
            float a = Mathf.Lerp(0.8f + 0.15f * Mathf.Sin(timer * 3.1f), 1f, glowAmount) * flick;
            neon.color = new Color(accent.r, accent.g, accent.b, a);
        }
        // 작은 빛 알갱이가 판 위로 피어오름 (가까이 가면 더 자주)
        if (timer >= nextMote && neon != null)
        {
            nextMote = timer + (shown ? Random.Range(0.12f, 0.25f) : Random.Range(0.6f, 1.2f));
            Vector2 at = new Vector2(boardCenter.x + Random.Range(-boardWidth * 0.4f, boardWidth * 0.4f), boardTop - 0.05f);
            GameFx.Emit(GameFx.Dot, at, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.35f, 0.7f)), Random.Range(0.7f, 1.2f),
                Random.Range(0.13f, 0.2f), 0.02f, new Color(Mathf.Lerp(accent.r, 1f, 0.4f), Mathf.Lerp(accent.g, 1f, 0.4f), Mathf.Lerp(accent.b, 1f, 0.4f), 1f), new Color(accent.r, accent.g, accent.b, 0f));
        }
        // 설명창이 뜨는 순간 한 번 빛 고리가 퍼짐
        if (shown && !wasShown && neon != null)
        {
            GameFx.RingWave(boardCenter, 0.3f, boardWidth * 1.6f, 0.4f, new Color(accent.r, accent.g, accent.b, 0.8f), 0.75f);
            GameFx.Flash(boardCenter, boardWidth * 1.3f, new Color(accent.r, accent.g, accent.b, 0.5f), 0.12f);
        }
        wasShown = shown;
    }

    public static GuideSign Current => current;

    static Sprite Soft()
    {
        if (softSprite != null) return softSprite;
        const int s = 64;
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float r = new Vector2(x - (s - 1) * 0.5f, y - (s - 1) * 0.5f).magnitude / (s * 0.5f);
                float a = Mathf.Clamp01(1f - r);
                px[y * s + x] = new Color(1f, 1f, 1f, a * a);
            }
        t.SetPixels(px); t.Apply();
        softSprite = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return softSprite;
    }
}

// 화면 오른쪽 위 설명창 (하나만 있음). 지금 팻말(GuideSign.Current)의 내용을 보여 줌.
public class GuidePanel : MonoBehaviour
{
    static GuidePanel instance;
    static readonly Color Cyan = new Color(0.4f, 1f, 0.95f);

    RectTransform box;
    CanvasGroup group;
    GuideSign shownSign;
    float show;   // 0 = 숨김, 1 = 다 올라옴

    public static void Ensure()
    {
        if (instance != null) return;
        GameObject g = new GameObject("안내 팻말 설명창");
        Canvas c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 80;
        CanvasScaler cs = g.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        instance = g.AddComponent<GuidePanel>();
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void Update()
    {
        GuideSign want = GuideSign.Current;
        // 다른 팻말로 바뀌면 내려갔다가 새 내용으로 다시 올라옴
        bool up = want != null && want == shownSign;
        show = Mathf.MoveTowards(show, up ? 1f : 0f, Time.unscaledDeltaTime * (up ? 5f : 7f));
        if (show <= 0f && want != shownSign)
        {
            shownSign = want;
            Build(shownSign);
        }
        if (box != null)
        {
            float e = 1f - (1f - show) * (1f - show);   // 처음 빠르고 끝에 부드럽게
            box.anchoredPosition = new Vector2(-40f, Mathf.Lerp(10f, -40f, e));   // 위에서 내려옴
            group.alpha = e;
        }
    }

    // ---------------- 만들기 ----------------
    const float Width = 760f, Pad = 28f, HeaderH = 66f, RowH = 64f, TipH = 40f;

    void Build(GuideSign s)
    {
        if (box != null) Destroy(box.gameObject);
        box = null;
        if (s == null) return;
        Color A = s.accent;   // 팻말마다 테두리·아이콘 색 (기본 청록)

        // 크게 보여 줄 줄('!|글')이 길면 설명창을 그만큼 넓힘
        float W = Width;
        foreach (string r in s.rows) if (IsBig(r)) W = Mathf.Max(W, Pad * 2f + 24f + (r.Length - 2) * BigSize * 0.93f);
        float h = Pad + HeaderH + 10f;
        foreach (string r in s.rows) h += IsBig(r) ? BigH : IsTip(r) ? TipH : RowH;
        h += Pad - 8f;

        GameObject g = new GameObject("설명창", typeof(RectTransform));
        box = (RectTransform)g.transform;
        box.SetParent(transform, false);
        // 화면 오른쪽 위 (왼쪽 위 상태창·주사기·아이콘과 안 겹치고, 아래쪽 캐릭터·땅을 가리지 않음)
        box.anchorMin = box.anchorMax = new Vector2(1f, 1f);
        box.pivot = new Vector2(1f, 1f);
        box.sizeDelta = new Vector2(W, h);
        group = g.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // 바깥 빛, 바탕, 테두리
        Img(box, "바깥 빛", UiArt.Glow, new Color(A.r, A.g, A.b, 0.22f), -30f);
        Img(box, "바탕", UiArt.Round, new Color(0.09f, 0.02f, 0.05f, 0.93f), 0f);
        Img(box, "테두리", UiArt.Outline, new Color(A.r, A.g, A.b, 0.85f), 0f);

        // 머리: 동그라미 i + 제목 + 가는 줄
        float y = -Pad;
        RectTransform icon = Rect(box, "i 동그라미", new Vector2(Pad + 22f, y - HeaderH * 0.5f + 4f), new Vector2(44f, 44f));
        Image ic = icon.gameObject.AddComponent<Image>();
        ic.sprite = UiArt.Circle; ic.color = A; ic.raycastTarget = false;
        Label(icon, "i", 30, new Color(0.08f, 0.02f, 0.05f), FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(44f, 44f));
        Label(box, s.title, 34, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft,
            new Vector2(Pad + 60f + 300f, y - HeaderH * 0.5f + 4f), new Vector2(600f, HeaderH));
        RectTransform line = Rect(box, "가는 줄", new Vector2(W * 0.5f, y - HeaderH + 2f), new Vector2(W - Pad * 2f, 2f));
        Image li = line.gameObject.AddComponent<Image>();
        li.color = new Color(A.r, A.g, A.b, 0.3f); li.raycastTarget = false;
        y -= HeaderH + 10f;

        foreach (string r in s.rows)
        {
            if (IsBig(r))
            {
                // 12-04: 꼭 읽어야 할 한 줄은 크고 굵게, 팻말 색을 섞어서
                Label(box, r.Substring(2), BigSize, Color.Lerp(Color.white, A, 0.45f), FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(Pad + 6f + (W - Pad * 2f) * 0.5f, y - BigH * 0.5f), new Vector2(W - Pad * 2f, BigH));
                y -= BigH;
                continue;
            }
            if (IsTip(r))
            {
                Label(box, "· " + r.Substring(r.IndexOf('|') + 1), 23, Color.Lerp(new Color(0.95f, 0.95f, 0.95f, 0.9f), A, 0.35f), FontStyle.Normal, TextAnchor.MiddleLeft,
                    new Vector2(Pad + 6f + 340f, y - TipH * 0.5f), new Vector2(680f, TipH));
                y -= TipH;
                continue;
            }
            string[] parts = r.Split('|');
            string[] keys = parts[0].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            float x = Pad;
            foreach (string k in keys) x += KeyCap(box, k, new Vector2(x, y - RowH * 0.5f)) + 8f;
            x = Mathf.Max(x + 14f, Pad + 150f);   // 설명 글자는 줄 맞춤
            string desc = parts.Length > 1 ? parts[1] : "";
            Label(box, desc, 27, new Color(0.95f, 0.9f, 0.92f), FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(x + (W - Pad - x) * 0.5f, y - RowH * 0.5f), new Vector2(W - Pad - x, RowH));
            y -= RowH;
        }
    }

    static bool IsTip(string r) { return r.StartsWith("|"); }
    // "!|글" = 크게 보여 줄 줄 (12-04)
    static bool IsBig(string r) { return r.StartsWith("!|"); }
    const float BigH = 58f;
    const int BigSize = 30;

    // 키보드 키 모양 (아래에 그림자를 깔아 눌리는 단추처럼). 왼쪽 끝 x, 가운데 y. 너비를 돌려줌
    static float KeyCap(RectTransform parent, string key, Vector2 leftMid)
    {
        float w = Mathf.Max(52f, 22f + key.Length * 17f), hgt = 48f;
        RectTransform shadow = Rect(parent, "키 그림자 " + key, new Vector2(leftMid.x + w * 0.5f, leftMid.y - 4f), new Vector2(w, hgt));
        Image si = shadow.gameObject.AddComponent<Image>();
        si.sprite = UiArt.Round; si.type = Image.Type.Sliced; si.pixelsPerUnitMultiplier = 1.8f; si.color = new Color(0.25f, 0.55f, 0.55f); si.raycastTarget = false;
        RectTransform cap = Rect(parent, "키 " + key, new Vector2(leftMid.x + w * 0.5f, leftMid.y), new Vector2(w, hgt));
        Image ci = cap.gameObject.AddComponent<Image>();
        ci.sprite = UiArt.Round; ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = 1.8f; ci.color = new Color(0.9f, 0.98f, 0.97f); ci.raycastTarget = false;
        Label(cap, key, key.Length > 2 ? 22 : 28, new Color(0.1f, 0.03f, 0.07f), FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(w, hgt));
        return w;
    }

    // 위 왼쪽 기준 좌표(pos.x 오른쪽, pos.y 아래로 음수)에 가운데를 둠
    static RectTransform Rect(RectTransform parent, string name, Vector2 center, Vector2 size)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(parent, false);
        bool isBox = parent.GetComponent<CanvasGroup>() != null;
        rt.anchorMin = rt.anchorMax = isBox ? new Vector2(0f, 1f) : new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = center;
        rt.sizeDelta = size;
        return rt;
    }

    static void Img(RectTransform parent, string name, Sprite sprite, Color color, float grow)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(grow, grow); rt.offsetMax = new Vector2(-grow, -grow);   // grow가 음수면 바깥으로 넓힘
        Image i = g.AddComponent<Image>();
        i.sprite = sprite; i.type = Image.Type.Sliced; i.color = color; i.raycastTarget = false;
    }

    static void Label(RectTransform parent, string text, int size, Color color, FontStyle style, TextAnchor anchor, Vector2 center, Vector2 boxSize)
    {
        RectTransform rt = Rect(parent, "글자", center, boxSize);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Shadow sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.5f); sh.effectDistance = new Vector2(1.5f, -1.5f);
    }
}

// 설명창에 쓰는 둥근 그림들 (코드로 그림)
static class UiArt
{
    static Sprite round, outline, glow, circle;
    public static Sprite Round => round != null ? round : (round = Make(64, 18f, 0f, 0f));
    public static Sprite Outline => outline != null ? outline : (outline = Make(64, 18f, 2.5f, 0f));
    public static Sprite Glow => glow != null ? glow : (glow = Make(128, 18f, 0f, 30f));
    public static Sprite Circle => circle != null ? circle : (circle = Make(64, 32f, 0f, 0f, false));

    // size 정사각, 모서리 반지름 radius. line > 0 이면 그 두께의 테두리만, soft > 0 이면 가장자리가 그만큼 흐림
    static Sprite Make(int size, float radius, float line, float soft, bool sliced = true)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[size * size];
        float half = size * 0.5f;
        float inner = soft > 0f ? half - soft : half;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // 둥근 네모까지 거리 (안쪽 음수)
                float qx = Mathf.Abs(x + 0.5f - half) - (inner - radius), qy = Mathf.Abs(y + 0.5f - half) - (inner - radius);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float a;
                if (soft > 0f) a = Mathf.Pow(Mathf.Clamp01(1f - d / soft), 2f) * (d < 0f ? 0f : 1f);   // 바깥으로만 퍼지는 빛
                else if (line > 0f) a = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + line + 0.5f);
                else a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px); t.Apply();
        float b = sliced ? (soft > 0f ? soft + radius : radius + 2f) : 0f;
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }
}
