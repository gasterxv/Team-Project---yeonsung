using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-29: 보스방 출구 문을 지나 맨 끝 칸(x 199~201, y 0~4)에 닿으면 게임 클리어 → 팀원이 만든 결과 화면(ResultScene)으로.
// 팀원 GameClearTrigger를 그대로 씀 (닿으면 클리어 켬, 시험용 F9 키는 끔). 여러 번 눌러도 하나만 둠.
public static class NewMapGameClear
{
    const string Name = "게임 클리어 (출구 끝에 닿으면 결과 화면)";

    [MenuItem("Tools/새맵/23. 보스방 출구에 게임 클리어 넣기")]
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
        g.transform.position = new Vector3(200.3f, 2f, 0f);

        // (?? 대신 if: 에디터에서 없는 컴포넌트가 '가짜 null'로 와서 ?? 가 안 먹힘)
        BoxCollider2D box = g.GetComponent<BoxCollider2D>();
        if (box == null) box = Undo.AddComponent<BoxCollider2D>(g);
        Undo.RecordObject(box, "게임 클리어 영역");
        box.isTrigger = true;
        box.size = new Vector2(1.4f, 4f);   // x 199.6~201, y 0~4 (출구 문 x 198.6~199 바로 뒤)

        GameClearTrigger clear = g.GetComponent<GameClearTrigger>();
        if (clear == null) clear = Undo.AddComponent<GameClearTrigger>(g);
        Undo.RecordObject(clear, "게임 클리어 설정");
        clear.clearOnPlayerTouch = true;
        clear.useTestKey = false;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 게임 클리어: 보스방 출구 끝(x 199.6~201)에 닿으면 결과 화면으로. Ctrl+S로 저장해 주세요.");
    }
}
