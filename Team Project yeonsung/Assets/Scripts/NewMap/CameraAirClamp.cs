using System.Collections.Generic;
using UnityEngine;

// 카메라가 방·통로(빈 공간) 바깥의 땅 속을 많이 보여 주지 않게 막습니다. (새 맵 전용, Main Camera에 붙임)
// - 시작할 때 '새맵_회색상자/땅'의 충돌 범위로 땅/빈 공간 격자를 만듦 (맵 테두리 바깥은 땅)
// - 매 프레임: 화면 안에서 플레이어와 이어진 빈 공간(지금 방)의 위·아래·왼·오른쪽 끝을 찾고, 화면이 그 끝에서 margin보다 더 땅 속을 보여 주면 안쪽으로 밀어 넣음
//   (맨 아래 방의 바닥 밑, 맨 위 천장 위, 벽 너머). 방이 화면보다 좁으면 방 가운데에 맞춤
// - 팀원 CameraFollow는 고치지 않음. CameraFollow(-100)·CameraZoneClamp(-90)가 옮긴 뒤에 위치만 한 번 더 맞춤
// - 보이는 빈 공간이 바뀔 때 화면이 툭 튀지 않게, 밀어 넣는 움직임은 moveSpeed로 부드럽게
[DefaultExecutionOrder(-80)]
public class CameraAirClamp : MonoBehaviour
{
    [Tooltip("빈 공간 끝에서 이만큼(칸)까지만 땅 속을 보여 줌")]
    public float margin = 1.5f;
    [Tooltip("밀어 넣는 빠르기 (칸/초). 빈 공간이 바뀔 때 화면이 툭 튀지 않게")]
    public float moveSpeed = 25f;
    [Tooltip("땅 블록 묶음 경로")]
    public string groundPath = "새맵_회색상자/땅";

    const float Cell = 0.25f;
    bool[,] solid;
    float minX, minY;
    int gw, gh;
    Camera cam;
    bool snapNext = true;

    void OnEnable() { GameFlowManager.OnPlayerRespawn += Snap; }
    void OnDisable() { GameFlowManager.OnPlayerRespawn -= Snap; }
    void Snap() { snapNext = true; }   // 부활처럼 멀리 옮겨진 순간에는 바로 맞춤

    void Start()
    {
        cam = GetComponent<Camera>();
        BuildGrid();
    }

    void BuildGrid()
    {
        GameObject g = GameObject.Find(groundPath);
        if (g == null) { Debug.LogWarning("[새맵] 카메라: '" + groundPath + "'를 못 찾아서 끔"); enabled = false; return; }
        List<Bounds> blocks = new List<Bounds>();
        foreach (BoxCollider2D c in g.GetComponentsInChildren<BoxCollider2D>())
            if (!c.isTrigger && c.enabled) blocks.Add(c.bounds);
        if (blocks.Count == 0) { enabled = false; return; }
        Bounds all = blocks[0];
        foreach (Bounds b in blocks) all.Encapsulate(b);
        minX = all.min.x; minY = all.min.y;
        gw = Mathf.CeilToInt(all.size.x / Cell);
        gh = Mathf.CeilToInt(all.size.y / Cell);
        solid = new bool[gw, gh];
        foreach (Bounds b in blocks)
        {
            int x0 = Mathf.RoundToInt((b.min.x - minX) / Cell), x1 = Mathf.RoundToInt((b.max.x - minX) / Cell);
            int y0 = Mathf.RoundToInt((b.min.y - minY) / Cell), y1 = Mathf.RoundToInt((b.max.y - minY) / Cell);
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(gw, x1); x++)
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(gh, y1); y++)
                    solid[x, y] = true;
        }
    }

    bool Air(int x, int y) { return x >= 0 && y >= 0 && x < gw && y < gh && !solid[x, y]; }

    // 화면 네모 안에서 플레이어 칸과 이어진 빈 공간(지금 방)의 범위 — 벽 너머 다른 방은 넣지 않음 (할로우 나이트처럼 방 단위)
    readonly Queue<int> queue = new Queue<int>();
    bool[,] seen;
    PlayerController player;

    bool AirBounds(float l, float r, float b, float t, out Rect air)
    {
        air = default;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null) return false;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((l - minX) / Cell)), x1 = Mathf.Min(gw, Mathf.CeilToInt((r - minX) / Cell));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((b - minY) / Cell)), y1 = Mathf.Min(gh, Mathf.CeilToInt((t - minY) / Cell));
        if (x1 <= x0 || y1 <= y0) return false;

        // 시작 칸: 플레이어 몸 가운데 (땅에 살짝 묻혀 있으면 가까운 빈 칸)
        Collider2D pc = player.GetComponent<Collider2D>();
        Vector2 pp = pc != null ? (Vector2)pc.bounds.center : (Vector2)player.transform.position;
        int sx = Mathf.FloorToInt((pp.x - minX) / Cell), sy = Mathf.FloorToInt((pp.y - minY) / Cell);
        bool found = false;
        for (int rr = 0; rr <= 6 && !found; rr++)
            for (int dx = -rr; dx <= rr && !found; dx++)
                for (int dy = -rr; dy <= rr && !found; dy++)
                    if (Air(sx + dx, sy + dy) && sx + dx >= x0 && sx + dx < x1 && sy + dy >= y0 && sy + dy < y1)
                    { sx += dx; sy += dy; found = true; }
        if (!found) return false;

        if (seen == null || seen.GetLength(0) != gw || seen.GetLength(1) != gh) seen = new bool[gw, gh];
        else for (int x = x0; x < x1; x++) for (int y = y0; y < y1; y++) seen[x, y] = false;
        int ax0 = sx, ax1 = sx, ay0 = sy, ay1 = sy;
        queue.Clear();
        queue.Enqueue(sx * gh + sy); seen[sx, sy] = true;
        while (queue.Count > 0)
        {
            int v = queue.Dequeue(), x = v / gh, y = v % gh;
            if (x < ax0) ax0 = x; if (x > ax1) ax1 = x;
            if (y < ay0) ay0 = y; if (y > ay1) ay1 = y;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (nx < x0 || nx >= x1 || ny < y0 || ny >= y1 || seen[nx, ny] || solid[nx, ny]) continue;
                seen[nx, ny] = true;
                queue.Enqueue(nx * gh + ny);
            }
        }
        air = Rect.MinMaxRect(minX + ax0 * Cell, minY + ay0 * Cell, minX + (ax1 + 1) * Cell, minY + (ay1 + 1) * Cell);
        return true;
    }

    void LateUpdate()
    {
        if (solid == null || cam == null || !cam.orthographic) return;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector3 cur = transform.position;
        Vector2 p = cur;
        for (int i = 0; i < 3; i++)   // 밀어 넣으면 보이는 빈 공간이 바뀌므로 몇 번 반복
        {
            if (!AirBounds(p.x - halfW, p.x + halfW, p.y - halfH, p.y + halfH, out Rect air)) break;
            float lo = air.xMin - margin + halfW, hi = air.xMax + margin - halfW;
            p.x = lo > hi ? (air.xMin + air.xMax) * 0.5f : Mathf.Clamp(p.x, lo, hi);
            lo = air.yMin - margin + halfH; hi = air.yMax + margin - halfH;
            p.y = lo > hi ? (air.yMin + air.yMax) * 0.5f : Mathf.Clamp(p.y, lo, hi);
        }
        Vector3 goal = new Vector3(p.x, p.y, cur.z);
        transform.position = snapNext ? goal : Vector3.MoveTowards(cur, goal, moveSpeed * Time.unscaledDeltaTime);
        snapNext = false;
    }
}
