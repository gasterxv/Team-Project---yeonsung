using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-30 사용자: 보스방 가로 약 1.8배, 세로 0.8배 + 보스를 보스방 안으로 (팀원 커밋 efc2312에서 보스가 x 226.66, 출구 통로 끝으로 옮겨져 있었음)
// 메뉴: Tools > 새맵 > 28. 보스방 넓히기 (가로 1.8배·세로 0.8배) — 여러 번 눌러도 같은 결과
//   보스방 안쪽 x 178.3~199 → 178.3~214.9, 천장 13.5 → 10.8
//   오른쪽 벽(출구 문 위) 199~201 → 214.9~215.9 (출구 감염벽 그림 폭과 같게), 출구 문은 그 가운데
//   보스방 장치(들어오면 문 닫힘)·돌진 바닥 2개는 같은 비율로 넓힘, 보스는 x 190 바닥 (들어오면 보이게)
//   그다음 메뉴 23(출구 통로·게임 클리어·카메라, 땅 그림 다시)을 이어서 누름
public static class NewMapBossRoomResize
{
    const float Left = 178.3f, OldRight = 199f, Ceiling = 10.8f;
    const float Scale = (NewMapGameClear.RoomRight - Left) / (OldRight - Left);   // 약 1.8

    [MenuItem("Tools/새맵/28. 보스방 넓히기 (가로 1.8배·세로 0.8배)")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        Transform ground = root != null ? root.transform.Find("땅") : null;
        Transform room = root != null ? root.transform.Find("보스방") : null;
        if (ground == null || room == null) { Debug.LogWarning("[새맵] 새맵_회색상자/땅·보스방이 없어요."); return; }
        float R = NewMapGameClear.RoomRight, W = NewMapGameClear.WallRight;
        string log = "";
        Undo.SetCurrentGroupName("보스방 넓히기");
        int undo = Undo.GetCurrentGroup();
        Physics2D.SyncTransforms();

        // 천장: x 178.3~R, 아랫면 10.8
        GameObject ceil = Find(ground, b => Mathf.Abs(b.min.x - Left) < 0.1f && b.max.y > 40f && b.min.y > 9f && b.min.y < 14f);
        if (ceil != null) { SetBox(ceil, Left, R, Ceiling, 46f); log += "\n  천장 x " + Left + "~" + R + ", 높이 13.5 → " + Ceiling; } else log += "\n  !! 보스방 천장을 못 찾음";

        // 오른쪽 벽 (출구 문 위)
        GameObject wall = NewMapGameClear.BossRoomWall(root);
        if (wall != null)
        {
            if (wall.name != "[보스방] 오른쪽 벽") { Undo.RecordObject(wall, "이름"); wall.name = "[보스방] 오른쪽 벽"; }
            SetBox(wall, R, W, 4f, 46f);
            log += "\n  오른쪽 벽 x " + R + "~" + W;
        }
        else log += "\n  !! 보스방 오른쪽 벽을 못 찾음";

        // 출구 문
        BossRoomController rc = room.GetComponentInChildren<BossRoomController>(true);
        if (rc != null && rc.exitDoor != null)
        {
            Collider2D dc = rc.exitDoor.GetComponentInChildren<Collider2D>(true);
            if (dc != null)
            {
                Undo.RecordObject(rc.exitDoor.transform, "출구 문");
                // 오른쪽 벽(감염벽 그림 폭) 가운데에 둠
                rc.exitDoor.transform.position += new Vector3((R + W) * 0.5f - dc.bounds.center.x, 0f, 0f);
                log += "\n  출구 문 → 오른쪽 벽 가운데 x " + ((R + W) * 0.5f).ToString("0.##");
            }
        }

        // 보스방 장치 (들어오면 문 닫힘): 방 안쪽 x 180 ~ R-1, y 0 ~ 천장-0.4
        if (rc != null)
        {
            BoxCollider2D trig = rc.GetComponent<BoxCollider2D>();
            Undo.RecordObject(rc.transform, "보스방 장치");
            rc.transform.position = new Vector3((180f + R - 1f) * 0.5f, (Ceiling - 0.4f) * 0.5f, rc.transform.position.z);
            if (trig != null) { Undo.RecordObject(trig, "보스방 장치"); trig.offset = Vector2.zero; trig.size = new Vector2(R - 1f - 180f, Ceiling - 0.4f); }
            log += "\n  보스방 장치(들어오면 문 닫힘) x 180~" + (R - 1f);
        }

        // 돌진 바닥 2개: 같은 비율로
        foreach (var d in new[] { ("돌진 바닥 (왼쪽)", 178.8f, 185.5f), ("돌진 바닥 (오른쪽)", 191.5f, 198.5f) })
        {
            Transform t = room.Find(d.Item1);
            if (t == null) continue;
            float x0 = Left + (d.Item2 - Left) * Scale, x1 = Left + (d.Item3 - Left) * Scale;
            SetBox(t.gameObject, x0, x1, 0f, 0.6f);
            log += "\n  " + d.Item1 + " x " + x0.ToString("0.#") + "~" + x1.ToString("0.#");
        }

        // 보스: 방 가운데 바닥 위
        if (rc != null && rc.bossRoot != null)
        {
            Transform boss = rc.bossRoot.transform;
            float cx = 190f;   // 11-30 사용자: 들어왔을 때 화면에 보이게 (방 왼쪽 1/3쯤)
            Undo.RecordObject(boss, "보스 자리");
            boss.position = new Vector3(cx, 3f, boss.position.z);
            Physics2D.SyncTransforms();
            Collider2D bc = null;
            foreach (Collider2D c in boss.GetComponents<Collider2D>()) if (!c.isTrigger) { bc = c; break; }
            if (bc != null) boss.position += new Vector3(0f, 0.02f - bc.bounds.min.y, 0f);
            log += "\n  보스 → x " + cx.ToString("0.#") + " (들어오면 화면에 보이는 자리, 바닥 위)";
        }

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 보스방 넓히기:" + log);
        // 출구 통로·게임 클리어 영역·카메라 범위 + 땅 그림·오브젝트 그림 다시
        EditorApplication.ExecuteMenuItem("Tools/새맵/23. 보스방 출구: 걸어 나가며 게임 클리어");
    }

    static GameObject Find(Transform group, System.Func<Bounds, bool> match)
    {
        foreach (BoxCollider2D c in group.GetComponentsInChildren<BoxCollider2D>(true))
            if (!c.isTrigger && !c.name.StartsWith("[") && match(c.bounds)) return c.gameObject;
        return null;
    }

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
}
