using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 12-07 사용자: X 백혈구 벽(그림 폭 1.6, 보이는 폭 약 1.2~1.3)과 그 위에 매달린 가는 땅 벽(0.4~0.6)의 폭이 안 맞아 보임
// → 백혈구 바로 위 좁은 땅 벽을 가로 WallWidth로 넓힘 (백혈구 가운데 기준). 백혈구 그림은 그대로
//   (노란 문 위 기둥을 감염벽 폭에 맞춘 것(메뉴 31)과 같은 방식). 옆에 붙은 땅이 있으면 틈이 안 생기게 늘려 메움
// 메뉴: Tools > 새맵 > 32. 백혈구 벽·위 벽 폭 맞추기 — 여러 번 눌러도 같은 결과
//   넓힌 자리에 다른 물체(발판 등)가 겹치면 Console에 '!! 겹침'으로 알려 줌
public static class NewMapWhiteCellWallAlign
{
    const float WallWidth = 1.2f;

    [MenuItem("Tools/새맵/32. 백혈구 벽·위 벽 폭 맞추기")]
    static void Apply() { Run(false); }

    [MenuItem("Tools/새맵/테스트 이동/백혈구 위 벽 넓히면 겹치는지 보기 (시험)")]
    static void Check() { Run(true); }

    static void Run(bool dryRun)
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        Transform ground = root != null ? root.transform.Find("땅") : null;
        if (ground == null) { Debug.LogWarning("[새맵] 새맵_회색상자/땅이 없어요."); return; }
        Physics2D.SyncTransforms();
        if (!dryRun) Undo.SetCurrentGroupName("백혈구 위 벽 폭");
        int undo = Undo.GetCurrentGroup();
        string log = "";
        List<BoxCollider2D> blocks = new List<BoxCollider2D>(ground.GetComponentsInChildren<BoxCollider2D>(true));

        foreach (WhiteCellWall w in root.GetComponentsInChildren<WhiteCellWall>(true))
        {
            BoxCollider2D wc = w.GetComponent<BoxCollider2D>();
            if (wc == null) continue;
            Bounds wb = wc.bounds;
            float x0 = wb.center.x - WallWidth * 0.5f, x1 = wb.center.x + WallWidth * 0.5f;
            foreach (BoxCollider2D c in blocks)
            {
                if (c.isTrigger || !c.gameObject.activeInHierarchy) continue;
                Bounds g = c.bounds;
                if (Mathf.Abs(g.min.y - wb.max.y) > 0.15f || g.size.x > 3f) continue;   // 백혈구 바로 위에 붙은 좁은 벽만
                if (g.max.x < wb.min.x || g.min.x > wb.max.x) continue;
                string head = "\n  " + w.name + " 위 벽 x " + g.min.x.ToString("0.##") + "~" + g.max.x.ToString("0.##") + " (y " + g.min.y.ToString("0.##") + "~" + g.max.y.ToString("0.##") + ")";
                // 위 벽 꼭대기가 더 큰 땅에 붙어 있고 그 땅의 옆면이 넓힐 범위 안에 있으면 (예: 숨은 방 x 30 — 벽 가운데가 큰 벽 면과 같은 자리)
                // 양쪽으로 넓히면 한쪽이 큰 벽 밖으로 튀어나와 작은 턱이 생김 → 벽·백혈구를 같이 옮겨 그 옆면과 일자로
                float shift = 0f;
                foreach (BoxCollider2D t in blocks)
                {
                    if (t == c || t.isTrigger || !t.gameObject.activeInHierarchy) continue;
                    Bounds tb = t.bounds;
                    if (Mathf.Abs(tb.min.y - g.max.y) > 0.15f || tb.max.x < g.min.x || tb.min.x > g.max.x) continue;
                    if (tb.min.x > x0 + 0.01f && tb.min.x < x1 - 0.01f) shift = tb.min.x - x0;        // 큰 땅이 오른쪽에 → 왼쪽 면에 맞춤
                    else if (tb.max.x > x0 + 0.01f && tb.max.x < x1 - 0.01f) shift = tb.max.x - x1;   // 큰 땅이 왼쪽에 → 오른쪽 면에 맞춤
                }
                if (Mathf.Abs(shift) > 0.001f)
                {
                    x0 += shift; x1 += shift;
                    log += "\n  " + w.name + ": 위 큰 땅 옆면과 일자가 되게 벽·백혈구를 " + shift.ToString("+0.##;-0.##") + " 옮김";
                    Bounds moved = new Bounds(wb.center + new Vector3(shift, 0f, 0f), wb.size);
                    log += Overlaps(root.transform, c, w, new Rect(moved.min.x, moved.min.y, moved.size.x, moved.size.y), wb);
                    if (!dryRun)
                    {
                        Undo.RecordObject(w.transform, "백혈구 위 벽 폭");
                        w.transform.position += new Vector3(shift, 0f, 0f);
                    }
                }
                if (Mathf.Abs(g.min.x - x0) < 0.02f && Mathf.Abs(g.max.x - x1) < 0.02f) { log += head + ": 이미 맞음"; continue; }
                log += head + " → " + x0.ToString("0.##") + "~" + x1.ToString("0.##");
                log += Overlaps(root.transform, c, w, new Rect(x0, g.min.y, x1 - x0, g.size.y), g);
                if (dryRun) continue;
                SetX(c.gameObject, x0, x1);   // 옆에 붙은 땅과 겹쳐도 괜찮음 (땅 그림·충돌은 겹친 땅을 하나로 봄)
            }
        }

        if (dryRun) { Debug.Log("[새맵] (시험, 안 바꿈) 백혈구 위 벽 폭:" + log); return; }
        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 백혈구 위 벽 폭 맞추기:" + log);
        Physics2D.SyncTransforms();
        EditorApplication.ExecuteMenuItem("Tools/새맵/9. 땅 그림 입히기 (다시 누르면 새로 만듦)");
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");
        Debug.Log("[새맵] 백혈구 위 벽: 땅 그림 다시 만듦. Ctrl+S로 저장해 주세요.");
    }

    // 넓힐 자리(새로 덮는 부분)에 다른 충돌 물체가 있는지 (붙어 있던 땅·그 백혈구는 빼고)
    static string Overlaps(Transform root, BoxCollider2D wall, WhiteCellWall wbc, Rect area, Bounds old)
    {
        string s = "";
        foreach (Collider2D o in root.GetComponentsInChildren<Collider2D>(true))
        {
            if (o == wall || o.gameObject == wbc.gameObject || !o.gameObject.activeInHierarchy) continue;
            Bounds b = o.bounds;
            // 새로 덮는 부분 = area에서 원래 벽(old)을 뺀 양옆
            bool hitL = b.max.x > area.xMin + 0.01f && b.min.x < old.min.x - 0.01f;
            bool hitR = b.min.x < area.xMax - 0.01f && b.max.x > old.max.x + 0.01f;
            bool hitY = b.max.y > area.yMin + 0.01f && b.min.y < area.yMax - 0.01f;
            if (!hitY || !(hitL || hitR)) continue;
            if (o.transform.IsChildOf(root.Find("땅"))) continue;   // 땅끼리 겹치는 건 괜찮음
            s += "\n    !! 겹침: " + o.name + " (" + (o.transform.parent ? o.transform.parent.name : "-") + ") x " + b.min.x.ToString("0.##") + "~" + b.max.x.ToString("0.##") + " y " + b.min.y.ToString("0.##") + "~" + b.max.y.ToString("0.##") + (o.isTrigger ? " 트리거" : "");
        }
        return s;
    }

    static void SetX(GameObject go, float x0, float x1)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Bounds b = col.bounds;
        Vector3 s = go.transform.lossyScale;
        Undo.RecordObject(go.transform, "백혈구 위 벽 폭");
        go.transform.position = new Vector3((x0 + x1) * 0.5f, b.center.y, go.transform.position.z);
        Vector2 size = new Vector2((x1 - x0) / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y));
        Undo.RecordObject(col, "백혈구 위 벽 폭"); col.size = size; col.offset = Vector2.zero;
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, "백혈구 위 벽 폭"); sr.size = size; }
    }
}
