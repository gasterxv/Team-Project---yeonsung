using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 결과 화면(ResultScene, 팀원 작품) 배경 꾸미기 (11-29).
// 씬 파일은 건드리지 않고, 결과 화면이 열리면 스스로 붙어서 팀원 'Background' 바로 위(글자·카드·버튼 뒤)에 그림:
//   ① 가운데가 살짝 밝은 붉은 빛 + 가장자리 어둡게  ② 제목 뒤 붉은 빛이 느린 심장 박자로 숨 쉼
//   ③ 적혈구가 천천히 떠다님  ④ 청록 치료 알갱이가 위로 올라감  ⑤ 아래쪽 잔잔한 심전도 줄  ⑥ 처음에 하얀 화면에서 서서히 나타남
// 그래서 Play를 해야 보임 (Edit 화면에는 안 보임). 끄려면 이 파일의 Boot 줄을 주석 처리.
public class ResultBackdrop : MonoBehaviour
{
    const string ResultSceneName = "ResultScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != ResultSceneName) return;
        ResultScreen rs = FindFirstObjectByType<ResultScreen>();
        Canvas canvas = rs != null ? rs.GetComponentInParent<Canvas>() : FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        canvas = canvas.rootCanvas;
        if (canvas.GetComponentInChildren<ResultBackdrop>(true) != null) return;

        GameObject g = new GameObject("배경 꾸미기 (ResultBackdrop)", typeof(RectTransform));
        RectTransform rt = (RectTransform)g.transform;
        // 팀원 Background(ResultUI 안)와 같은 부모·같은 크기로, 바로 위 순서에 둠
        RectTransform bg = FindDeep(canvas.transform, "Background") as RectTransform;
        if (bg != null)
        {
            rt.SetParent(bg.parent, false);
            rt.anchorMin = bg.anchorMin; rt.anchorMax = bg.anchorMax; rt.pivot = bg.pivot;
            rt.anchoredPosition = bg.anchoredPosition; rt.sizeDelta = bg.sizeDelta;
            rt.SetSiblingIndex(bg.GetSiblingIndex() + 1);
        }
        else
        {
            rt.SetParent(canvas.transform, false);
            Stretch(rt);
            rt.SetSiblingIndex(0);
        }
        g.AddComponent<ResultBackdrop>().canvas = canvas;
    }

    // ---------------- 만들기 ----------------
    Canvas canvas;
    RectTransform self;
    RawImage pulse, ecg, fade;
    Cell[] cells;
    Mote[] motes;
    float time;

    struct Cell { public RectTransform rt; public RawImage img; public Vector2 pos; public float size, speed, rot, rotSpeed, phase, alpha; }
    struct Mote { public RectTransform rt; public RawImage img; public Vector2 pos; public float size, speed, phase, alpha; }

    static Texture2D softTex, cellTex, ecgTex;

    void Start()
    {
        self = (RectTransform)transform;
        Vector2 size = Size();

        // ① 붉은 빛 배경 (팀원 단색 배경 위를 덮음)
        RawImage back = Raw("붉은 빛", BackTexture(), Color.white);
        Stretch(back.rectTransform);

        // ② 제목 뒤 숨 쉬는 빛
        pulse = Raw("제목 뒤 빛", Soft(), Color.clear);
        pulse.rectTransform.anchoredPosition = new Vector2(0f, size.y * 0.22f);

        // ③ 적혈구
        cells = new Cell[13];
        for (int i = 0; i < cells.Length; i++)
        {
            RawImage img = Raw("적혈구", CellTexture(), Color.clear);
            float depth = Random.value;   // 0 = 멀리(작고 흐림), 1 = 가까이(크고 진함)
            cells[i] = new Cell
            {
                rt = img.rectTransform, img = img,
                pos = new Vector2(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(-0.5f, 0.5f) * size.y),
                size = Mathf.Lerp(50f, 190f, depth * depth),
                speed = Mathf.Lerp(12f, 40f, depth),
                rot = Random.Range(0f, 360f), rotSpeed = Random.Range(-12f, 12f),
                phase = Random.Range(0f, 10f),
                alpha = Mathf.Lerp(0.12f, 0.32f, depth),
            };
        }

        // ④ 치료 알갱이
        motes = new Mote[38];
        for (int i = 0; i < motes.Length; i++)
        {
            RawImage img = Raw("치료 알갱이", Soft(), Color.clear);
            motes[i] = new Mote
            {
                rt = img.rectTransform, img = img,
                pos = new Vector2(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(-0.5f, 0.5f) * size.y),
                size = Random.Range(8f, 22f),
                speed = Random.Range(18f, 55f),
                phase = Random.Range(0f, 10f),
                alpha = Random.Range(0.25f, 0.7f),
            };
        }

        // ⑤ 아래쪽 심전도 줄 (옆으로 천천히 흐름)
        ecg = Raw("심전도 줄", EcgTexture(), new Color(0.3f, 1f, 0.95f, 0.16f));
        RectTransform er = ecg.rectTransform;
        er.anchorMin = new Vector2(0f, 0f); er.anchorMax = new Vector2(1f, 0f);
        er.pivot = new Vector2(0.5f, 0f);
        er.sizeDelta = new Vector2(0f, 110f);
        er.anchoredPosition = new Vector2(0f, 40f);

        // ⑥ 처음 하얀 화면 → 서서히 결과 화면 (출구에서 하얗게 밝아진 것에 이어짐, 맨 위에 그림)
        GameObject f = new GameObject("처음 하얗게", typeof(RectTransform));
        f.transform.SetParent(canvas.transform, false);
        fade = f.AddComponent<RawImage>();
        fade.color = Color.white;
        fade.raycastTarget = false;
        Stretch(fade.rectTransform);
        f.transform.SetAsLastSibling();
    }

    void Update()
    {
        if (self == null || cells == null || motes == null) return;   // Play 중 코드가 다시 불러와지면 목록이 비어서 (오류 방지)
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        time += dt;
        Vector2 size = Size();
        float hw = size.x * 0.5f, hh = size.y * 0.5f;

        // 숨 쉬는 빛: 1.1초마다 두 번 뛰는 차분한 심장 박자
        float beat = Mathf.Repeat(time, 1.1f);
        float pump = Mathf.Exp(-beat * 9f) + 0.55f * Mathf.Exp(-Mathf.Max(0f, beat - 0.22f) * 9f) * (beat > 0.22f ? 1f : 0f);
        float ps = size.y * (1.05f + 0.06f * pump);
        pulse.rectTransform.sizeDelta = new Vector2(ps * 1.7f, ps);
        pulse.color = new Color(1f, 0.32f, 0.42f, 0.06f + 0.06f * pump);

        for (int i = 0; i < cells.Length; i++)
        {
            ref Cell c = ref cells[i];
            c.phase += dt;
            c.pos.x += c.speed * dt;
            c.pos.y += Mathf.Sin(c.phase * 0.5f) * 8f * dt;
            c.rot += c.rotSpeed * dt;
            if (c.pos.x > hw + c.size) { c.pos.x = -hw - c.size; c.pos.y = Random.Range(-hh, hh); }
            c.rt.anchoredPosition = c.pos;
            // 살짝 기울어진 원반처럼 보이게 세로를 줄임
            c.rt.sizeDelta = new Vector2(c.size, c.size * (0.75f + 0.2f * Mathf.Sin(c.phase * 0.3f)));
            c.rt.localRotation = Quaternion.Euler(0f, 0f, c.rot);
            c.img.color = new Color(0.95f, 0.22f, 0.3f, c.alpha * Appear());
        }

        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote m = ref motes[i];
            m.phase += dt;
            m.pos.y += m.speed * dt;
            m.pos.x += Mathf.Sin(m.phase * 0.9f) * 14f * dt;
            if (m.pos.y > hh + 20f) { m.pos.y = -hh - 20f; m.pos.x = Random.Range(-hw, hw); }
            float twinkle = 0.6f + 0.4f * Mathf.Sin(m.phase * 2.3f);
            m.rt.anchoredPosition = m.pos;
            m.rt.sizeDelta = Vector2.one * m.size;
            m.img.color = new Color(0.45f, 1f, 0.95f, m.alpha * twinkle * Appear());
        }

        Rect uv = ecg.uvRect;
        uv.x = Mathf.Repeat(uv.x + dt * 0.09f, 1f);
        uv.width = Mathf.Max(1f, size.x / 1024f);   // 1024 = 그림 한 장 너비(박동 2번)
        ecg.uvRect = uv;

        if (fade != null)
        {
            float a = 1f - Mathf.Clamp01(time / 1.3f);
            fade.color = new Color(1f, 1f, 1f, a * a);
            if (a <= 0f) { Destroy(fade.gameObject); fade = null; }
        }
    }

    float Appear() { return Mathf.Clamp01(time / 1.2f); }

    Vector2 Size()
    {
        Vector2 s = self.rect.size;
        return s.x > 1f ? s : new Vector2(1920f, 1080f);
    }

    RawImage Raw(string name, Texture tex, Color color)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(transform, false);
        RawImage r = g.AddComponent<RawImage>();
        r.texture = tex;
        r.color = color;
        r.raycastTarget = false;   // 버튼 누르는 것 막지 않게
        return r;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { Transform f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }

    // ---------------- 그림 만들기 ----------------
    static Texture2D NewTex(int w, int h, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = wrap;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    static Texture2D BackTexture()
    {
        const int w = 384, h = 216;
        Texture2D t = NewTex(w, h);
        Color[] px = new Color[w * h];
        Color center = new Color(0.30f, 0.035f, 0.07f), edge = new Color(0.045f, 0.004f, 0.015f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x / (float)(w - 1)) * 2f - 1f, v = (y / (float)(h - 1)) * 2f - 1f;
                float d = Mathf.Sqrt(u * u * 0.85f + (v - 0.15f) * (v - 0.15f) * 1.4f);
                Color c = Color.Lerp(center, edge, Mathf.SmoothStep(0f, 1f, d / 1.25f));
                float n = (Random.value - 0.5f) / 255f;   // 줄무늬(띠) 안 생기게 아주 작은 얼룩
                px[y * w + x] = new Color(c.r + n, c.g + n, c.b + n, 1f);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D Soft()
    {
        if (softTex != null) return softTex;
        const int s = 64;
        softTex = NewTex(s, s);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float r = new Vector2(x - (s - 1) * 0.5f, y - (s - 1) * 0.5f).magnitude / (s * 0.5f);
                float a = Mathf.Clamp01(1f - r);
                px[y * s + x] = new Color(1f, 1f, 1f, a * a);
            }
        softTex.SetPixels(px);
        softTex.Apply();
        return softTex;
    }

    // 적혈구: 가장자리가 도톰하고 가운데가 오목한(어두운) 원반
    static Texture2D CellTexture()
    {
        if (cellTex != null) return cellTex;
        const int s = 128;
        cellTex = NewTex(s, s);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float r = new Vector2(x - (s - 1) * 0.5f, y - (s - 1) * 0.5f).magnitude / (s * 0.5f);
                float a = 1f - Mathf.SmoothStep(0.8f, 1f, r);
                float b = 0.55f + 0.45f * Mathf.SmoothStep(0.15f, 0.7f, r) - 0.25f * Mathf.SmoothStep(0.85f, 1f, r);
                px[y * s + x] = new Color(b, b, b, a);
            }
        cellTex.SetPixels(px);
        cellTex.Apply();
        return cellTex;
    }

    // 심전도: 1024 x 128 에 박동 2번 (옆으로 이어 붙여도 끊기지 않음)
    static Texture2D EcgTexture()
    {
        if (ecgTex != null) return ecgTex;
        const int w = 1024, h = 128;
        ecgTex = NewTex(w, h, TextureWrapMode.Repeat);
        float[] line = new float[w];
        for (int x = 0; x < w; x++) line[x] = Beat((x % 512) / 512f) * (h * 0.4f) + h * 0.42f;
        Color[] px = new Color[w * h];
        for (int x = 0; x < w; x++)
        {
            float lo = Mathf.Min(line[x], line[(x + w - 1) % w], line[(x + 1) % w]);
            float hi = Mathf.Max(line[x], line[(x + w - 1) % w], line[(x + 1) % w]);
            for (int y = 0; y < h; y++)
            {
                float d = y < lo ? lo - y : (y > hi ? y - hi : 0f);
                float core = Mathf.Clamp01(1f - d / 2.2f);
                float glow = Mathf.Clamp01(1f - d / 9f) * 0.35f;
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Max(core, glow * glow));
            }
        }
        ecgTex.SetPixels(px);
        ecgTex.Apply();
        return ecgTex;
    }

    // 한 박동 모양 (0~1 구간): 작은 물결(P) → 아래·크게 위·아래(QRS) → 둥근 물결(T)
    static float Beat(float t)
    {
        float v = 0f;
        v += 0.12f * Bump(t, 0.30f, 0.025f);
        v -= 0.15f * Bump(t, 0.40f, 0.008f);
        v += 1.00f * Bump(t, 0.43f, 0.010f);
        v -= 0.30f * Bump(t, 0.46f, 0.009f);
        v += 0.22f * Bump(t, 0.60f, 0.040f);
        return v;
    }

    static float Bump(float t, float c, float w) { float d = (t - c) / w; return Mathf.Exp(-d * d); }
}
