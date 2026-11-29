using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

// 보스전이 시작되면(보스가 대기에서 벗어나면) 화면 아래 가운데에 보스 체력바를 보여 줍니다. 보스가 죽거나 처음으로 돌아가면 숨김.
// 팀원 BossController는 고치지 않고 CurrentHP·CurrentState를 읽기만 함 (최대 체력은 maxHP를 읽음).
// 보스방 장치가 죽으면 보스를 새로 만들기 때문에 보스를 계속 다시 찾음.
public class BossHpBar : MonoBehaviour
{
    public string bossName = "혈전 바이러스";
    public Color fillColor = new Color(0.85f, 0.12f, 0.2f);
    public Color backColor = new Color(0.08f, 0.02f, 0.03f, 0.85f);
    [Tooltip("체력이 줄 때 뒤따라 줄어드는 밝은 막대 빠르기 (비율/초)")]
    public float trailSpeed = 0.6f;

    static readonly FieldInfo MaxField = typeof(BossController).GetField("maxHP", BindingFlags.Instance | BindingFlags.NonPublic);
    BossController boss;
    float nextFind;
    GameObject root;
    RectTransform fill, trail;
    float shown = 1f, trailShown = 1f;

    void Start() { Build(); root.SetActive(false); }

    void Build()
    {
        root = new GameObject("보스 체력바", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        Canvas c = root.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 90;
        CanvasScaler s = root.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;

        RectTransform frame = Box(root.transform, "틀", new Color(0.95f, 0.85f, 0.88f, 0.9f));
        // [11-29] 화면 위쪽은 플레이어 상태창(왼쪽 위)과 겹쳐서 화면 아래 가운데로 옮김 (할로우 나이트처럼)
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0f);
        frame.pivot = new Vector2(0.5f, 0f);
        frame.anchoredPosition = new Vector2(0f, 70f);
        frame.sizeDelta = new Vector2(904f, 30f);
        RectTransform back = Box(frame, "바탕", backColor);
        Stretch(back, 2f);
        trail = Box(back, "뒤따르는 막대", new Color(1f, 0.85f, 0.85f, 0.9f));
        Stretch(trail, 0f);
        fill = Box(back, "체력", fillColor);
        Stretch(fill, 0f);

        GameObject label = new GameObject("이름", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(frame, false);
        RectTransform lr = (RectTransform)label.transform;
        lr.anchorMin = new Vector2(0.5f, 1f); lr.anchorMax = new Vector2(0.5f, 1f);
        lr.pivot = new Vector2(0.5f, 0f);
        lr.anchoredPosition = new Vector2(0f, 4f);
        lr.sizeDelta = new Vector2(900f, 36f);
        Text t = label.GetComponent<Text>();
        t.text = bossName;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 28;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.LowerCenter;
        t.color = Color.white;
        Outline o = label.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.8f);
        o.effectDistance = new Vector2(2f, -2f);
    }

    static RectTransform Box(Transform parent, string name, Color color)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        g.GetComponent<Image>().color = color;
        return (RectTransform)g.transform;
    }

    static void Stretch(RectTransform r, float inset)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.pivot = new Vector2(0f, 0.5f);
        r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
    }

    void Update()
    {
        if (root == null) return;
        if ((boss == null || !boss.isActiveAndEnabled) && Time.unscaledTime >= nextFind)
        {
            boss = FindFirstObjectByType<BossController>();
            nextFind = Time.unscaledTime + 0.5f;
        }
        bool fighting = boss != null && boss.isActiveAndEnabled
                        && boss.CurrentState != BossController.BossState.Waiting
                        && boss.CurrentState != BossController.BossState.Death;
        if (root.activeSelf != fighting)
        {
            root.SetActive(fighting);
            if (fighting) shown = trailShown = Ratio();
        }
        if (!fighting) return;

        float r = Ratio();
        shown = r;
        trailShown = trailShown > r ? Mathf.MoveTowards(trailShown, r, trailSpeed * Time.deltaTime) : r;
        fill.anchorMax = new Vector2(shown, 1f);
        trail.anchorMax = new Vector2(trailShown, 1f);
    }

    float Ratio()
    {
        int max = MaxField != null ? (int)MaxField.GetValue(boss) : 200;
        return max > 0 ? Mathf.Clamp01((float)boss.CurrentHP / max) : 0f;
    }
}
