using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-30 사용자 그림대로 '이단 점프 방 + 혈류 점프맵'(x 112~156.3, 바닥 대부분 혈류) 다시 만들기 — 더 어렵게 (타이밍 건너기 + 연속 튕김)
// 메뉴: Tools > 새맵 > 26. 혈류 점프맵 다시 (사용자 그림). 여러 번 눌러도 같은 결과. 메뉴 25(지그재그 발판)는 이걸로 대체 — 발판은 꺼 둠
//
// 모양 (왼쪽 → 오른쪽):
//   항체 방 x 112~118 (발판 없음, 바닥에 튕김 항체 하나) | 낮은 벽 = 기둥 x 118~119.5, 높이 16 → 10
//   혈류 x 119.5~156.3 (오른쪽 끝까지 넓힘) 위에: 튕김 항체 1 (123.3, 3.7) · 천장에서 내려온 벽 x 128.2~129.6 (아래 끝 6.6)
//   · 그 밑 부서지는 발판 x 127.2~130.4 (윗면 2.4) · 높은 발판 x 135~138 (윗면 13) · 천장 벽 2 x 140.4~141.4 (아래 끝 15.6)
//   · 튕김 항체 2 (143.8, 2.7, 힘 16.5, 높은 벽 바로 왼쪽) · 높은 벽 x 144.6~146 (꼭대기 15.3)
//   · 위아래 혈소판 x 149.1~152.6 (윗면 2.5 ↔ 13, 4.5초 왕복) | 보스 앞 공간 바닥 x 156.3~
//
// 들어가기 (오른쪽에서): 혈소판이 내려왔을 때 올라타기 → 꼭대기에서 높은 벽 넘기 → 벽 왼쪽으로 미끄러져 튕김 항체 2 위
//   → 튕김 항체 2에 C + 왼쪽으로 (천장 벽 2 밑을 아슬아슬) → 높은 발판 → 벽 밑 부서지는 발판(빨리 지나가기)
//   → 튕김 항체 1에 C → 낮은 벽 넘어 항체 방
// 나오기: 방 안 튕김 항체에 C → 낮은 벽 넘기 → (튕김 항체 1에 연속 C 또는) 부서지는 발판 → 점프+대쉬로 튕김 항체 2
//   → C로 곧장 위 (높은 벽 옆을 아슬아슬) → 높은 벽 넘어 혈소판 → 오른쪽 출구
// (일반 점프 최고 약 3.7칸·달리며 약 11칸, 대쉬 3칸, C는 바로 아래로 떨어짐, 튕김 힘 13 → 약 8.6칸 위)
public static class NewMapBloodJumpRework
{
    static readonly List<string> log = new List<string>();

    [MenuItem("Tools/새맵/26. 혈류 점프맵 다시 (사용자 그림, 더 어렵게)")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        if (root == null) { Debug.LogWarning("[새맵] 새맵_회색상자가 없어요."); return; }
        Transform ground = root.transform.Find("땅");
        Transform plats = root.transform.Find("발판");
        log.Clear();
        Undo.SetCurrentGroupName("혈류 점프맵 다시");
        int undo = Undo.GetCurrentGroup();
        Physics2D.SyncTransforms();

        // ---- 땅 ----
        GameObject pillar = BlockAt(ground, 118.75f, 5f);
        if (pillar != null) { SetBox(pillar, 118f, 119.5f, 0f, 10f); log.Add("기둥 → 낮은 벽 (꼭대기 16 → 10)"); } else log.Add("!! 기둥(x 118~119.5)을 못 찾음");
        GameObject rightFloor = BlockAt(ground, 157f, -1f);
        if (rightFloor != null) { SetBox(rightFloor, 156.3f, 163f, -2.5f, 0f); log.Add("오른쪽 바닥 x 152 → 156.3 (그 사이는 혈류)"); } else log.Add("!! 오른쪽 바닥을 못 찾음");
        if (pillar != null)
        {
            Block(pillar, "[혈류맵] 천장에서 내려온 벽", 128.2f, 129.6f, 6.6f, 20f);
            Block(pillar, "[혈류맵] 높은 벽", 144.6f, 146f, -2.5f, 15.3f);   // 16이면 점프+대쉬로도 모서리에 걸림 (Play로 확인) → 15.3
            // 11-30 사용자: 높은 발판 오른쪽에 천장에서 내려온 벽 하나 더 (사용자 표시 자리) — 얇게(1칸), 아래 끝 15.6으로 짧게
            // → 높은 발판에서 높은 벽으로 바로 점프하면 머리가 걸림. 튕김 항체 2를 써야 함 (곧장 위 = 높은 벽 넘어 혈소판, 왼쪽으로 = 이 벽 밑을 아슬아슬 지나 높은 발판)
            Block(pillar, "[혈류맵] 천장에서 내려온 벽 2", 140.4f, 141.4f, 15.6f, 20f);
            log.Add("새 땅: 천장에서 내려온 벽 x 128.2~129.6 (아래 끝 6.6), 높은 벽 x 144.6~146 (꼭대기 15.3), 천장 벽 2 x 140.4~141.4 (아래 끝 15.6)");
        }

        // ---- 혈류를 오른쪽 끝까지 ----
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "혈류_중후반") continue;
            SetBox(t.gameObject, 119.5f, 156.3f, -2.5f, -1f);
            log.Add("혈류 x 119.5~152 → 156.3");
        }

        // ---- 발판 ----
        if (plats != null)
        {
            // 지그재그 발판(메뉴 25)·예전 발판은 꺼 둠
            foreach (Transform t in plats)
                if (t.name.StartsWith("발판 (이단 점프 방")) Off(t.gameObject);
            Transform tmpl = plats.Find("발판 (이단 점프 방 위)");
            if (tmpl != null)
            {
                GameObject high = Clone(tmpl.gameObject, plats, "발판 (혈류맵 높은 발판)");
                // (천장 벽 2가 생겨서 여기서 높은 벽으로 바로는 못 감 — 튕김 항체 2에서 왼쪽으로 올라오는 곳)
                PlaceTop(high, 135f, 138f, 13f);
                log.Add("높은 발판 x 135~138 윗면 13");
            }
        }
        // 부서지는 발판: 하나는 벽 밑으로, 하나는 끔
        BreakablePlatform under = Named<BreakablePlatform>(root, "부서지는 발판 (혈류맵 벽 밑)") ?? NearestBreakable(root, 135f, 4.2f);
        if (under != null)
        {
            Rename(under.gameObject, "부서지는 발판 (혈류맵 벽 밑)");
            PlaceTop(under.gameObject, 127.2f, 130.4f, 2.4f);
            log.Add("부서지는 발판 → 벽 밑 x 127.2~130.4 윗면 2.4");
        }
        BreakablePlatform far = NearestBreakable(root, 150.9f, 4.2f, under);
        if (far != null && Mathf.Abs(far.GetComponent<Collider2D>().bounds.center.x - 150.9f) < 1f) { Off(far.gameObject); log.Add("부서지는 발판 (x 150) 끔"); }

        // 위아래 혈소판 (예전 혈소판을 옮김)
        MovingPlatform elev = Named<MovingPlatform>(root, "혈소판 (혈류맵 위아래)") ?? NearestMover(root, 130.5f, 2.6f);
        if (elev != null)
        {
            Rename(elev.gameObject, "혈소판 (혈류맵 위아래)");
            PlaceTop(elev.gameObject, 149.1f, 152.6f, 2.5f, keepWidth: true);
            Undo.RecordObject(elev, "혈소판 위아래");
            elev.moveOffset = new Vector2(0f, 10.5f);   // 윗면 2.5 ↔ 13
            elev.cycleTime = 4.5f;
            log.Add("혈소판 → 위아래 x ~150.9, 윗면 2.5 ↔ 13, 4.5초 왕복");
        }
        else log.Add("!! 혈소판(x 130)을 못 찾음");

        // ---- 튕김 항체 ----
        BounceAntibody o1 = Named<BounceAntibody>(root, "[C 튕김 항체 O1]", startsWith: true);
        if (o1 != null)
        {
            Box(o1.gameObject, 123.3f, 3.7f);
            Undo.RecordObject(o1, "튕김 항체"); o1.bounceSpeed = 13f;
            BounceAntibody b2 = Clone(o1.gameObject, o1.transform.parent, "[C 튕김 항체 혈류맵 2]").GetComponent<BounceAntibody>();
            // 높은 벽 바로 왼쪽 (벽을 타고 미끄러져 내려오면 그 위에 떨어짐). 힘 16.5 → 약 17까지: 높은 벽(15.3)을 넘음
            Box(b2.gameObject, 143.8f, 2.7f);
            Undo.RecordObject(b2, "튕김 항체"); b2.bounceSpeed = 16.5f;
            BounceAntibody b3 = Clone(o1.gameObject, o1.transform.parent, "[C 튕김 항체 항체 방]").GetComponent<BounceAntibody>();
            Box(b3.gameObject, 116f, 1.5f);
            Undo.RecordObject(b3, "튕김 항체"); b3.bounceSpeed = 13.5f;  // 바닥 근처에서 낮은 벽(10) 넘기
            log.Add("튕김 항체: 1 (123.3, 3.7) 힘 13 / 2 (143.8, 2.7) 힘 16.5 / 항체 방 (116, 1.5) 힘 13.5");
        }
        else log.Add("!! 튕김 항체 O1을 못 찾음");

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 혈류 점프맵 다시:\n  " + string.Join("\n  ", log));
        Physics2D.SyncTransforms();   // 옮긴 블록의 충돌 범위를 먼저 갱신해야 땅 그림이 새 자리로 그려짐
        EditorApplication.ExecuteMenuItem("Tools/새맵/9. 땅 그림 입히기 (다시 누르면 새로 만듦)");
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");
        EditorApplication.ExecuteMenuItem("Tools/새맵/24. 안내 팻말 세우기 (떠 있던 안내 글자 대신)");
        Debug.Log("[새맵] 혈류 점프맵: 땅·오브젝트 그림, 팻말 다시. Ctrl+S로 저장해 주세요.");
    }

    // 시험용 (Play 중): 위아래 혈소판을 꼭대기(윗면 13)에 멈춰 세움 → 꼭대기에서 높은 벽 넘기를 정확히 시험
    [MenuItem("Tools/새맵/테스트 이동/혈류맵 혈소판 꼭대기에 세우기 (시험)")]
    static void FreezeElevatorTop()
    {
        foreach (MovingPlatform m in Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None))
        {
            if (m.name != "혈소판 (혈류맵 위아래)") continue;
            m.enabled = false;
            Rigidbody2D rb = m.GetComponent<Rigidbody2D>();
            float top = 13f;
            Collider2D c = m.GetComponent<Collider2D>();
            float dy = c != null ? top - c.bounds.max.y : 0f;
            if (rb != null) rb.position += new Vector2(0f, dy); else m.transform.position += new Vector3(0f, dy, 0f);
            Debug.Log("[새맵 테스트] 혈류맵 혈소판을 꼭대기에 멈춤 (" + dy.ToString("0.##") + "칸 올림)");
        }
    }

    [MenuItem("Tools/새맵/테스트 이동/혈류맵 혈소판 꼭대기에 세우기 (시험)", true)]
    static bool OnlyInPlay() { return EditorApplication.isPlaying; }

    // 시험용 (Play 중): 점프 키를 누를 때마다 땅 판정·발판 움직임·실제로 떴는지 기록 (JumpProbe)
    [MenuItem("Tools/새맵/테스트 이동/점프 기록 켜기·끄기 (시험)")]
    static void ToggleJumpProbe()
    {
        JumpProbe p = Object.FindFirstObjectByType<JumpProbe>();
        if (p != null) { Object.Destroy(p.gameObject); Debug.Log("[점프 기록] 끔"); return; }
        new GameObject("점프 기록 (시험)").AddComponent<JumpProbe>();
        Debug.Log("[점프 기록] 켬");
    }

    [MenuItem("Tools/새맵/테스트 이동/점프 기록 켜기·끄기 (시험)", true)]
    static bool OnlyInPlay2() { return EditorApplication.isPlaying; }

    // 시험용 (Play 중): 튕김 항체 진단 기록 켜기 (닿음·튕김 이유를 Console에)
    [MenuItem("Tools/새맵/테스트 이동/튕김 항체 진단 켜기 (시험)")]
    static void BounceDiag()
    {
        var f = typeof(BounceAntibody).GetField("showDebugLog", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        int n = 0;
        foreach (BounceAntibody b in Object.FindObjectsByType<BounceAntibody>(FindObjectsSortMode.None)) { f?.SetValue(b, true); n++; }
        Debug.Log("[새맵 테스트] 튕김 항체 진단 켬 " + n + "개");
    }

    [MenuItem("Tools/새맵/테스트 이동/튕김 항체 진단 켜기 (시험)", true)]
    static bool OnlyInPlay3() { return EditorApplication.isPlaying; }

    // ---------------- 찾기 ----------------
    static GameObject BlockAt(Transform group, float x, float y)
    {
        if (group == null) return null;
        foreach (BoxCollider2D c in group.GetComponentsInChildren<BoxCollider2D>(true))
            if (!c.isTrigger && !c.name.StartsWith("[") && c.bounds.Contains(new Vector3(x, y, c.bounds.center.z))) return c.gameObject;
        return null;
    }

    static T Named<T>(GameObject root, string name, bool startsWith = false) where T : Component
    {
        foreach (T c in root.GetComponentsInChildren<T>(true))
            if (startsWith ? c.name.StartsWith(name) : c.name == name) return c;
        return null;
    }

    static BreakablePlatform NearestBreakable(GameObject root, float x, float y, BreakablePlatform except = null)
    {
        BreakablePlatform best = null; float bd = 2.5f;
        foreach (BreakablePlatform b in root.GetComponentsInChildren<BreakablePlatform>(true))
        {
            if (b == except || !b.gameObject.activeSelf) continue;
            float d = Vector2.Distance(b.transform.position, new Vector2(x, y));
            if (d < bd) { bd = d; best = b; }
        }
        return best;
    }

    static MovingPlatform NearestMover(GameObject root, float x, float y)
    {
        MovingPlatform best = null; float bd = 3f;
        foreach (MovingPlatform m in root.GetComponentsInChildren<MovingPlatform>(true))
        {
            float d = Vector2.Distance(m.transform.position, new Vector2(x, y));
            if (d < bd) { bd = d; best = m; }
        }
        return best;
    }

    // ---------------- 바꾸기 ----------------
    static void Off(GameObject g) { if (g.activeSelf) { Undo.RecordObject(g, "끔"); g.SetActive(false); } }
    static void Rename(GameObject g, string n) { if (g.name != n) { Undo.RecordObject(g, "이름"); g.name = n; } }

    static GameObject Clone(GameObject template, Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) { if (!t.gameObject.activeSelf) { Undo.RecordObject(t.gameObject, name); t.gameObject.SetActive(true); } return t.gameObject; }
        GameObject g = Object.Instantiate(template, parent);
        g.name = name;
        g.SetActive(true);
        Undo.RegisterCreatedObjectUndo(g, name);
        return g;
    }

    static void Block(GameObject template, string name, float x0, float x1, float y0, float y1)
    {
        GameObject g = Clone(template, template.transform.parent, name);
        SetBox(g, x0, x1, y0, y1);
    }

    // 충돌 상자 범위를 정확히 맞춤 (위치 = 가운데, 크기 = 범위). 그림이 Sliced/Tiled면 그림 크기도
    static void SetBox(GameObject go, float x0, float x1, float y0, float y1)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Vector3 s = go.transform.lossyScale;
        Undo.RecordObject(go.transform, "범위");
        go.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, go.transform.position.z);
        Vector2 size = new Vector2((x1 - x0) / Mathf.Abs(s.x), (y1 - y0) / Mathf.Abs(s.y));
        if (col != null) { Undo.RecordObject(col, "범위"); col.size = size; col.offset = Vector2.zero; }
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, "범위"); sr.size = size; }
    }

    // 발판: 윗면 높이 top, 가로 x0~x1 (두께는 그대로). keepWidth면 가로 크기도 그대로 두고 가운데만 맞춤
    static void PlaceTop(GameObject go, float x0, float x1, float top, bool keepWidth = false)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Vector3 s = go.transform.lossyScale;
        float h = col != null ? col.size.y * Mathf.Abs(s.y) : 0.6f;
        float offY = col != null ? col.offset.y * s.y : 0f;
        Undo.RecordObject(go.transform, "발판");
        go.transform.position = new Vector3((x0 + x1) * 0.5f - (col != null ? col.offset.x * s.x : 0f), top - h * 0.5f - offY, go.transform.position.z);
        if (keepWidth || col == null) return;
        Undo.RecordObject(col, "발판");
        col.size = new Vector2((x1 - x0) / Mathf.Abs(s.x), col.size.y);
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, "발판"); sr.size = new Vector2((x1 - x0) / Mathf.Abs(s.x), sr.size.y); }
    }

    // 튕김 항체 같은 작은 상자: 가운데만 옮김
    static void Box(GameObject go, float cx, float cy)
    {
        Collider2D col = go.GetComponent<Collider2D>();
        Vector3 off = col != null ? col.bounds.center - go.transform.position : Vector3.zero;
        Undo.RecordObject(go.transform, "옮김");
        go.transform.position = new Vector3(cx - off.x, cy - off.y, go.transform.position.z);
    }
}
