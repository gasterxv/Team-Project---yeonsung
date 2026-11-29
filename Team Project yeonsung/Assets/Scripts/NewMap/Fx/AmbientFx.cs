using UnityEngine;

// 배경 분위기 (11-29): 화면에 작은 혈구 부스러기가 천천히 떠다님. 먼 배경 그림 바로 앞, 땅·캐릭터 뒤에 그림.
// 카메라를 따라다니며 화면 밖으로 나간 알갱이는 반대편에서 다시 나타남. GameFx가 같이 만듦.
public class AmbientFx : MonoBehaviour
{
    public int count = 28;
    const int SortingOrder = -960;   // 먼 배경(-1001)보다 앞, 땅(-900)보다 뒤

    struct Mote { public SpriteRenderer r; public Vector2 pos, vel; public float size, phase, alpha; }
    Mote[] motes;
    Camera cam;
    float checkTimer;
    bool inGame;

    void Start()
    {
        motes = new Mote[count];
        for (int i = 0; i < count; i++)
        {
            GameObject g = new GameObject("배경 부스러기");
            g.transform.SetParent(transform, false);
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            r.sprite = i % 4 == 0 ? GameFx.Dot : GameFx.Soft;
            r.sortingOrder = SortingOrder;
            motes[i] = new Mote { r = r, phase = Random.Range(0f, 10f) };
            Respawn(ref motes[i], true);
        }
    }

    void Respawn(ref Mote m, bool anywhere)
    {
        Rect v = View();
        m.pos = anywhere ? new Vector2(Random.Range(v.xMin, v.xMax), Random.Range(v.yMin, v.yMax))
                         : new Vector2(Random.Range(v.xMin, v.xMax), v.yMin - 0.3f);
        m.vel = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.1f, 0.35f));
        m.size = Random.Range(0.06f, 0.2f);
        m.alpha = Random.Range(0.12f, 0.3f);
    }

    Rect View()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || !cam.orthographic) return new Rect(-10f, -6f, 20f, 12f);
        float h = cam.orthographicSize * 2f, w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        return new Rect(c.x - w * 0.5f - 0.5f, c.y - h * 0.5f - 0.5f, w + 1f, h + 1f);
    }

    void LateUpdate()
    {
        if (motes == null) return;
        if (cam == null) cam = Camera.main;
        checkTimer -= Time.unscaledDeltaTime;
        if (checkTimer <= 0f) { checkTimer = 0.5f; inGame = FindFirstObjectByType<PlayerController>() != null; }
        bool show = cam != null && inGame;   // 게임 화면에서만
        Rect v = View();
        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote m = ref motes[i];
            if (m.r == null) continue;
            m.r.enabled = show;
            if (!show) continue;
            m.phase += Time.deltaTime;
            m.pos += (m.vel + new Vector2(Mathf.Sin(m.phase * 0.7f) * 0.12f, 0f)) * Time.deltaTime;
            if (!v.Contains(m.pos))
            {
                // 카메라가 크게 움직였으면 화면 안 아무 데나, 아니면 아래에서 새로 올라옴
                bool far = m.pos.x < v.xMin - 3f || m.pos.x > v.xMax + 3f || m.pos.y < v.yMin - 3f || m.pos.y > v.yMax + 3f;
                Respawn(ref m, far || m.pos.x < v.xMin || m.pos.x > v.xMax);
            }
            float twinkle = 0.75f + 0.25f * Mathf.Sin(m.phase * 2f);
            m.r.transform.position = new Vector3(m.pos.x, m.pos.y, 0f);
            m.r.transform.localScale = Vector3.one * m.size;
            m.r.color = new Color(1f, 0.82f, 0.86f, m.alpha * twinkle);
        }
    }
}
