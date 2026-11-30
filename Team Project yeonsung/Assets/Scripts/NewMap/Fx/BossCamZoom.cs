using System.Collections.Generic;
using UnityEngine;

// [11-30 사용자] 보스 벽 튕기기(패턴 3) 동안 카메라를 뒤로 빼서 보스방이 화면에 거의 가득 차게 보여 줌. 끝나면 다시 원래대로.
// BossFx가 패턴 3 동안 Want()를 매 프레임 부름. 메인 카메라에 자동으로 붙음.
// 카메라 따라가기(CameraFollow·CameraZoneClamp)가 움직인 뒤, 흔들림(ScreenShake)·배경(ParallaxTile) 전에 실행
// 원경(카메라를 따라다니는 배경)은 원래 화면 크기에 맞춰져 있어서, 카메라가 멀어지는 만큼 같이 키워 잘리지 않게 함 (BossCamZoomBackground)
[DefaultExecutionOrder(-80)]
public class BossCamZoom : MonoBehaviour
{
    [Tooltip("보여 줄 보스방 가로 범위 (화면 왼쪽 끝·오른쪽 끝)")]
    public float viewLeft = 178.3f, viewRight = 215.9f;
    [Tooltip("화면 아래 끝 높이 (바닥 윗면 0, 바닥 그림이 끝나는 곳보다 위로)")]
    public float viewBottom = -2.4f;
    [Tooltip("멀어지는 데 걸리는 시간 / 돌아오는 데 걸리는 시간 (초)")]
    public float zoomOutTime = 1.0f, zoomInTime = 0.9f;   // 11-30 사용자: 좀 더 천천히 (0.45 → 1.0)

    /// <summary>지금 카메라가 원래보다 몇 배 멀리 보는지 (평소 1)</summary>
    public static float Scale = 1f;

    Camera cam;
    float baseSize = -1f, w, wantUntil;

    public static void Want()
    {
        Camera c = Camera.main;
        if (c == null) return;
        BossCamZoom z = c.GetComponent<BossCamZoom>();
        if (z == null) { z = c.gameObject.AddComponent<BossCamZoom>(); c.gameObject.AddComponent<BossCamZoomBackground>(); }
        z.wantUntil = Time.unscaledTime + 0.1f;
    }

    void OnDisable() { Scale = 1f; }

    void LateUpdate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null || !cam.orthographic) return;
        bool want = Time.unscaledTime < wantUntil;
        if (w <= 0f && !want) { baseSize = cam.orthographicSize; Scale = 1f; return; }   // 평소: 원래 크기 기억만
        if (baseSize < 0f) baseSize = cam.orthographicSize;

        w = Mathf.MoveTowards(w, want ? 1f : 0f, Time.unscaledDeltaTime / (want ? zoomOutTime : zoomInTime));
        float e = w * w * (3f - 2f * w);   // 부드럽게 시작·끝

        float fitSize = Mathf.Max(baseSize, (viewRight - viewLeft) * 0.5f / cam.aspect);   // 방 가로가 화면에 딱 맞는 크기
        cam.orthographicSize = Mathf.Lerp(baseSize, fitSize, e);
        Scale = cam.orthographicSize / baseSize;

        Vector3 p = transform.position;
        Vector2 center = new Vector2((viewLeft + viewRight) * 0.5f, viewBottom + fitSize);
        p.x = Mathf.Lerp(p.x, center.x, e);
        p.y = Mathf.Lerp(p.y, center.y, e);
        transform.position = p;

        if (w <= 0f) { cam.orthographicSize = baseSize; Scale = 1f; }   // 다 돌아옴
    }
}

// 원경(ParallaxTile)이 자리를 잡은 뒤, 카메라가 멀어진 배수만큼 카메라 중심 기준으로 키움 → 원래 화면에서 보이던 그대로 화면을 채움
[DefaultExecutionOrder(150)]   // ParallaxTile(100) 다음, 흔들림(200) 전
public class BossCamZoomBackground : MonoBehaviour
{
    readonly Dictionary<Transform, Vector3> baseScale = new Dictionary<Transform, Vector3>();
    ParallaxTile[] tiles;
    bool scaled;

    void LateUpdate()
    {
        float s = BossCamZoom.Scale;
        if (Mathf.Approximately(s, 1f))
        {
            if (scaled) { foreach (var kv in baseScale) if (kv.Key != null) kv.Key.localScale = kv.Value; scaled = false; }
            return;
        }
        if (tiles == null) tiles = FindObjectsByType<ParallaxTile>(FindObjectsSortMode.None);
        Vector3 c = transform.position;
        foreach (ParallaxTile t in tiles)
        {
            if (t == null) continue;
            Transform tr = t.transform;
            if (!baseScale.ContainsKey(tr)) baseScale[tr] = tr.localScale;
            tr.localScale = baseScale[tr] * s;
            Vector3 p = tr.position;   // ParallaxTile이 이번 프레임에 정한 자리
            tr.position = new Vector3(c.x + (p.x - c.x) * s, c.y + (p.y - c.y) * s, p.z);
        }
        scaled = true;
    }
}
