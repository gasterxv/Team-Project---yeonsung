using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

// 보스전이 시작되면(보스가 대기에서 벗어나면) 화면 위 플레이어 상태창 바로 옆에 보스 체력바를 보여 줍니다. 보스가 죽거나 처음으로 돌아가면 숨김.
// 팀원 BossController는 고치지 않고 CurrentHP·CurrentState를 읽기만 함 (최대 체력은 maxHP를 읽음).
// 보스방 장치가 죽으면 보스를 새로 만들기 때문에 보스를 계속 다시 찾음.
// [11-30] 작가님 보스 체력바 그림(틀 + 채움, Assets/Map/NewMapArt/UI/보스HP/) + 조금 더 화려하게:
//   나타날 때 위에서 내려오며 체력이 차오름 · 맞으면 하얗게 번쩍 + 살짝 흔들림 · 줄어든 만큼 밝은 막대가 잠깐 남았다가 따라 줄어듦
//   · 체력 위로 빛줄기가 지나감 · 초상화 뒤 빛이 심장처럼 뜀(체력 절반 이하면 빨라짐) · 체력 25% 이하면 깜빡임
//   · 체력 끝 빛·윤기 띠 · 막대 가로만 길게(가운데 민무늬 한 줄만 늘림) · 초상화에 흰 바탕(테두리 안에 딱 맞게)
//   그림이 연결 안 돼 있으면 예전처럼 네모 막대로 그림
public class BossHpBar : MonoBehaviour
{
    public string bossName = "혈전 바이러스";
    [Header("작가님 그림 (메뉴 32가 연결)")]
    public Sprite frameSprite;
    public Sprite fillSprite;
    [Tooltip("그림 안에서 체력이 차는 범위 (가로 0~1: 왼쪽 끝·오른쪽 끝, 세로 0~1: 아래·위)")]
    public Vector4 fillArea = new Vector4(596f / 3140f, 3016f / 3140f, 1f - 672f / 830f, 1f - 380f / 830f);
    [Tooltip("초상화 동그라미 가운데 (그림 안 0~1)")]
    public Vector2 portraitCenter = new Vector2(416f / 3140f, 1f - 413f / 830f);
    [Tooltip("체력바 가로 최대 길이 (화면이 좁으면 줄어듦). 늘어나는 건 막대 가운데뿐이고 초상화·끝 모양은 그대로")]
    public float barWidth = 1000f;
    [Tooltip("체력바 세로 높이 (그림 비율 그대로였을 때 가로 640과 같은 높이)")]
    public float barHeight = 170f;
    [Tooltip("막대를 늘일 때 늘어나는 세로 한 줄 (그림 안 0~1, 장식 없는 민무늬 자리)")]
    public float stretchAt = 1040f / 1570f;
    [Tooltip("초상화 흰 바탕 반지름 (그림 세로 높이 대비). 동그라미 테두리 안쪽 끝이 약 145/415, 테두리 밑에 살짝 숨게 150")]
    public float portraitRadius = 150f / 415f;
    [Tooltip("뒤따르는 막대·번쩍·윤기가 시작하는 곳 (그림 안 0~1). 체력 그림 왼쪽이 초상화 쪽으로 파여 있어서 그 오른쪽부터")]
    public float effectLeft = 372f / 1570f;
    [Tooltip("체력이 줄 때 뒤따라 줄어드는 밝은 막대 빠르기 (비율/초)")]
    public float trailSpeed = 0.5f;

    // [12-09] 보스 분열(2페이즈): 작은 보스마다 작은 체력바 하나 (slot 0 = 왼쪽, 1 = 오른쪽). 큰 바와 같은 그림, 길이만 반쯤.
    //   체력 채움은 그 보스 색(붉은빛·보랏빛). 보스가 죽어도 바는 빈 채로 어둡게 남음. BossSplitPhase가 만들고 지움.
    [HideInInspector] public int slot = -1;
    [HideInInspector] public BossController fixedBoss;
    [HideInInspector] public Color tint = Color.white;
    [HideInInspector] public float hue, sat = 1f;   // [12-10] 체력 그림 색 돌리기 (작은 보스와 같은 값, Resources/보스분열/BossHueUI)
    Material hueMat;
    [HideInInspector] public int fixedMax;   // 작은 보스의 진짜 최대 체력 (보스 쪽 maxHP는 벽 튕기기 때문에 2배로 적혀 있음)

    public static BossHpBar CreateMini(BossController target, int slot, Color tint, int maxHp)
    {
        BossHpBar main = null;
        foreach (BossHpBar b in FindObjectsByType<BossHpBar>(FindObjectsSortMode.None))
            if (b.slot < 0) { main = b; break; }
        if (main == null) return null;
        GameObject g = new GameObject("보스 체력바 (분열 " + (slot == 0 ? "A" : "B") + ")");
        g.transform.SetParent(main.transform.parent, false);
        BossHpBar bar = g.AddComponent<BossHpBar>();
        bar.slot = slot;
        bar.fixedBoss = target;
        bar.tint = tint;
        bar.fixedMax = maxHp;
        bar.bossName = main.bossName;
        bar.frameSprite = main.frameSprite;
        bar.fillSprite = main.fillSprite;
        bar.fillArea = main.fillArea;
        bar.portraitCenter = main.portraitCenter;
        bar.barWidth = main.barWidth;
        bar.barHeight = main.barHeight * 0.75f;   // 두 개가 나란히 들어가게 조금 낮게 (그림 비율은 그대로)
        bar.stretchAt = main.stretchAt;
        bar.portraitRadius = main.portraitRadius;
        bar.effectLeft = main.effectLeft;
        bar.trailSpeed = main.trailSpeed;
        return bar;
    }

    static readonly FieldInfo MaxField = typeof(BossController).GetField("maxHP", BindingFlags.Instance | BindingFlags.NonPublic);
    BossController boss;
    float nextFind;
    GameObject root;
    RectTransform frameRect, shineArea, shine, portraitGlow, tip;
    bool boxed;
    RectMask2D fillMask;
    float k, spriteW;   // k: 그림 1픽셀이 화면에서 몇 칸인지
    Image fill, trail, flash, frameImg;
    CanvasGroup group;
    Text percent;
    float shown = 1f, trailShown = 1f, lastRatio = 1f, trailHold, flashLeft, shakeLeft, appear, intro, shineT, beatT;
    Vector2 basePos;
    static Sprite softSprite, bandSprite, whiteSprite, glossSprite;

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

        GameObject f = new GameObject("틀", typeof(RectTransform), typeof(CanvasGroup));
        f.transform.SetParent(root.transform, false);
        frameRect = (RectTransform)f.transform;
        frameRect.anchorMin = frameRect.anchorMax = Vector2.zero;
        frameRect.pivot = new Vector2(0f, 0.5f);
        frameRect.anchoredPosition = new Vector2(780f, 1010f);
        group = f.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        if (frameSprite == null || fillSprite == null) { BuildPlain(); return; }
        spriteW = frameSprite.rect.width;
        k = barHeight / frameSprite.rect.height;
        frameRect.sizeDelta = new Vector2(spriteW * k, barHeight);

        // 초상화 뒤 빛 (틀 그림 뒤에서 심장처럼 뜀)
        portraitGlow = Img(frameRect, "초상화 빛", Soft(), new Color(1f, 0.25f, 0.3f, 0.5f)).rectTransform;
        AtPortrait(portraitGlow);
        // 초상화 흰 바탕 (동그라미 테두리 안에 딱 맞게, 보스가 잘 보이도록)
        RectTransform disc = Img(frameRect, "초상화 흰 바탕", Disc(), Color.white).rectTransform;
        AtPortrait(disc);
        disc.sizeDelta = Vector2.one * frameSprite.rect.height * portraitRadius * 2f * k;

        // 체력 칸 (그림 안에서 체력이 차는 네모) — 뒤따르는 막대·번쩍은 그림 색에 물들지 않게 흰 네모로 그림
        trail = Img(Box("뒤 칸", false), "뒤따르는 막대", WhiteSprite(), new Color(1f, 0.88f, 0.5f, 0.95f));
        // 체력: 막대 가운데만 늘어나는 그림을, 남은 체력만큼만 보이게 오른쪽을 가림
        GameObject m = new GameObject("체력 가림", typeof(RectTransform), typeof(RectMask2D));
        m.transform.SetParent(frameRect, false);
        Stretch((RectTransform)m.transform);
        fillMask = m.GetComponent<RectMask2D>();
        fill = Img(m.transform, "체력", Sliced(fillSprite), Color.white);
        SetSliced(fill);
        flash = Img(Box("번쩍 칸", false), "번쩍", WhiteSprite(), new Color(1f, 1f, 1f, 0f));
        boxed = true;
        // 체력 끝에서 반짝이는 빛
        tip = Img(frameRect, "체력 끝 빛", Soft(), new Color(1f, 0.8f, 0.6f, 0.8f)).rectTransform;
        tip.anchorMin = tip.anchorMax = new Vector2(0f, (fillArea.z + fillArea.w) * 0.5f);

        // 체력 위를 지나가는 빛줄기 (체력이 남은 만큼만 보이게 네모로 잘라 냄)
        shineArea = Box("빛줄기 영역", true);
        shineArea.anchorMin = new Vector2(0f, fillArea.z);
        shineArea.anchorMax = new Vector2(0f, fillArea.w);
        shineArea.pivot = new Vector2(0f, 0.5f);
        shineArea.offsetMin = shineArea.offsetMax = Vector2.zero;
        shineArea.anchoredPosition = new Vector2(effectLeft * spriteW * k, 0f);
        // 윤기: 체력 윗부분에 옅은 흰 띠 (유리처럼)
        RectTransform gloss = Img(shineArea, "윤기", Gloss(), new Color(1f, 1f, 1f, 0.2f)).rectTransform;
        gloss.anchorMin = new Vector2(0f, 0.6f); gloss.anchorMax = Vector2.one;
        gloss.offsetMin = gloss.offsetMax = Vector2.zero;
        shine =Img(shineArea, "빛줄기", Band(), new Color(1f, 0.95f, 0.9f, 0.45f)).rectTransform;
        shine.anchorMin = new Vector2(0f, 0f); shine.anchorMax = new Vector2(0f, 1f);
        shine.pivot = new Vector2(0.5f, 0.5f);
        shine.sizeDelta = new Vector2(70f, 0f);
        shine.localRotation = Quaternion.Euler(0f, 0f, -14f);

        frameImg = Img(frameRect, "틀 그림", Sliced(frameSprite), Color.white);
        SetSliced(frameImg);

        // 이름 (체력 칸 왼쪽 위) + 남은 % (오른쪽 위)
        Text name = Label("이름", bossName, 26, TextAnchor.LowerLeft, new Vector2(0f, fillArea.w));
        name.rectTransform.anchoredPosition = new Vector2(fillArea.x * spriteW * k + 6f, 2f);
        percent = Label("남은 체력", "100%", 20, TextAnchor.LowerRight, new Vector2(1f, fillArea.w));
        percent.rectTransform.pivot = new Vector2(1f, 0f);
        percent.rectTransform.anchoredPosition = new Vector2(-(1f - fillArea.y) * spriteW * k - 12f, 4f);
    }

    // 초상화 가운데에 둠 (초상화 쪽은 늘어나지 않으니 그림 픽셀 위치 그대로)
    void AtPortrait(RectTransform r)
    {
        r.anchorMin = r.anchorMax = new Vector2(0f, portraitCenter.y);
        r.anchoredPosition = new Vector2(portraitCenter.x * spriteW * k, 0f);
    }

    // 체력이 차는 범위와 같은 크기의 빈 칸 (안에 흰 네모를 넣어 체력 비율만큼 늘림). 막대가 늘어나면 같이 늘어남
    RectTransform Box(string name, bool mask)
    {
        GameObject g = mask ? new GameObject(name, typeof(RectTransform), typeof(RectMask2D)) : new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(frameRect, false);
        RectTransform r = (RectTransform)g.transform;
        r.anchorMin = new Vector2(0f, fillArea.z);
        r.anchorMax = new Vector2(1f, fillArea.w);
        r.offsetMin = new Vector2(effectLeft * spriteW * k, 0f);
        r.offsetMax = new Vector2(-(1f - fillArea.y) * spriteW * k, 0f);
        return r;
    }

    // 막대 가운데 한 줄(stretchAt)만 늘어나는 그림으로 바꿈 (초상화·끝 모양은 그대로)
    Sprite Sliced(Sprite s)
    {
        Rect r = s.rect;
        float left = Mathf.Round(stretchAt * r.width);
        return Sprite.Create(s.texture, r, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(left, 0f, r.width - left - 1f, 0f));
    }

    void SetSliced(Image i)
    {
        Stretch(i.rectTransform);
        i.type = Image.Type.Sliced;
        i.fillCenter = true;
        i.pixelsPerUnitMultiplier = 1f / k;   // 그림 1픽셀 = 화면 k칸
    }

    // 체력 비율 → 막대 안 가로 위치 (틀 왼쪽 끝 기준)
    float FillX(float ratio)
    {
        float l = fillArea.x * spriteW * k, rr = (1f - fillArea.y) * spriteW * k;
        return l + Mathf.Clamp01(ratio) * (frameRect.rect.width - l - rr);
    }

    Image Filled(string name, Color color)
    {
        Image i = Img(frameRect, name, fillSprite, color);
        Stretch(i.rectTransform);
        i.type = Image.Type.Filled;
        i.fillMethod = Image.FillMethod.Horizontal;
        i.fillOrigin = (int)Image.OriginHorizontal.Left;
        return i;
    }

    Text Label(string goName, string text, int size, TextAnchor align, Vector2 anchor)
    {
        GameObject g = new GameObject(goName, typeof(RectTransform), typeof(Text));
        g.transform.SetParent(frameRect, false);
        RectTransform r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(0f, 0f);
        r.sizeDelta = new Vector2(400f, 34f);
        Text t = g.GetComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = align;
        t.color = new Color(1f, 0.93f, 0.9f);
        t.raycastTarget = false;
        Outline o = g.AddComponent<Outline>();
        o.effectColor = new Color(0.35f, 0f, 0.05f, 0.9f);
        o.effectDistance = new Vector2(2f, -2f);
        Shadow sh = g.AddComponent<Shadow>();
        sh.effectColor = new Color(1f, 0.2f, 0.25f, 0.45f);
        sh.effectDistance = new Vector2(0f, 0f);
        return t;
    }

    // 그림이 없을 때: 예전 네모 막대
    void BuildPlain()
    {
        frameRect.sizeDelta = new Vector2(860f, 26f);
        Image back = Img(frameRect, "바탕", null, new Color(0.08f, 0.02f, 0.03f, 0.85f));
        Stretch(back.rectTransform);
        Sprite white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        fillSprite = white;
        fillArea = new Vector4(0f, 1f, 0f, 1f);
        trail = Filled("뒤따르는 막대", new Color(1f, 0.85f, 0.85f, 0.9f));
        fill = Filled("체력", new Color(0.85f, 0.12f, 0.2f));
        flash = Filled("번쩍", new Color(1f, 1f, 1f, 0f));
        Label("이름", bossName, 28, TextAnchor.LowerLeft, new Vector2(0f, 1f));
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

    void Update()
    {
        if (root == null) return;
        bool fighting;
        if (slot >= 0)
        {
            // 작은 보스 바: 그 보스만 봄. 보스가 죽거나 지워져도 빈 채로 남음 (BossSplitPhase가 지울 때까지)
            boss = fixedBoss;
            fighting = true;
        }
        else
        {
            if ((boss == null || !boss.isActiveAndEnabled) && Time.unscaledTime >= nextFind)
            {
                boss = null;
                foreach (BossController b in FindObjectsByType<BossController>(FindObjectsSortMode.None))
                    if (!BossSplitPhase.IsMini(b)) { boss = b; break; }   // [12-09] 작은 보스는 작은 바가 보여 줌
                nextFind = Time.unscaledTime + 0.5f;
            }
            fighting = boss != null && boss.isActiveAndEnabled
                       && boss.CurrentState != BossController.BossState.Waiting
                       && boss.CurrentState != BossController.BossState.Death;
        }
        if (root.activeSelf != fighting)
        {
            root.SetActive(fighting);
            if (fighting) { lastRatio = Ratio(); shown = trailShown = 0f; appear = 0f; intro = 0f; nextPlace = 0f; }
        }
        if (!fighting) return;
        if (Time.unscaledTime >= nextPlace) { nextPlace = Time.unscaledTime + 1f; PlaceNextToHud(); }
        float dt = Time.unscaledDeltaTime;

        float r = Ratio();
        // 나타나기: 위에서 내려오며 흐릿 → 선명, 체력이 0에서 차오름
        appear = Mathf.MoveTowards(appear, 1f, dt / 0.35f);
        if (slot >= 0 && hueMat == null && fill != null && (hue != 0f || sat != 1f))
        {
            Shader s = Resources.Load<Shader>("보스분열/BossHueUI");
            if (s != null)
            {
                hueMat = new Material(s); hueMat.SetFloat("_Hue", hue); hueMat.SetFloat("_Sat", sat); fill.material = hueMat;
                // [12-10 사용자] 보라 보스 바는 틀(초상화 아이콘·테두리)도 같은 보라로 (빨간 보스 바는 색상을 안 돌리니 그대로)
                if (hue != 0f && frameImg != null)
                {
                    Material fm = new Material(s); fm.SetFloat("_Hue", hue); fm.SetFloat("_Sat", 1f); frameImg.material = fm;
                    foreach (Text t in frameRect.GetComponentsInChildren<Text>())
                    {
                        Outline o = t.GetComponent<Outline>(); if (o != null) o.effectColor = new Color(0.25f, 0f, 0.35f, 0.9f);
                        foreach (Shadow sh in t.GetComponents<Shadow>()) if (!(sh is Outline)) sh.effectColor = new Color(0.8f, 0.3f, 1f, 0.45f);
                    }
                }
            }
        }
        bool gone = slot >= 0 && (boss == null || boss.CurrentState == BossController.BossState.Death);   // [12-09] 잡은 작은 보스: 빈 채로 어둡게
        group.alpha = appear * (gone ? 0.55f : 1f);
        if (frameImg != null) frameImg.color = gone ? new Color(0.4f, 0.4f, 0.42f) : Color.white;
        if (intro < 1f)
        {
            intro = Mathf.MoveTowards(intro, 1f, dt / 0.9f);
            float e = 1f - (1f - intro) * (1f - intro);
            shown = trailShown = r * e;
            lastRatio = r;
        }
        else
        {
            if (r < lastRatio - 0.0001f) { flashLeft = 0.18f; shakeLeft = 0.16f; trailHold = 0.35f; }   // 맞음
            lastRatio = r;
            shown = r;
            if (trailShown < r) trailShown = r;
            else if (trailHold > 0f) trailHold -= dt;
            else trailShown = Mathf.MoveTowards(trailShown, r, trailSpeed * dt);
        }

        SetFill(fill, shown);
        SetFill(trail, trailShown);
        SetFill(flash, shown);
        flashLeft = Mathf.Max(0f, flashLeft - dt);
        flash.color = new Color(1f, 1f, 1f, 0.75f * (flashLeft / 0.18f));

        // 흔들림
        shakeLeft = Mathf.Max(0f, shakeLeft - dt);
        Vector2 shake = shakeLeft > 0f ? Random.insideUnitCircle * 5f * (shakeLeft / 0.16f) : Vector2.zero;
        frameRect.anchoredPosition = basePos + shake + Vector2.up * (1f - appear) * 40f;

        // 체력 25% 이하: 깜빡임
        float low = r <= 0.25f ? 0.82f + 0.18f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 9f)) : 1f;
        bool enraged = r <= 0.5f;
        fill.color = (enraged ? new Color(1f, 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f), 0.88f, low) : new Color(1f, 1f, 1f, low)) * tint;

        if (percent != null) percent.text = Mathf.CeilToInt(r * 100f) + "%";

        // 빛줄기: 체력이 남은 칸 안을 왼쪽 → 오른쪽으로 지나감 (2.4초마다)
        if (shineArea != null)
        {
            shineArea.sizeDelta = new Vector2(Mathf.Max(0f, FillX(shown) - effectLeft * spriteW * k), 0f);
            shineT += dt;
            if (shineT > 2.4f) shineT = 0f;
            float w = shineArea.rect.width;
            float sk = Mathf.Clamp01(shineT / 0.9f);
            shine.anchoredPosition = new Vector2(Mathf.Lerp(-60f, w + 60f, sk), 0f);
            shine.GetComponent<Image>().enabled = shineT < 0.9f;
        }

        // 체력 끝 빛: 체력 막대 오른쪽 끝에서 살짝 숨 쉬듯 반짝 (맞으면 크게)
        if (tip != null)
        {
            Image ti = tip.GetComponent<Image>();
            ti.enabled = shown > 0.001f;
            tip.anchoredPosition = new Vector2(FillX(shown), 0f);
            float fh = frameRect.rect.height * (fillArea.w - fillArea.z);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            float hit = flashLeft / 0.18f;
            tip.sizeDelta = new Vector2(fh * (1.0f + 0.25f * pulse + 1.0f * hit), fh * (1.4f + 0.3f * pulse + 1.0f * hit));
            ti.color = new Color(1f, 0.85f, 0.65f, 0.55f + 0.3f * pulse + 0.15f * hit);
        }

        // 초상화 빛: 심장처럼 두 번 뛰기 (절반 이하면 빨라짐)
        if (portraitGlow != null)
        {
            float period = enraged ? 0.6f : 1.1f;
            beatT = Mathf.Repeat(beatT + dt, period);
            float p = Mathf.Exp(-beatT / period * 9f) + 0.6f * Mathf.Exp(-Mathf.Max(0f, beatT / period - 0.22f) * 9f) * (beatT / period > 0.22f ? 1f : 0f);
            float h = frameRect.rect.height;
            portraitGlow.sizeDelta = Vector2.one * h * (0.95f + 0.18f * p);
            float glowA = 0.3f + 0.45f * Mathf.Clamp01(p);
            portraitGlow.GetComponent<Image>().color = slot >= 0 && hue != 0f
                ? new Color(enraged ? 0.75f : 0.8f, 0.3f, 1f, glowA)   // [12-10] 보라 보스 바: 초상화 뒤 빛도 보랏빛
                : new Color(1f, enraged ? 0.15f : 0.3f, 0.3f, glowA);
        }
    }

    // 체력 비율 → 그림 안에서 채울 양 (그림 왼쪽 빈 곳은 건너뜀)
    void SetFill(Image i, float ratio)
    {
        if (i == null) return;
        if (i == fill && fillMask != null)   // 체력 그림: 남은 만큼 오른쪽을 가림
        {
            fill.enabled = ratio > 0.0001f;
            fillMask.padding = new Vector4(0f, 0f, Mathf.Max(0f, frameRect.rect.width - FillX(ratio)), 0f);
            return;
        }
        if (boxed && i != fill)   // 흰 네모: 칸 안에서 비율만큼 늘림
        {
            RectTransform r = i.rectTransform;
            float boxW = ((RectTransform)r.parent).rect.width;
            float x = k > 0f ? (FillX(ratio) - effectLeft * spriteW * k) / Mathf.Max(1f, boxW) : ratio;   // 그림 막대 끝과 같은 곳까지
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(Mathf.Clamp01(x), 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return;
        }
        i.fillAmount = Mathf.Lerp(fillArea.x, fillArea.y, Mathf.Clamp01(ratio));
        if (ratio <= 0.0001f) i.fillAmount = 0f;
    }

    float nextPlace;
    readonly Vector3[] corners = new Vector3[4];

    // 플레이어 상태창(PlayerHUDDisplay: 캡슐·체력·백신 그림)의 화면 위 범위를 재서, 그 오른쪽 옆·같은 높이에 체력바를 둠
    void PlaceNextToHud()
    {
        if (frameRect == null) return;
        RectTransform canvasRect = (RectTransform)root.transform;
        Vector2 size = canvasRect.rect.size;
        float right = -1f, low = float.MaxValue, high = float.MinValue;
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
                    local += size * 0.5f;   // 왼쪽 아래 기준으로
                    if (local.y < size.y * 0.6f) continue;   // 화면 위쪽에 있는 상태창만
                    right = Mathf.Max(right, local.x);
                    low = Mathf.Min(low, local.y);
                    high = Mathf.Max(high, local.y);
                }
            }
        bool art = frameSprite != null && fillSprite != null && fillArea.x > 0f;
        float x = right > 0f ? right + (art ? 4f : 30f) : 780f;
        float y = right > 0f ? (low + high) * 0.5f : size.y - 60f;
        if (art)
        {
            float natural = spriteW * k;   // 그림 그대로 비율일 때 가로
            float width = Mathf.Clamp(size.x - x - 40f, natural, Mathf.Max(natural, barWidth));
            if (slot >= 0)   // [12-09] 작은 보스 바 2개: 큰 바 자리를 반씩 나란히 (그림보다 짧아지진 않음)
            {
                const float gap = 24f;
                width = Mathf.Max(natural, (width - gap) * 0.5f);
                x += slot * (width + gap);
            }
            frameRect.sizeDelta = new Vector2(width, barHeight);
            y = Mathf.Min(y, size.y - frameRect.sizeDelta.y * 0.5f + 10f);   // 화면 위로 너무 나가지 않게
        }
        else frameRect.sizeDelta = new Vector2(Mathf.Clamp(size.x - x - 60f, 300f, 860f), 26f);
        basePos = new Vector2(x, y);
    }

    float Ratio()
    {
        if (boss == null) return 0f;   // [12-09] 잡혀서 지워진 작은 보스
        int max = slot >= 0 && fixedMax > 0 ? fixedMax : MaxField != null ? (int)MaxField.GetValue(boss) : 200;
        return max > 0 ? Mathf.Clamp01((float)boss.CurrentHP / max) : 0f;
    }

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

    // 가장자리만 살짝 부드러운 동그라미
    static Sprite discSprite;
    static Sprite Disc()
    {
        if (discSprite != null) return discSprite;
        const int s = 128;
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - (s - 1) * 0.5f, y - (s - 1) * 0.5f).magnitude;
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(s * 0.5f - d));
            }
        t.SetPixels(px); t.Apply();
        discSprite = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return discSprite;
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite == null) whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return whiteSprite;
    }

    // 위가 밝고 아래로 갈수록 투명해지는 띠 (윤기)
    static Sprite Gloss()
    {
        if (glossSprite != null) return glossSprite;
        const int w = 4, h = 32;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Pow(y / (h - 1f), 1.6f));
        t.SetPixels(px); t.Apply();
        glossSprite = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return glossSprite;
    }

    // 가운데가 밝고 양옆으로 흐려지는 세로 띠
    static Sprite Band()
    {
        if (bandSprite != null) return bandSprite;
        const int w = 32, h = 4;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = Mathf.Abs(x - (w - 1) * 0.5f) / (w * 0.5f);
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
            }
        t.SetPixels(px); t.Apply();
        bandSprite = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return bandSprite;
    }
}
