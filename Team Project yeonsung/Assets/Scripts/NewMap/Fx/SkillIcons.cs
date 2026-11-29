using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

// 대쉬(Space)·특수공격(C) 아이콘 (11-29). 플레이어 상태창(왼쪽 위) 바로 아래에 동그란 아이콘 두 개.
//  - 쓰면 어두운 덮개가 시계 방향으로 걷히며 쿨타임이 차오르고, 가운데에 남은 초
//  - 다 차면 아이콘이 한 번 반짝
//  - 공중에서 대쉬를 이미 썼으면(땅에 닿아야 다시 씀) 흐리게
// 아이콘 그림은 코드로 그린 임시 그림 (나중에 작가님 그림이 오면 dashIcon / specialIcon에 넣으면 됨)
// PlayerController는 안 고치고 쿨타임 값만 읽음.
public class SkillIcons : MonoBehaviour
{
    public Sprite dashIcon, specialIcon;   // 비워 두면 코드로 그린 그림
    const float Size = 76f;

    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly FieldInfo NextDash = typeof(PlayerController).GetField("nextDashTime", F);
    static readonly FieldInfo NextSpecial = typeof(PlayerController).GetField("nextSpecialTime", F);
    static readonly FieldInfo AirDashUsed = typeof(PlayerController).GetField("airDashUsed", F);

    class Icon
    {
        public RectTransform root;
        public Image symbol, cover, ring, flash;
        public Text seconds;
        public bool wasCooling;
        public float flashLeft;
    }

    GameObject canvasObj;
    RectTransform canvasRect, group;
    Icon dash, special;
    PlayerController player;
    float findTimer, placeTimer;

    void Start()
    {
        canvasObj = new GameObject("기술 아이콘", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        Canvas c = canvasObj.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 85;
        CanvasScaler s = canvasObj.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;
        canvasRect = (RectTransform)canvasObj.transform;

        GameObject g = new GameObject("아이콘 묶음", typeof(RectTransform));
        g.transform.SetParent(canvasObj.transform, false);
        group = (RectTransform)g.transform;
        group.anchorMin = group.anchorMax = Vector2.zero;
        group.pivot = new Vector2(0f, 1f);
        group.anchoredPosition = new Vector2(40f, 900f);

        dash = MakeIcon("대쉬", dashIcon != null ? dashIcon : DrawSymbol(true), "Space", 0f);
        special = MakeIcon("특수공격", specialIcon != null ? specialIcon : DrawSymbol(false), "C", Size + 22f);
        canvasObj.SetActive(false);
    }

    Icon MakeIcon(string name, Sprite symbol, string key, float x)
    {
        Icon ic = new Icon();
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(group, false);
        ic.root = (RectTransform)g.transform;
        ic.root.anchorMin = ic.root.anchorMax = new Vector2(0f, 1f);
        ic.root.pivot = new Vector2(0.5f, 0.5f);
        ic.root.anchoredPosition = new Vector2(x + Size * 0.5f, -Size * 0.5f);
        ic.root.sizeDelta = new Vector2(Size, Size);

        Img(ic.root, "바탕", Disc, new Color(0.05f, 0.08f, 0.12f, 0.75f), 1f);
        ic.symbol = Img(ic.root, "그림", symbol, new Color(0.85f, 0.97f, 1f), 0.72f);
        ic.cover = Img(ic.root, "쿨타임 덮개", Disc, new Color(0f, 0f, 0f, 0.68f), 1f);
        ic.cover.type = Image.Type.Filled;
        ic.cover.fillMethod = Image.FillMethod.Radial360;
        ic.cover.fillOrigin = (int)Image.Origin360.Top;
        ic.cover.fillClockwise = false;   // 덮개가 시계 방향으로 걷힘
        ic.ring = Img(ic.root, "테두리", RingSprite, new Color(0.55f, 0.9f, 1f, 0.9f), 1f);
        ic.flash = Img(ic.root, "반짝", Disc, new Color(1f, 1f, 1f, 0f), 1f);

        ic.seconds = Label(ic.root, "남은 초", 26, Vector2.zero, FontStyle.Bold);
        Text k = Label(ic.root, "키", 18, new Vector2(0f, -Size * 0.5f - 14f), FontStyle.Bold);
        k.text = key;
        k.color = new Color(0.85f, 0.95f, 1f, 0.9f);
        return ic;
    }

    static Image Img(Transform parent, string name, Sprite s, Color c, float scale)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(Size, Size) * scale;
        Image im = g.GetComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    static Text Label(Transform parent, string name, int size, Vector2 pos, FontStyle style)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
        g.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(120f, 36f);
        Text t = g.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.raycastTarget = false;
        g.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
        return t;
    }

    void Update()
    {
        if (canvasObj == null || dash == null || special == null) return;   // Play 중 코드가 다시 불러와지면 아이콘 정보가 비어서 (오류 방지)
        findTimer -= Time.unscaledDeltaTime;
        if ((player == null || !player.isActiveAndEnabled) && findTimer <= 0f)
        {
            findTimer = 0.3f;
            PlayerController found = FindFirstObjectByType<PlayerController>();
            if (found != null) player = found;   // 보스 포효 중엔 잠깐 꺼져 있어도 그대로 보임
        }
        bool show = player != null && !player.IsDead;
        if (canvasObj.activeSelf != show) canvasObj.SetActive(show);
        if (!show) return;

        placeTimer -= Time.unscaledDeltaTime;
        if (placeTimer <= 0f) { placeTimer = 1f; PlaceUnderHud(); }

        float dashLeft = NextDash != null ? (float)NextDash.GetValue(player) - Time.time : 0f;
        bool airUsed = AirDashUsed != null && (bool)AirDashUsed.GetValue(player) && !PlayerStateReader.IsGrounded(player);
        Refresh(dash, dashLeft, player.dashCooldown, PlayerStateReader.IsDashing(player), airUsed);
        float specialLeft = NextSpecial != null ? (float)NextSpecial.GetValue(player) - Time.time : 0f;
        Refresh(special, specialLeft, player.specialCooldown, PlayerStateReader.IsSpecialAttacking(player), false);
    }

    void Refresh(Icon ic, float left, float total, bool active, bool blocked)
    {
        bool cooling = left > 0.01f && total > 0f;
        ic.cover.fillAmount = cooling ? Mathf.Clamp01(left / total) : (blocked ? 1f : 0f);
        ic.cover.color = blocked && !cooling ? new Color(0f, 0f, 0f, 0.45f) : new Color(0f, 0f, 0f, 0.68f);
        ic.seconds.text = cooling && left >= 0.1f ? (left >= 1f ? Mathf.CeilToInt(left).ToString() : left.ToString("0.0")) : "";
        ic.symbol.color = active ? Color.white : cooling || blocked ? new Color(0.6f, 0.68f, 0.75f) : new Color(0.85f, 0.97f, 1f);
        ic.ring.color = active ? new Color(1f, 1f, 1f, 1f) : cooling || blocked ? new Color(0.35f, 0.5f, 0.6f, 0.7f) : new Color(0.55f, 0.9f, 1f, 0.95f);

        // 다 찼을 때 한 번 반짝 + 살짝 커졌다 돌아옴
        if (ic.wasCooling && !cooling) ic.flashLeft = 0.35f;
        ic.wasCooling = cooling;
        float k = 0f;
        if (ic.flashLeft > 0f) { ic.flashLeft -= Time.unscaledDeltaTime; k = Mathf.Clamp01(ic.flashLeft / 0.35f); }
        ic.flash.color = new Color(0.8f, 0.97f, 1f, 0.75f * k);
        float pop = active ? 1.08f : 1f + 0.18f * k;
        ic.root.localScale = Vector3.one * pop;
    }

    // 플레이어 상태창(PlayerHUDDisplay) 바로 아래 왼쪽에 둠. 상태창 크기는 게임 중에 직접 잼
    readonly Vector3[] corners = new Vector3[4];
    void PlaceUnderHud()
    {
        Vector2 size = canvasRect.rect.size;
        float left = float.MaxValue, low = float.MaxValue;
        PlayerHUDDisplay hud = FindFirstObjectByType<PlayerHUDDisplay>();
        if (hud != null)
            foreach (Graphic g in hud.GetComponentsInChildren<Graphic>())
            {
                if (!g.enabled || !g.gameObject.activeInHierarchy || g.color.a < 0.05f) continue;
                Canvas c = g.canvas;
                Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
                g.rectTransform.GetWorldCorners(corners);
                foreach (Vector3 w in corners)
                {
                    Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, w);
                    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local)) continue;
                    local += size * 0.5f;
                    if (local.y < size.y * 0.6f) continue;
                    left = Mathf.Min(left, local.x);
                    low = Mathf.Min(low, local.y);
                }
            }
        group.anchoredPosition = left < float.MaxValue ? new Vector2(left + 6f, low - 16f) : new Vector2(40f, size.y - 150f);
    }

    // ---------------- 코드로 그린 임시 그림 ----------------
    static Sprite disc, ringSprite;
    static Sprite Disc { get { if (disc == null) disc = Draw((u, v) => Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * 40f)); return disc; } }
    static Sprite RingSprite
    {
        get
        {
            if (ringSprite == null) ringSprite = Draw((u, v) => { float d = Mathf.Sqrt(u * u + v * v); return Mathf.Clamp01((1f - d) * 40f) * Mathf.Clamp01((d - 0.9f) * 40f); });
            return ringSprite;
        }
    }

    // 대쉬 = 오른쪽으로 겹친 화살표 두 개 + 뒤쪽 속도선 / 특수공격 = 아래로 내리꽂는 번개 화살표
    static Sprite DrawSymbol(bool isDash)
    {
        if (isDash)
            return Draw((u, v) =>
            {
                float a = 0f;
                for (int i = 0; i < 2; i++)
                {
                    float cx = 0.05f + i * 0.38f;
                    a = Mathf.Max(a, Line(u, v, cx - 0.3f, 0.45f, cx + 0.12f, 0f, 0.11f));
                    a = Mathf.Max(a, Line(u, v, cx + 0.12f, 0f, cx - 0.3f, -0.45f, 0.11f));
                }
                for (int i = -1; i <= 1; i++)
                    a = Mathf.Max(a, Line(u, v, -0.85f, i * 0.28f, -0.4f + Mathf.Abs(i) * 0.12f, i * 0.28f, 0.06f));
                return a;
            });
        return Draw((u, v) =>
        {
            float a = 0f;
            a = Mathf.Max(a, Line(u, v, 0.18f, 0.8f, -0.18f, 0.32f, 0.1f));
            a = Mathf.Max(a, Line(u, v, -0.18f, 0.32f, 0.16f, 0.12f, 0.1f));
            a = Mathf.Max(a, Line(u, v, 0.16f, 0.12f, 0f, -0.3f, 0.1f));
            // 화살촉 (아래 삼각형)
            if (v < -0.2f && v > -0.82f && Mathf.Abs(u) < (v + 0.82f) * 0.62f) a = 1f;
            // 땅 표시
            a = Mathf.Max(a, Line(u, v, -0.7f, -0.9f, 0.7f, -0.9f, 0.05f));
            return a;
        });
    }

    static float Line(float u, float v, float x0, float y0, float x1, float y1, float w)
    {
        float dx = x1 - x0, dy = y1 - y0;
        float t = Mathf.Clamp01(((u - x0) * dx + (v - y0) * dy) / (dx * dx + dy * dy));
        float px = x0 + dx * t - u, py = y0 + dy * t - v;
        return Mathf.Clamp01((w - Mathf.Sqrt(px * px + py * py)) * 60f);
    }

    delegate float Shape(float u, float v);
    static Sprite Draw(Shape f)
    {
        const int n = 128;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color32[] px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(f(u, v)));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
