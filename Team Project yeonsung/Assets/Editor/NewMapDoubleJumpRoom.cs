using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-30 사용자: 이단 점프 방(높은 기둥 x 118 왼쪽)은 발판 간격이 4.2칸이라 이단 점프 없이는 못 올라감
// → 일반 점프(최고 약 3.7칸)로 오를 수 있게 발판 5개를 3칸 간격 지그재그로 (왼쪽 벽 x 112 ~ 기둥 x 118 사이)
//   바닥 0 → 3 → 6 → 9 → 12 → 15 → 기둥 꼭대기 16. 오른쪽 줄은 기둥에 붙어 있어서 마지막 발판에서 기둥 위로 바로 올라감
// 원래 발판 3개(아래·가운데·위)는 자리만 옮기고, 모자란 2개는 '위' 발판을 본떠 새로 만듦. 여러 번 눌러도 같은 결과
public static class NewMapDoubleJumpRoom
{
    const float LeftX0 = 112.0f, LeftX1 = 114.6f, RightX0 = 115.5f, RightX1 = 118.0f;

    static readonly (string name, bool right, float top)[] Plats =
    {
        ("발판 (이단 점프 방 아래)", true, 3f),
        ("발판 (이단 점프 방 가운데)", false, 6f),
        ("발판 (이단 점프 방 위)", true, 9f),
        ("발판 (이단 점프 방 4)", false, 12f),
        ("발판 (이단 점프 방 5)", true, 15f),
    };

    [MenuItem("Tools/새맵/25. 이단 점프 방: 일반 점프로 오르게 발판 다시 놓기")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        Transform group = root != null ? root.transform.Find("발판") : null;
        Transform template = group != null ? group.Find("발판 (이단 점프 방 위)") : null;
        if (template == null) { Debug.LogWarning("[새맵] 새맵_회색상자/발판/발판 (이단 점프 방 위)를 못 찾았어요."); return; }
        Undo.SetCurrentGroupName("이단 점프 방 발판");
        int undo = Undo.GetCurrentGroup();
        string log = "";

        foreach (var p in Plats)
        {
            Transform t = group.Find(p.name);
            GameObject go;
            if (t != null) go = t.gameObject;
            else
            {
                go = Object.Instantiate(template.gameObject, group);
                go.name = p.name;
                Undo.RegisterCreatedObjectUndo(go, p.name);
            }
            float x0 = p.right ? RightX0 : LeftX0, x1 = p.right ? RightX1 : LeftX1;
            Place(go, x0, x1, p.top);
            log += "\n  " + p.name + ": x " + x0 + "~" + x1 + ", 윗면 y " + p.top;
        }

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");   // 새 발판에도 적혈구 그림
        Debug.Log("[새맵] 이단 점프 방 발판 (3칸 간격, 일반 점프로 오름):" + log + "\nCtrl+S로 저장해 주세요.");
    }

    // 발판 옮기기: 윗면 높이 top, 가로 x0~x1 (두께는 그대로) — NewMapFixes1129.PlaceBlock과 같은 방식
    static void Place(GameObject go, float x0, float x1, float top)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        float h = col != null ? col.size.y * Mathf.Abs(go.transform.lossyScale.y) : 0.6f;
        Undo.RecordObject(go.transform, "발판 옮김");
        go.transform.position = new Vector3((x0 + x1) * 0.5f, top - h * 0.5f, go.transform.position.z);
        float sx = Mathf.Abs(go.transform.lossyScale.x);
        if (col != null) { Undo.RecordObject(col, "발판 크기"); col.size = new Vector2((x1 - x0) / sx, col.size.y); col.offset = Vector2.zero; }
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, "발판 크기"); sr.size = new Vector2((x1 - x0) / sx, sr.size.y); }
    }
}
