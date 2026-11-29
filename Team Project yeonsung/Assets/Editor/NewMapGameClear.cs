using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-29: 보스방 출구 → 게임 클리어. 여러 번 눌러도 같은 결과.
// ① 출구 문 그림을 끔 (문 자체는 안 보이는 벽으로 남음: 보스전 중엔 막고, 보스를 잡으면 열림)
// ② 출구 영역(x 196~201, y 0~4)에 ExitWalkOut: 문이 열린 뒤 들어서면 저절로 오른쪽으로 걸어 나가며 화면이 하얗게 → 팀원 GameClearTrigger로 결과 화면
//    (팀원 GameClearTrigger의 '닿으면 바로 클리어'·F9 시험 키는 끔)
// ③ 출구 밖(x 201~214) 안 보이는 바닥: 걸어 나가는 동안 떨어지지 않게
// ④ 카메라: 화면 오른쪽 끝이 보스방 오른쪽 벽(x 199)을 넘지 않게
public static class NewMapGameClear
{
    const string Name = "게임 클리어 (출구 끝에 닿으면 결과 화면)";
    const float RoomRightWall = 199f;

    [MenuItem("Tools/새맵/23. 보스방 출구: 걸어 나가며 게임 클리어")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        Transform room = root != null ? root.transform.Find("보스방") : null;
        if (room == null) { Debug.LogWarning("[새맵] 새맵_회색상자/보스방이 없어요. 메뉴 18을 먼저 눌러 주세요."); return; }
        string log = "";

        // ① 출구 문 그림 끄기
        BossRoomController rc = room.GetComponentInChildren<BossRoomController>(true);
        BossRoomDoor exit = rc != null ? rc.exitDoor : null;
        if (exit != null)
        {
            int n = 0;
            foreach (SpriteRenderer r in exit.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.gameObject == exit.gameObject) { Undo.RecordObject(r, "출구 문 그림 끔"); r.sprite = null; n++; continue; }
                if (r.gameObject.activeSelf) { Undo.RecordObject(r.gameObject, "출구 문 그림 끔"); r.gameObject.SetActive(false); n++; }
            }
            log += "\n  출구 문 그림 끔 " + n + "개 (안 보이는 벽으로 남음)";
        }
        else log += "\n  !! 출구 문을 못 찾음";

        // ② 출구 영역
        Transform t = room.Find(Name);
        GameObject g;
        if (t != null) g = t.gameObject;
        else
        {
            g = new GameObject(Name);
            Undo.RegisterCreatedObjectUndo(g, "게임 클리어");
            g.transform.SetParent(room, false);
        }
        Undo.RecordObject(g.transform, "게임 클리어 위치");
        g.transform.position = new Vector3(198.5f, 2f, 0f);

        // (?? 대신 if: 에디터에서 없는 컴포넌트가 '가짜 null'로 와서 ?? 가 안 먹힘)
        BoxCollider2D box = g.GetComponent<BoxCollider2D>();
        if (box == null) box = Undo.AddComponent<BoxCollider2D>(g);
        Undo.RecordObject(box, "게임 클리어 영역");
        box.isTrigger = true;
        box.size = new Vector2(5f, 4f);   // x 196~201, y 0~4 (화면 오른쪽 끝 199.3보다 3칸 앞에서 시작 → 걸어 나가는 모습이 보임)

        GameClearTrigger clear = g.GetComponent<GameClearTrigger>();
        if (clear == null) clear = Undo.AddComponent<GameClearTrigger>(g);
        Undo.RecordObject(clear, "게임 클리어 설정");
        clear.clearOnPlayerTouch = false;   // 걸어 나가기(ExitWalkOut)가 다 밝아진 뒤 Clear()를 부름
        clear.useTestKey = false;

        ExitWalkOut walk = g.GetComponent<ExitWalkOut>();
        if (walk == null) walk = Undo.AddComponent<ExitWalkOut>(g);
        Undo.RecordObject(walk, "걸어 나가기");
        walk.exitDoor = exit;
        log += "\n  출구 영역 x 196~201: 보스를 잡은 뒤 들어서면 저절로 걸어 나가며 하얗게 → 결과 화면";

        // ③ 출구 밖 안 보이는 바닥 (땅 블록과 같은 레이어·태그)
        Transform ft = g.transform.Find("출구 밖 바닥 (안 보임)");
        GameObject floor;
        if (ft != null) floor = ft.gameObject;
        else
        {
            floor = new GameObject("출구 밖 바닥 (안 보임)");
            Undo.RegisterCreatedObjectUndo(floor, "출구 밖 바닥");
            floor.transform.SetParent(g.transform, false);
        }
        Undo.RecordObject(floor.transform, "출구 밖 바닥");
        floor.transform.position = new Vector3(207.5f, -0.5f, 0f);
        BoxCollider2D fb = floor.GetComponent<BoxCollider2D>();
        if (fb == null) fb = Undo.AddComponent<BoxCollider2D>(floor);
        Undo.RecordObject(fb, "출구 밖 바닥");
        fb.isTrigger = false;
        fb.size = new Vector2(13f, 1f);   // x 201~214, 윗면 y 0
        GameObject sample = GroundAt(root, 200f, -0.5f);
        if (sample != null)
        {
            Undo.RecordObject(floor, "출구 밖 바닥");
            floor.layer = sample.layer;
            floor.tag = sample.tag;
        }
        log += "\n  출구 밖 안 보이는 바닥 x 201~214" + (sample != null ? " (레이어 " + LayerMask.LayerToName(sample.layer) + ", 태그 " + sample.tag + ")" : " — 땅 블록을 못 찾아 기본 레이어");

        // ④ 카메라 오른쪽 끝
        Camera cam = Camera.main;
        CameraAirClamp clamp = cam != null ? cam.GetComponent<CameraAirClamp>() : null;
        if (clamp != null)
        {
            Undo.RecordObject(clamp, "카메라 오른쪽 끝");
            clamp.rightEdge = RoomRightWall + 0.3f;
            log += "\n  카메라: 화면 오른쪽 끝 x " + clamp.rightEdge + " (보스방 오른쪽 벽)";
        }
        else log += "\n  !! 카메라(CameraAirClamp)를 못 찾음";

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 보스방 출구:" + log + "\nCtrl+S로 저장해 주세요.");
    }

    // 시험용 (Play 중): 보스에게 큰 피해를 줘서 바로 처치 → 진짜 죽음 처리·출구 열림을 거침
    [MenuItem("Tools/새맵/테스트 이동/보스 바로 처치 (시험)")]
    static void KillBoss()
    {
        int n = 0;
        foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None)) { b.TakeDamage(99999); n++; }   // 파일 이름은 ThrombusBoss.cs
        Debug.Log("[새맵 테스트] 보스 " + n + "마리에 큰 피해");
    }

    [MenuItem("Tools/새맵/테스트 이동/보스 바로 처치 (시험)", true)]
    static bool OnlyInPlay() { return EditorApplication.isPlaying; }

    static GameObject GroundAt(GameObject root, float x, float y)
    {
        Transform ground = root.transform.Find("땅");
        if (ground == null) return null;
        foreach (BoxCollider2D c in ground.GetComponentsInChildren<BoxCollider2D>(true))
            if (!c.isTrigger && c.bounds.Contains(new Vector3(x, y, c.bounds.center.z))) return c.gameObject;
        return null;
    }
}
