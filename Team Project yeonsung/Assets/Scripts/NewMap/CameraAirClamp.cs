using System.Collections.Generic;
using UnityEngine;

// 카메라가 방·통로(빈 공간) 바깥의 땅 속을 많이 보여 주지 않게 막습니다. (새 맵 전용, Main Camera에 붙임)
// - 시작할 때 '새맵_회색상자/땅'의 충돌 범위로 땅/빈 공간 격자를 만듦 (맵 테두리 바깥은 땅)
// - 매 프레임: 화면 안에서 플레이어와 이어진 빈 공간(지금 방)의 위·아래·왼·오른쪽 끝을 찾고, 화면이 그 끝에서 margin보다 더 땅 속을 보여 주면 안쪽으로 밀어 넣음
//   (맨 아래 방의 바닥 밑, 맨 위 천장 위, 벽 너머). 방이 화면보다 좁으면 방 가운데에 맞춤
// - 팀원 CameraFollow는 고치지 않음. CameraFollow(-100)가 옮긴 뒤에 위치를 맞추고, 그다음 CameraZoneClamp(-90)가 기둥 구역을 막음
// - 보이는 방이 바뀔 때 화면이 휙 움직이지 않게, 카메라가 갈 수 있는 범위를 moveSpeed(칸/초)로 천천히 옮김. 범위 안에서는 원래대로 따라감
[DefaultExecutionOrder(-95)]   // CameraFollow(-100) 다음, CameraZoneClamp(-90) 전 → 기둥 구역 막기(사진 4 왼쪽 벽)가 마지막에 적용됨
public class CameraAirClamp : MonoBehaviour
{
    [Tooltip("빈 공간 끝에서 이만큼(칸)까지만 땅 속을 보여 줌")]
    public float margin = 1.5f;
    [Tooltip("카메라가 갈 수 있는 범위가 바뀌는 빠르기 (칸/초). 작을수록 방이 바뀔 때 천천히 움직임")]
    public float moveSpeed = 6f;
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

        RefreshDoors();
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
                if (nx < x0 || nx >= x1 || ny < y0 || ny >= y1 || seen[nx, ny] || solid[nx, ny] || DoorAt(nx, ny)) continue;
                seen[nx, ny] = true;
                queue.Enqueue(nx * gh + ny);
            }
        }
        air = Rect.MinMaxRect(minX + ax0 * Cell, minY + ay0 * Cell, minX + (ax1 + 1) * Cell, minY + (ay1 + 1) * Cell);
        return true;
    }

    // 닫힌 보스방 문(BossRoomDoor)도 벽처럼 봄 → 보스전 중에 문 너머(보스 전 방)가 화면에 안 보임 (11-29)
    readonly List<Bounds> doors = new List<Bounds>();
    BossRoomDoor[] doorObjects;
    float nextDoorFind;

    void RefreshDoors()
    {
        if (doorObjects == null || Time.unscaledTime >= nextDoorFind)
        {
            doorObjects = FindObjectsByType<BossRoomDoor>(FindObjectsSortMode.None);
            nextDoorFind = Time.unscaledTime + 1f;
        }
        doors.Clear();
        foreach (BossRoomDoor d in doorObjects)
        {
            if (d == null || !d.IsClosed) continue;
            foreach (Collider2D c in d.GetComponentsInChildren<Collider2D>())
                if (c.enabled) { Bounds b = c.bounds; b.Expand(Cell); doors.Add(b); }
        }
    }

    bool DoorAt(int x, int y)
    {
        if (doors.Count == 0) return false;
        Vector3 p = new Vector3(minX + (x + 0.5f) * Cell, minY + (y + 0.5f) * Cell, 0f);
        foreach (Bounds b in doors)
            if (p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y) return true;
        return false;
    }

    // 카메라 중심이 갈 수 있는 범위 (지금 쓰는 값). 목표 범위로 천천히 옮겨 가서, 보이는 방이 바뀔 때 화면이 휙 움직이지 않음
    float curXLo, curXHi, curYLo, curYHi;

    void LateUpdate()
    {
        if (solid == null || cam == null || !cam.orthographic) return;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector3 cur = transform.position;

        // 목표 범위: 지금 위치에서 보이는 방 기준 (밀어 넣으면 보이는 빈 공간이 바뀌므로 몇 번 반복)
        Vector2 p = cur;
        float xLo = float.NegativeInfinity, xHi = float.PositiveInfinity, yLo = float.NegativeInfinity, yHi = float.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            if (!AirBounds(p.x - halfW, p.x + halfW, p.y - halfH, p.y + halfH, out Rect air)) break;
            xLo = air.xMin - margin + halfW; xHi = air.xMax + margin - halfW;
            if (xLo > xHi) xLo = xHi = (air.xMin + air.xMax) * 0.5f;   // 방이 화면보다 좁으면 가운데
            yLo = air.yMin - margin + halfH; yHi = air.yMax + margin - halfH;
            if (yLo > yHi) yLo = yHi = (air.yMin + air.yMax) * 0.5f;
            p.x = Mathf.Clamp(p.x, xLo, xHi);
            p.y = Mathf.Clamp(p.y, yLo, yHi);
        }
        if (float.IsInfinity(xLo)) return;

        if (snapNext)
        {
            curXLo = xLo; curXHi = xHi; curYLo = yLo; curYHi = yHi;
            snapNext = false;
        }
        else
        {
            curXLo = Ease(curXLo, xLo); curXHi = Ease(curXHi, xHi);
            curYLo = Ease(curYLo, yLo); curYHi = Ease(curYHi, yHi);
        }
        float x = curXLo > curXHi ? (curXLo + curXHi) * 0.5f : Mathf.Clamp(cur.x, curXLo, curXHi);
        float y = curYLo > curYHi ? (curYLo + curYHi) * 0.5f : Mathf.Clamp(cur.y, curYLo, curYHi);

        // 플레이어는 항상 화면 가장자리에서 keepPlayerInside칸 안쪽에 보이게 (범위가 천천히 바뀌는 동안 놓치지 않게)
        if (player != null)
        {
            Vector2 pp = player.transform.position;
            float kx = Mathf.Max(0f, halfW - keepPlayerInside), ky = Mathf.Max(0f, halfH - keepPlayerInside);
            x = Mathf.Clamp(x, pp.x - kx, pp.x + kx);
            y = Mathf.Clamp(y, pp.y - ky, pp.y + ky);
        }
        // 맵 오른쪽 끝: 화면 오른쪽 가장자리가 rightEdge를 넘지 않음 (보스방 오른쪽 벽 — 출구 밖 빈 곳이 안 보이게, 11-29)
        if (!float.IsInfinity(rightEdge)) x = Mathf.Min(x, rightEdge - halfW);
        transform.position = new Vector3(x, y, cur.z);
    }

    [Tooltip("화면 오른쪽 끝이 이 x를 넘지 않음 (Infinity = 제한 없음). 메뉴 23이 보스방 오른쪽 벽으로 맞춤")]
    public float rightEdge = float.PositiveInfinity;

    [Tooltip("플레이어가 화면 가장자리에서 최소 이만큼(칸) 안쪽에 보이게")]
    public float keepPlayerInside = 2f;
    [Tooltip("범위가 이보다 많이(칸) 바뀌면(떨어지기·순간이동) 빨리 따라감")]
    public float bigJump = 6f;

    // 평소엔 moveSpeed(칸/초)로 천천히, 차이가 bigJump보다 크면 차이에 비례해 빠르게
    float Ease(float from, float to)
    {
        float diff = Mathf.Abs(to - from);
        float speed = diff > bigJump ? Mathf.Max(moveSpeed, diff * 3f) : moveSpeed;
        return Mathf.MoveTowards(from, to, speed * Time.unscaledDeltaTime);
    }
}
