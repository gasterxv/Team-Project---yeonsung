using UnityEngine;
using UnityEngine.UI;

// 12-04: 노란 문 앞 "감염핵을 제거하자"를 크고 눈에 띄게.
// 팀원 DoorHint가 플레이어가 가까이 오면 이 오브젝트를 켜고 멀어지면 끔 → 켜질 때마다 화면 위쪽 가운데에 경고 문구가 번쩍 나타남.
// (맵 속 작은 글자(TextMesh)는 URP 2D에서 테두리·빛이 거의 안 보여서, 화면 글자로 크게 보여 줌. 맵 속 글자는 숨김)
//  - 크고 굵은 글자 + 검은 테두리 + 붉은 빛 번짐 + 양옆으로 뻗는 밑줄
//  - 등장: 크게 번쩍 → 제자리로 줄어듦, 문 쪽에 충격파 고리
//  - 떠 있는 동안: 빛이 맥박 치듯 밝아졌다 어두워짐. 멀어지면 스르륵 사라짐
[RequireComponent(typeof(TextMesh))]
public class HintBanner : MonoBehaviour
{
    public Color textColor = new Color(1f, 0.95f, 0.93f);
    public Color glowColor = new Color(1f, 0.16f, 0.22f);
    [Tooltip("화면 위쪽에서 얼마나 아래 (1920×1080 기준 픽셀)")]
    public float fromTop = 190f;
    public int fontSize = 84;

    // 화면 쪽 (하나만 만들어 두고 켜고 끔)
    static Canvas canvas;
    static RectTransform root;
    static CanvasGroup group;
    static Text label, glowLabel;
    static Image glowImage, line, band;
    static HintBanner owner;

    float age, show;
    bool active;

    void Awake()
    {
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;   // 맵 속 작은 글자는 숨김 (켜고 끄는 신호로만 씀)
    }

    void OnEnable()
    {
        if (!Application.isPlaying) return;
        Ensure();
        label.text = glowLabel.text = GetComponent<TextMesh>().text;
        owner = this;
        active = true;
        age = 0f;
        root.gameObject.SetActive(true);
        // 문 쪽에 충격파 (화면 글자와 함께 '뭔가 막혀 있다'는 느낌)
        Vector2 at = transform.parent != null ? (Vector2)transform.parent.position : (Vector2)transform.position;
        GameFx.RingWave(at, 0.4f, 3.2f, 0.5f, new Color(1f, 0.25f, 0.3f, 0.75f), 1f);
        GameFx.Flash(at, 2.6f, new Color(1f, 0.4f, 0.4f, 0.6f), 0.15f);
    }

    void OnDisable()
    {
        active = false;   // 사라지는 연출은 화면 쪽 Updater가 이어서 함
    }

    static void Ensure()
    {
        if (canvas != null) return;
        GameObject g = new GameObject("감염핵 안내 문구 (화면)");
        canvas = g.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 75;
        CanvasScaler cs = g.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        g.AddComponent<Updater>();

        GameObject r = new GameObject("문구", typeof(RectTransform));
        root = (RectTransform)r.transform;
        root.SetParent(g.transform, false);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(1100f, 160f);
        group = r.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false; group.interactable = false;

        glowImage = MakeImage("뒤 빛", UiArt.Glow, new Vector2(980f, 190f));
        band = MakeImage("어두운 띠", UiArt.Round, new Vector2(900f, 120f));   // 글자 뒤 어두운 띠 (배경이 밝아도 잘 보이게)
        band.color = new Color(0.1f, 0.01f, 0.03f, 0.78f);
        line = MakeImage("밑줄", UiArt.Round, new Vector2(900f, 6f));
        line.rectTransform.anchoredPosition = new Vector2(0f, -66f);
        glowLabel = MakeText("빛 글자");
        Outline go = glowLabel.gameObject.AddComponent<Outline>();
        go.effectDistance = new Vector2(7f, -7f); go.useGraphicAlpha = true;
        label = MakeText("글자");
        Outline o = label.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0.1f, 0.01f, 0.03f, 1f); o.effectDistance = new Vector2(3f, -3f);
        Shadow sh = label.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.6f); sh.effectDistance = new Vector2(4f, -6f);
        root.gameObject.SetActive(false);
    }

    static Image MakeImage(string name, Sprite sprite, Vector2 size)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(root, false);
        rt.sizeDelta = size;
        Image i = g.AddComponent<Image>();
        i.sprite = sprite; i.type = Image.Type.Sliced; i.raycastTarget = false;
        return i;
    }

    static Text MakeText(string name)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(root, false);
        rt.sizeDelta = new Vector2(1100f, 140f);
        Text t = g.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // 화면 문구 움직임 (맵 속 글자가 꺼져도 사라지는 연출을 이어 가려고 화면 쪽에 붙음)
    class Updater : MonoBehaviour
    {
        void Update()
        {
            HintBanner b = owner;
            if (b == null || root == null) return;
            b.age += Time.unscaledDeltaTime;
            b.show = Mathf.MoveTowards(b.show, b.active ? 1f : 0f, Time.unscaledDeltaTime * (b.active ? 6f : 2.5f));
            if (b.show <= 0f && !b.active) { root.gameObject.SetActive(false); return; }

            float k = Mathf.Clamp01(b.age / 0.4f);
            float pop = b.active ? 1f + 0.55f * Mathf.Pow(1f - k, 3f) : 1f;   // 크게 번쩍 → 제자리
            float pulse = 0.5f + 0.5f * Mathf.Sin(b.age * 3.4f);
            float e = 1f - (1f - b.show) * (1f - b.show);

            root.anchoredPosition = new Vector2(0f, -b.fromTop + (1f - e) * 30f);
            root.localScale = Vector3.one * pop;
            group.alpha = e;

            label.fontSize = glowLabel.fontSize = b.fontSize;
            label.color = b.textColor;
            Color gc = b.glowColor;
            glowLabel.color = new Color(gc.r, gc.g, gc.b, Mathf.Lerp(0.55f, 0.95f, pulse));
            glowLabel.GetComponent<Outline>().effectColor = new Color(gc.r, gc.g, gc.b, Mathf.Lerp(0.35f, 0.7f, pulse));
            glowImage.color = new Color(gc.r, gc.g, gc.b, Mathf.Lerp(0.55f, 0.95f, pulse));   // 띠 바깥으로 번지는 붉은 빛
            glowImage.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(900f, 940f, pulse), Mathf.Lerp(120f, 150f, pulse));
            // 밑줄: 등장 때 가운데서 양옆으로 뻗음
            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((b.age - 0.12f) / 0.4f));
            line.rectTransform.sizeDelta = new Vector2(860f * grow, 6f);
            line.color = new Color(1f, 0.32f, 0.36f, Mathf.Lerp(0.7f, 1f, pulse));
            // 첫 순간 하얗게 번쩍
            label.color = Color.Lerp(Color.white, b.textColor, k);
        }
    }
}
