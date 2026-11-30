using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-30 사용자: 감염벽(문)과 그 위·아래 땅 벽이 일자가 되게 (보스방 입구·출구, 노란 문, 웨이브 감염벽)
// 메뉴: Tools > 새맵 > 31. 감염벽·벽 일자 맞추기 + 보스방 카메라 — 여러 번 눌러도 같은 결과
//   ① 문(보스방 입구, 노란 문) 바로 위 좁은 땅 기둥 → 가로를 감염벽 그림 폭과 같게. 그 때문에 옆에 틈이 생기면 옆 땅을 늘려 메움
//   ② 웨이브 감염벽과 겹친 좁은 땅 조각(매달린 벽) → 가로를 감염벽 그림 폭과 같게
//   (보스방 출구 쪽은 메뉴 28·23 숫자로 맞춤: 오른쪽 벽 = 출구 감염벽 폭)
//   ③ 보스방 카메라: 플레이어가 보스방 안에 있으면 화면이 입구·출구 감염벽 바깥을 안 보여 줌 (CameraZoneClamp 구역 '보스방')
//   → 땅 그림(메뉴 9)·오브젝트 그림(메뉴 10) 다시
public static class NewMapDoorAlign
{
    [MenuItem("Tools/새맵/31. 감염벽·벽 일자 맞추기 + 보스방 카메라")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        Transform ground = GameObject.Find("새맵_회색상자")?.transform.Find("땅");
        if (ground == null) { Debug.LogWarning("[새맵] 새맵_회색상자/땅이 없어요."); return; }
        Physics2D.SyncTransforms();
        Undo.SetCurrentGroupName("감염벽·벽 일자");
        int undo = Undo.GetCurrentGroup();
        string log = "";
        List<BoxCollider2D> blocks = new List<BoxCollider2D>(ground.GetComponentsInChildren<BoxCollider2D>(true));

        // ① 문 위 좁은 기둥 (보스방 출구는 메뉴 28이 맞춤 → 이름이 '[보스방] 오른쪽 벽'이면 건너뜀)
        foreach (Component d in Doors())
        {
            if (d is WaveRoom || !d.gameObject.activeInHierarchy) continue;
            Bounds col = ColBounds(d), art = ArtBounds(d);
            foreach (BoxCollider2D c in blocks)
            {
                if (c.isTrigger || c.name.StartsWith("[")) continue;
                Bounds g = c.bounds;
                if (Mathf.Abs(g.min.y - col.max.y) > 0.15f || g.size.x > 3f) continue;
                if (g.max.x < art.min.x - 0.05f || g.min.x > art.max.x + 0.05f) continue;
                if (Mathf.Abs(g.min.x - art.min.x) < 0.02f && Mathf.Abs(g.max.x - art.max.x) < 0.02f) { log += "\n  " + d.name + " 위 벽: 이미 일자"; continue; }
                log += "\n  " + d.name + " 위 벽 x " + g.min.x.ToString("0.##") + "~" + g.max.x.ToString("0.##") + " → " + art.min.x.ToString("0.##") + "~" + art.max.x.ToString("0.##");
                FillGaps(blocks, c, g, art.min.x, art.max.x, ref log);
                SetX(c.gameObject, art.min.x, art.max.x);
            }
        }

        // ② 웨이브 감염벽과 겹친 좁은 땅 조각
        foreach (WaveRoom w in Object.FindObjectsByType<WaveRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (Transform ch in w.transform)
            {
                Collider2D wc = ch.GetComponent<Collider2D>();
                if (wc == null) continue;
                Bounds wb = wc.bounds, art = ArtBounds(ch);
                foreach (BoxCollider2D c in blocks)
                {
                    if (c.isTrigger || c.name.StartsWith("[")) continue;
                    Bounds g = c.bounds;
                    if (g.size.x > 3f || g.max.y < wb.min.y + 0.1f || g.min.y > wb.max.y - 0.1f) continue;   // 세로로 겹치는 좁은 조각만
                    if (g.max.x < art.min.x - 0.05f || g.min.x > art.max.x + 0.05f) continue;
                    if (Mathf.Abs(g.min.x - art.min.x) < 0.02f && Mathf.Abs(g.max.x - art.max.x) < 0.02f) { log += "\n  " + ch.name + " 옆 조각: 이미 일자"; continue; }
                    log += "\n  " + ch.name + " 겹친 조각 x " + g.min.x.ToString("0.##") + "~" + g.max.x.ToString("0.##") + " → " + art.min.x.ToString("0.##") + "~" + art.max.x.ToString("0.##");
                    SetX(c.gameObject, art.min.x, art.max.x);
                }
            }

        // ③ 보스방 카메라 구역
        BossRoomController rc = Object.FindFirstObjectByType<BossRoomController>(FindObjectsInactive.Include);
        CameraZoneClamp zone = Camera.main != null ? Camera.main.GetComponent<CameraZoneClamp>() : null;
        if (rc != null && rc.entranceDoor != null && rc.exitDoor != null && zone != null)
        {
            Bounds a = ArtBounds(rc.entranceDoor), e = ArtBounds(rc.exitDoor);
            List<CameraZoneClamp.Zone> zones = new List<CameraZoneClamp.Zone>(zone.zones ?? new CameraZoneClamp.Zone[0]);
            CameraZoneClamp.Zone z = zones.Find(x => x.name == "보스방");
            if (z == null) { z = new CameraZoneClamp.Zone { name = "보스방" }; zones.Add(z); }
            Undo.RecordObject(zone, "보스방 카메라");
            z.playerArea = Rect.MinMaxRect(a.max.x, -1f, e.min.x, 12f);   // 두 감염벽 사이 (출구로 걸어 나가면 구역에서 벗어나 카메라가 따라감)
            z.clampLeft = true; z.minViewX = a.min.x;                      // 화면 왼쪽 끝 = 입구 감염벽 바깥 끝
            z.clampRight = true; z.maxViewX = e.max.x;                     // 화면 오른쪽 끝 = 출구 감염벽 바깥 끝
            zone.zones = zones.ToArray();
            log += "\n  보스방 카메라: 플레이어 x " + a.max.x.ToString("0.##") + "~" + e.min.x.ToString("0.##") + " 안에서는 화면이 x " + a.min.x.ToString("0.##") + "~" + e.max.x.ToString("0.##") + " 밖을 안 보여 줌";
        }
        else log += "\n  !! 보스방 카메라 구역을 못 넣음 (보스방 장치·문·CameraZoneClamp 확인)";

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 감염벽·벽 일자 맞추기:" + log);
        Physics2D.SyncTransforms();
        EditorApplication.ExecuteMenuItem("Tools/새맵/9. 땅 그림 입히기 (다시 누르면 새로 만듦)");
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");
        Debug.Log("[새맵] 감염벽·벽 일자: 땅 그림 다시 만듦. Ctrl+S로 저장해 주세요.");
    }

    // 기둥이 [a0,a1] → [b0,b1]로 바뀔 때 옆에 틈이 생기면, 기둥에 붙어 있던 옆 땅을 늘려 메움
    static void FillGaps(List<BoxCollider2D> blocks, BoxCollider2D column, Bounds old, float b0, float b1, ref string log)
    {
        foreach (BoxCollider2D c in blocks)
        {
            if (c == column || c.isTrigger) continue;
            Bounds g = c.bounds;
            if (g.max.y <= old.min.y + 0.05f || g.min.y >= old.max.y - 0.05f) continue;   // 세로로 겹쳐야
            if (b0 > old.min.x + 0.01f && Mathf.Abs(g.max.x - old.min.x) < 0.05f)
            { log += "\n    왼쪽 땅 " + c.name + " 오른쪽 끝 " + g.max.x.ToString("0.##") + " → " + b0.ToString("0.##"); SetX(c.gameObject, g.min.x, b0); }
            if (b1 < old.max.x - 0.01f && Mathf.Abs(g.min.x - old.max.x) < 0.05f)
            { log += "\n    오른쪽 땅 " + c.name + " 왼쪽 끝 " + g.min.x.ToString("0.##") + " → " + b1.ToString("0.##"); SetX(c.gameObject, b1, g.max.x); }
        }
    }

    static void SetX(GameObject go, float x0, float x1)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Bounds b = col.bounds;
        Vector3 s = go.transform.lossyScale;
        Undo.RecordObject(go.transform, "벽 일자");
        go.transform.position = new Vector3((x0 + x1) * 0.5f, b.center.y, go.transform.position.z);
        Vector2 size = new Vector2((x1 - x0) / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y));
        Undo.RecordObject(col, "벽 일자"); col.size = size; col.offset = Vector2.zero;
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, "벽 일자"); sr.size = size; }
    }
    // 시험용: 문마다 충돌 범위·그림 범위·위아래 붙은 땅 블록 적기
    [MenuItem("Tools/새맵/테스트 이동/감염벽·문 자리 적기 (시험)")]
    static void Dump()
    {
        Physics2D.SyncTransforms();
        Transform ground = GameObject.Find("새맵_회색상자")?.transform.Find("땅");
        string s = "[문 자리]\n";
        foreach (Component d in Doors())
        {
            Bounds col = ColBounds(d), art = ArtBounds(d);
            s += "  " + d.GetType().Name + " " + d.name + (d.gameObject.activeInHierarchy ? "" : " (꺼짐)") + "\n    충돌 " + B(col) + "\n    그림 " + B(art) + "\n";
            if (d is WaveRoom)
                foreach (Transform ch in d.transform)
                {
                    Collider2D cc = ch.GetComponent<Collider2D>();
                    s += "    자식 " + ch.name + (cc != null ? " 충돌 " + B(cc.bounds) + (cc.isTrigger ? " 트리거" : "") : "") + " 그림 " + B(ArtBounds(ch)) + "\n";
                }
            if (ground == null) continue;
            foreach (BoxCollider2D c in ground.GetComponentsInChildren<BoxCollider2D>(true))
            {
                Bounds g = c.bounds;
                bool overlapX = g.max.x > art.min.x - 0.05f && g.min.x < art.max.x + 0.05f;
                bool above = Mathf.Abs(g.min.y - col.max.y) < 0.6f, below = Mathf.Abs(g.max.y - col.min.y) < 0.6f;
                bool side = g.max.y > col.min.y + 0.1f && g.min.y < col.max.y - 0.1f && (Mathf.Abs(g.max.x - col.min.x) < 0.7f || Mathf.Abs(g.min.x - col.max.x) < 0.7f);
                if (overlapX && (above || below)) s += "    " + (above ? "위" : "아래") + " 땅 " + c.name + " " + B(g) + "\n";
                else if (side) s += "    옆 땅 " + c.name + " " + B(g) + "\n";
            }
        }
        Debug.Log(s);
    }

    // 시험용: 먼 배경(원경_배경) 그림 조각 범위 + 카메라 범위 → 이음새 자리 찾기
    [MenuItem("Tools/새맵/테스트 이동/원경 조각 범위 적기 (시험)")]
    static void DumpBackground()
    {
        string s = "[원경 조각] 카메라 x " + (Camera.main != null ? Camera.main.transform.position.x.ToString("0.##") : "-") + "\n";
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            Transform t = r.transform; bool bg = false;
            for (Transform p = t; p != null; p = p.parent) if (p.name == "원경_배경") { bg = true; break; }
            if (!bg || !r.enabled) continue;
            s += "  " + t.name + " " + (r.sprite != null ? r.sprite.name : "-") + " x " + r.bounds.min.x.ToString("0.##") + "~" + r.bounds.max.x.ToString("0.##") + " y " + r.bounds.min.y.ToString("0.##") + "~" + r.bounds.max.y.ToString("0.##") + " 순서 " + r.sortingOrder + "\n";
        }
        Debug.Log(s);
    }

    public static IEnumerable<Component> Doors()
    {
        foreach (BossRoomDoor d in Object.FindObjectsByType<BossRoomDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) yield return d;
        foreach (InfectedDoor d in Object.FindObjectsByType<InfectedDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) yield return d;
        foreach (WaveRoom w in Object.FindObjectsByType<WaveRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None)) yield return w;
    }

    public static Bounds ColBounds(Component d)
    {
        bool any = false; Bounds b = new Bounds(d.transform.position, Vector3.zero);
        foreach (Collider2D c in d.GetComponentsInChildren<Collider2D>(true))
        {
            if (c.isTrigger) continue;
            if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
        }
        return b;
    }

    public static Bounds ArtBounds(Component d)
    {
        bool any = false; Bounds b = new Bounds(d.transform.position, Vector3.zero);
        foreach (SpriteRenderer r in d.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.sprite == null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static string B(Bounds b) { return "x " + b.min.x.ToString("0.##") + "~" + b.max.x.ToString("0.##") + " y " + b.min.y.ToString("0.##") + "~" + b.max.y.ToString("0.##"); }
}
