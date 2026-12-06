using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// [11-30] 설정창 (작가님 그림: Assets/Map/NewMapArt/UI/설정창/). 타이틀의 SETTING 버튼(TitleMenu.OnSetting)이 이 오브젝트를 켜고 끔.
// 켜지면 화면을 어둡게 하고 그 위에 설정창. 사운드: 마스터 볼륨 / 배경 음악(BGM) / 효과음(SFX) 조절바 (값은 GameAudioSettings에 저장)
// 닫기: 아래 '나가기' 버튼 · 오른쪽 위 X · ESC · 창 바깥 클릭
// 화면은 처음 켜질 때 코드로 만듦 (그림 위 글자·줄 자리에 맞춤, 그림 좌표 = 1920×1080 기준 왼쪽 위 0)
public class SettingsWindow : MonoBehaviour
{
    [Header("작가님 그림 (메뉴 33이 연결)")]
    public Sprite panelSprite;      // 설정창
    public Sprite barEmptySprite;   // 조절바_비움
    public Sprite barFillSprite;    // 조절바_채움
    public Sprite knobSprite;       // 조절버튼
    public Sprite exitSprite;       // 나가기-1
    public Sprite exitHoverSprite;  // 나가기-2

    [Tooltip("설정창 그림 크기 배율 (아래 나가기 버튼 자리를 남김)")]
    public float panelScale = 0.86f;
    public float panelOffsetY = 45f;
    [Tooltip("그리는 순서. 게임 중에는 일시정지 창(900)보다 위여야 해서 950 (게임중설정 프리팹)")]
    public int sortingOrder = 500;

    static readonly Color Blue = new Color(87f / 255f, 115f / 255f, 1f);
    const float ArtW = 1920f, ArtH = 1080f;

    RectTransform window, sweepArea, sweep;
    Image edgeGlow;
    CanvasGroup group;
    float openT, fxT;
    bool built;

    class Mote { public RectTransform r; public Image img; public float speed, phase, x, y, a; }
    readonly System.Collections.Generic.List<Mote> motes = new System.Collections.Generic.List<Mote>();

    void OnEnable()
    {
        if (!built) Build();
        openT = 0f;
        Animate(0f);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if (openT < 1f) { openT = Mathf.MoveTowards(openT, 1f, Time.unscaledDeltaTime / 0.22f); Animate(openT); }
        Effects(Time.unscaledDeltaTime);
    }

    void Animate(float t)
    {
        if (group == null) return;
        float e = 1f - (1f - t) * (1f - t);
        group.alpha = e;
        window.localScale = Vector3.one * panelScale * Mathf.Lerp(0.95f, 1f, e);
        window.anchoredPosition = new Vector2(0f, panelOffsetY - 24f * (1f - e));   // 살짝 아래에서 올라오며 나타남
    }

    // 은은한 효과들 (시간이 멈춰 있어도 움직이게 실제 시간 사용)
    void Effects(float dt)
    {
        fxT += dt;
        if (edgeGlow != null)   // 테두리 빛: 3초에 한 번 숨 쉬듯
            edgeGlow.color = new Color(Blue.r, Blue.g, Blue.b, 0.22f + 0.16f * (0.5f + 0.5f * Mathf.Sin(fxT * Mathf.PI * 2f / 3f)));
        if (sweep != null)      // 제목 빛줄기: 4초마다 왼쪽 → 오른쪽 (1.1초 동안)
        {
            float k = Mathf.Repeat(fxT, 4f) / 1.1f;
            float w = sweepArea.rect.width;
            sweep.gameObject.SetActive(k < 1f);
            sweep.anchoredPosition = new Vector2(Mathf.Lerp(-150f, w + 150f, k), 0f);
        }
        foreach (Mote m in motes)   // 알갱이: 천천히 위로, 살짝 좌우로 흔들리며 깜빡
        {
            m.y += m.speed * dt;
            if (m.y > 580f) { m.y = -580f; m.x = UnityEngine.Random.Range(-960f, 960f); }
            m.r.anchoredPosition = new Vector2(m.x + Mathf.Sin(fxT * 0.7f + m.phase) * 18f, m.y);
            float tw = 0.55f + 0.45f * Mathf.Sin(fxT * 1.8f + m.phase * 3f);
            m.img.color = new Color(Blue.r, Blue.g, Blue.b, m.a * tw);
        }
    }

    public void Close()
    {
        PlayUi();
        gameObject.SetActive(false);
    }

    // 어떻게 닫히든(ESC·X·나가기·바깥 클릭·SETTING 버튼 다시 누름) 볼륨을 저장
    void OnDisable() { if (built) GameAudioSettings.Save(); }

    // ---------------- 화면 만들기 ----------------
    void Build()
    {
        built = true;
        if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Canvas canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ArtW, ArtH);
        scaler.matchWidthOrHeight = 0.5f;
        if (gameObject.GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

        GameObject root = new GameObject("내용", typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        Stretch((RectTransform)root.transform);
        group = root.GetComponent<CanvasGroup>();

        // 어두운 바탕 (누르면 닫힘)
        Image dim = Img(root.transform, "어두운 바탕", null, new Color(0f, 0f, 0f, 0.85f));   // 11-30 사용자: 더 어둡게 (0.7 → 0.85)
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);

        // [효과] 뒤에서 천천히 떠오르는 옅은 파란 알갱이
        for (int i = 0; i < 28; i++)
        {
            Image d = Img(root.transform, "알갱이", SoftDot(), new Color(Blue.r, Blue.g, Blue.b, 0f));
            d.rectTransform.sizeDelta = Vector2.one * UnityEngine.Random.Range(6f, 16f);
            motes.Add(new Mote { r = d.rectTransform, img = d, speed = UnityEngine.Random.Range(14f, 40f), phase = UnityEngine.Random.value * 10f,
                                 x = UnityEngine.Random.Range(-960f, 960f), y = UnityEngine.Random.Range(-540f, 540f), a = UnityEngine.Random.Range(0.15f, 0.45f) });
        }

        // 설정창 그림 (1920×1080 그림을 그대로 놓고 배율만 줄임)
        GameObject w = new GameObject("설정창", typeof(RectTransform));
        w.transform.SetParent(root.transform, false);
        window = (RectTransform)w.transform;
        window.sizeDelta = new Vector2(ArtW, ArtH);
        window.anchoredPosition = new Vector2(0f, panelOffsetY);
        // [효과] 창 테두리 바깥으로 숨 쉬듯 번지는 파란 빛
        edgeGlow = Img(window, "테두리 빛", GlowFrame(), Blue);
        edgeGlow.type = Image.Type.Sliced;
        edgeGlow.pixelsPerUnitMultiplier = 0.5f;
        Place(edgeGlow.rectTransform, 90f - 60f, 24f - 60f, 1815f + 60f, 1055f + 60f);
        // 그림 안 창 부분만 클릭을 막음 (그 바깥 투명한 곳을 누르면 닫히게)
        // 창 뒤 검은 바탕 (그림이 살짝 비쳐서 타이틀이 보이던 것 막기, 둥근 모서리 밖으로 안 나오게 30 안쪽으로)
        Image block = Img(window, "창 부분 (클릭 막기·검은 바탕)", null, new Color(0.02f, 0.02f, 0.02f, 1f));
        Place(block.rectTransform, 120f, 54f, 1785f, 1025f);
        block.raycastTarget = true;
        Image panel = Img(window, "설정창 그림", panelSprite, Color.white);
        Stretch(panel.rectTransform);
        if (panelSprite == null) panel.color = new Color(0.06f, 0.06f, 0.06f, 0.95f);

        // 12-04 사용자: '사운드' 제목을 띠 가운데로. 그림 속 왼쪽 글자(x 218~307, y 141~170)는 띠 안 색(검정)으로 덮고,
        // 같은 크기 흰 글자를 띠(x 144~1761, y 118~189) 가운데에 다시 씀 (작가님 그림 원본은 그대로)
        if (panelSprite != null)
        {
            Image cover = Img(window, "그림 속 '사운드' 글자 덮기", null, Color.black);
            Place(cover.rectTransform, 212f, 134f, 314f, 177f);
        }
        GameObject title = new GameObject("제목 '사운드' (가운데)", typeof(RectTransform), typeof(Text));
        title.transform.SetParent(window, false);
        Text tt = title.GetComponent<Text>();
        tt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tt.text = "사운드";
        tt.fontSize = 40;
        tt.fontStyle = FontStyle.Bold;
        tt.alignment = TextAnchor.MiddleCenter;
        tt.color = Color.white;
        tt.raycastTarget = false;
        Place(tt.rectTransform, 144f, 118f, 1761f, 189f);

        // [효과] '사운드' 제목 띠 위로 가끔 지나가는 빛줄기 (둥근 끝은 피해서 안쪽만)
        GameObject sa = new GameObject("제목 빛줄기 영역", typeof(RectTransform), typeof(RectMask2D));
        sa.transform.SetParent(window, false);
        sweepArea = (RectTransform)sa.transform;
        Place(sweepArea, 185f, 121f, 1722f, 187f);
        Image sw = Img(sweepArea, "빛줄기", SoftBand(), new Color(0.6f, 0.68f, 1f, 0.22f));
        sweep = sw.rectTransform;
        sweep.anchorMin = sweep.anchorMax = new Vector2(0f, 0.5f);
        sweep.sizeDelta = new Vector2(220f, 160f);
        sweep.localRotation = Quaternion.Euler(0f, 0f, -20f);

        // 조절바 3개 (각 줄 아래 빈 곳)
        MakeSlider("마스터 볼륨", 476f, () => GameAudioSettings.Master, v => GameAudioSettings.Master = v, false);
        MakeSlider("배경 음악", 720f, () => GameAudioSettings.Bgm, v => GameAudioSettings.Bgm = v, false);
        MakeSlider("효과음", 956f, () => GameAudioSettings.Sfx, v => GameAudioSettings.Sfx = v, true);

        // 오른쪽 위 X
        MakeCloseX();

        // 아래 '나가기' 버튼 (창 밖, 창 아래 가운데)
        if (exitSprite != null)
        {
            Image ex = Img(root.transform, "나가기 버튼", exitSprite, Color.white);
            ex.raycastTarget = true;
            ex.rectTransform.sizeDelta = new Vector2(exitSprite.rect.width, exitSprite.rect.height) * 0.9f;
            float panelBottom = panelOffsetY - (1055f - ArtH * 0.5f) * panelScale;
            ex.rectTransform.anchoredPosition = new Vector2(0f, (panelBottom - ArtH * 0.5f) * 0.5f);
            Button b = ex.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.SpriteSwap;
            b.targetGraphic = ex;
            b.spriteState = new SpriteState { highlightedSprite = exitHoverSprite, pressedSprite = exitHoverSprite, selectedSprite = exitSprite };
            b.onClick.AddListener(Close);
        }
    }

    void MakeSlider(string label, float centerY, Func<float> get, Action<float> set, bool sampleSound)
    {
        const float left = 209f, width = 1240f;
        float k = width / 1222f;   // 조절바 그림 배율
        float h = 149f * k;
        GameObject g = new GameObject("조절바 - " + label, typeof(RectTransform));
        g.transform.SetParent(window, false);
        RectTransform r = (RectTransform)g.transform;
        Place(r, left, centerY - h * 0.5f, left + width, centerY + h * 0.5f);

        // 비움 그림은 검은 선(70%)이라 검은 창 위에서 안 보임 → 채움(파란 선) 그림을 어둡게 해서 옅은 회청색으로
        Image empty = Img(r, "비움", barFillSprite != null ? barFillSprite : barEmptySprite, new Color(0.42f, 0.4f, 0.32f, 0.9f));
        Stretch(empty.rectTransform);
        // [효과] 채워진 부분 아래 은은한 파란 빛 (선 길이만큼만, 값만큼 채움)
        Image glow = Img(r, "채움 빛", SoftLine(), new Color(Blue.r, Blue.g, Blue.b, 0.55f));
        glow.rectTransform.anchorMin = new Vector2(40f / 1222f, 0.5f);
        glow.rectTransform.anchorMax = new Vector2(1171f / 1222f, 0.5f);
        glow.rectTransform.sizeDelta = new Vector2(0f, 46f);
        glow.rectTransform.anchoredPosition = new Vector2(0f, (74.5f - 77.5f) * k);   // 그림 속 선 높이(77.5)에 맞춤
        glow.type = Image.Type.Filled;
        glow.fillMethod = Image.FillMethod.Horizontal;
        Image fill = Img(r, "채움", barFillSprite, barFillSprite != null ? Color.white : Blue);
        Stretch(fill.rectTransform);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        Image knob = Img(r, "조절버튼", knobSprite, knobSprite != null ? Color.white : Blue);
        knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        knob.rectTransform.pivot = new Vector2(46f / 100f, 1f - 77f / 149f);   // 그림 속 동그라미 가운데
        knob.rectTransform.sizeDelta = new Vector2(100f, 149f) * k * 1.25f;

        // 숫자 (오른쪽)
        GameObject tg = new GameObject("숫자", typeof(RectTransform), typeof(Text));
        tg.transform.SetParent(window, false);
        Text t = tg.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 40;
        t.alignment = TextAnchor.MiddleRight;
        t.color = Color.white;
        t.raycastTarget = false;
        Place(t.rectTransform, 1480f, centerY - 30f, 1691f, centerY + 30f);

        ArtSlider s = g.AddComponent<ArtSlider>();
        s.glow = glow;
        s.Init(fill, knob.rectTransform, t,40f / 1222f, 1171f / 1222f, get(), v => { set(v); }, sampleSound ? (Action)PlayUi : null);
    }

    void MakeCloseX()
    {
        GameObject g = new GameObject("닫기 X", typeof(RectTransform), typeof(Image), typeof(Button));
        g.transform.SetParent(window, false);
        RectTransform r = (RectTransform)g.transform;
        Place(r, 1712f, 40f, 1776f, 104f);
        Image ring = g.GetComponent<Image>();
        ring.sprite = RingSprite();
        ring.color = Blue;
        for (int i = 0; i < 2; i++)
        {
            Image bar = Img(r, "X 선", null, Color.white);
            bar.rectTransform.sizeDelta = new Vector2(30f, 4f);
            bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 45f : -45f);
        }
        Button b = g.GetComponent<Button>();
        b.targetGraphic = ring;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.4f, 1.4f, 1.4f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        cb.colorMultiplier = 1.5f;
        b.colors = cb;
        b.onClick.AddListener(Close);
    }

    public static void PlayUi()
    {
        AudioClip c = Resources.Load<AudioClip>("사운드/UI/시작,설정");
        if (c != null && SoundManager.Instance != null) SoundManager.Instance.PlaySE(c);
    }

    // 그림 좌표(왼쪽 위 0, 아래로 +)의 네모 → 설정창 안 자리
    static void Place(RectTransform r, float x0, float y0, float x1, float y1)
    {
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(x1 - x0, y1 - y0);
        r.anchoredPosition = new Vector2((x0 + x1) * 0.5f, -(y0 + y1) * 0.5f);
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        Image i = g.GetComponent<Image>();
        i.sprite = sprite;
        i.color = color;
        i.raycastTarget = false;
        return i;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    // ---------------- 효과용 그림 (코드로 만듦) ----------------
    static Sprite softDot, glowFrame, softBand, softLine;

    static Sprite MakeSprite(int w, int h, Func<int, int, float> alpha, Vector4 border = default)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x, y)));
        tex.SetPixels(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    // 가운데가 밝고 가장자리로 흐려지는 동그라미
    static Sprite SoftDot()
    {
        if (softDot == null)
            softDot = MakeSprite(32, 32, (x, y) => { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 16f; return (1f - d) * (1f - d); });
        return softDot;
    }

    // 둥근 네모가 바깥으로 흐려지는 빛 (가운데는 차 있음, 9조각으로 늘림)
    static Sprite GlowFrame()
    {
        if (glowFrame == null)
        {
            const int s = 128; const float margin = 32f, radius = 24f;
            glowFrame = MakeSprite(s, s, (x, y) =>
            {
                float qx = Mathf.Max(Mathf.Abs(x - 63.5f) - (64f - margin - radius), 0f);
                float qy = Mathf.Max(Mathf.Abs(y - 63.5f) - (64f - margin - radius), 0f);
                float outside = new Vector2(qx, qy).magnitude - radius;   // 둥근 네모 밖으로 얼마나
                if (outside <= 0f) return 1f;
                float t = 1f - outside / margin;
                return t * t * t;
            }, new Vector4(56f, 56f, 56f, 56f));
        }
        return glowFrame;
    }

    // 가운데 세로 줄이 밝고 양옆으로 흐려지는 띠 (빛줄기)
    static Sprite SoftBand()
    {
        if (softBand == null)
            softBand = MakeSprite(64, 4, (x, y) => { float d = Mathf.Abs(x - 31.5f) / 32f; return Mathf.Pow(1f - d, 2.2f); });
        return softBand;
    }

    // 가운데 가로 줄이 밝고 위아래로 흐려지는 선 (조절바 빛)
    static Sprite SoftLine()
    {
        if (softLine == null)
            softLine = MakeSprite(4, 32, (x, y) => { float d = Mathf.Abs(y - 15.5f) / 16f; return Mathf.Pow(1f - d, 2.5f); });
        return softLine;
    }

    static Sprite ring;
    static Sprite RingSprite()
    {
        if (ring != null) return ring;
        const int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[s * s];
        float c = (s - 1) * 0.5f, outer = s * 0.5f - 1f, inner = outer - 4f;
        // 테두리 = 흰색(버튼 색으로 파랗게 물듦), 안쪽 = 거의 검정 (X가 잘 보이게)
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                float edge = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner + 1f);
                float insideA = Mathf.Clamp01(inner - d) * 0.9f;
                Color col = Color.Lerp(new Color(0.02f, 0.02f, 0.06f, insideA), Color.white, edge);
                col.a = Mathf.Max(edge, insideA);
                px[y * s + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        ring = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return ring;
    }
}

// 작가님 조절바 그림으로 만든 조절바: 누르거나 끌면 그 자리로 값이 바뀜 (0~100)
public class ArtSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    Image fill;
    public Image glow;   // 채워진 부분 아래 빛
    RectTransform knob, rect;
    Text label;
    float a, b, value;
    Action<float> onChange;
    Action onRelease;
    bool hover, dragging;
    float size = 1f;

    public void Init(Image fill, RectTransform knob, Text label, float lineStart, float lineEnd, float start, Action<float> onChange, Action onRelease)
    {
        this.fill = fill; this.knob = knob; this.label = label; a = lineStart; b = lineEnd;
        this.onChange = onChange; this.onRelease = onRelease;
        rect = (RectTransform)transform;
        // 누를 수 있는 곳: 조절바 네모 전체 (투명)
        Image hit = gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        hit.raycastTarget = true;
        Show(start);
    }

    void Show(float v)
    {
        value = Mathf.Clamp01(v);
        float x = Mathf.Lerp(a, b, value);
        fill.fillAmount = value <= 0.001f ? 0f : x;
        if (glow != null) glow.fillAmount = value;
        knob.anchoredPosition = new Vector2(x * rect.rect.width, 0f);
        label.text = Mathf.RoundToInt(value * 100f).ToString();
    }

    void FromPointer(PointerEventData e)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 local)) return;
        float u = (local.x + rect.rect.width * rect.pivot.x) / rect.rect.width;
        float v = Mathf.InverseLerp(a, b, u);
        if (v > 0.985f) v = 1f;          // 끝 가까이를 누르면 딱 100 / 0 (정확히 맞추기 어려워서)
        else if (v < 0.015f) v = 0f;
        Show(v);
        onChange?.Invoke(value);
    }

    public void OnPointerDown(PointerEventData e) { dragging = true; FromPointer(e); }
    public void OnDrag(PointerEventData e) { FromPointer(e); }
    public void OnPointerUp(PointerEventData e) { dragging = false; GameAudioSettings.Save(); onRelease?.Invoke(); }
    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; }

    void Update()
    {
        float target = hover || dragging ? 1.2f : 1f;
        size = Mathf.MoveTowards(size, target, Time.unscaledDeltaTime * 3f);
        float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 3f);   // 조절버튼이 살짝 숨 쉬듯
        knob.localScale = Vector3.one * size * pulse;
        if (glow != null) glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, 0.45f + 0.12f * Mathf.Sin(Time.unscaledTime * 2f) + (hover || dragging ? 0.2f : 0f));
        if (rect != null) knob.anchoredPosition = new Vector2(Mathf.Lerp(a, b, value) * rect.rect.width, 0f);
    }
}
