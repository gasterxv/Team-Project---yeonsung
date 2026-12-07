using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [12-01 팀원 사진] 노란 문(보라 감염벽) 오른쪽, 바닥 아래 기둥 이음새가 계단 모양 V자·검은 네모로 보이던 것.
// 그 자리가 작은 블록 3개(얇은 띠 x 110.3~110.5 / 기둥 x 110.5~112 / 턱 x 112~114)로 나뉘어 있어서 땅 그림이 따로따로 그려졌음.
// 메뉴: Tools > 새맵 > 34. 노란 문 오른쪽 기둥 이음새 정리 (여러 번 눌러도 같은 결과)
//   얇은 띠는 끄고(지우지 않음), 기둥을 x 110.3~112로 넓힘 → 땅 그림(9)·오브젝트 그림(10) 다시
public static class NewMapSeamFix
{
    [MenuItem("Tools/새맵/34. 노란 문 오른쪽 기둥 이음새 정리")]
    static void Apply()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("새맵", "Play를 끄고 눌러 주세요.", "확인"); return; }
        GameObject root = GameObject.Find("새맵_회색상자");
        Transform ground = root != null ? root.transform.Find("땅") : null;
        if (ground == null) { Debug.LogWarning("[새맵] 새맵_회색상자/땅이 없어요."); return; }
        Physics2D.SyncTransforms();
        string log = "";
        foreach (BoxCollider2D c in ground.GetComponentsInChildren<BoxCollider2D>(true))
        {
            if (c.isTrigger) continue;
            Bounds b = c.bounds;
            if (Near(b.min.x, 110.3f) && Near(b.max.x, 110.5f) && Near(b.min.y, 18f) && Near(b.max.y, 32.5f) && c.gameObject.activeSelf)
            {
                Undo.RecordObject(c.gameObject, "이음새");
                c.gameObject.SetActive(false);
                log += "\n  얇은 띠 x 110.3~110.5 끔";
            }
            else if (Near(b.min.x, 110.5f) && Near(b.max.x, 112f) && Near(b.min.y, 0f) && Near(b.max.y, 32.5f))
            {
                SetBox(c.gameObject, 110.3f, 112f, 0f, 32.5f);
                log += "\n  기둥 x 110.5~112 → 110.3~112";
            }
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 기둥 이음새 정리:" + (log == "" ? " (이미 정리됨)" : log));
        Physics2D.SyncTransforms();
        EditorApplication.ExecuteMenuItem("Tools/새맵/9. 땅 그림 입히기 (다시 누르면 새로 만듦)");
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");
        Patch(root.transform);
    }

    // 땅 그림(메뉴 9)이 그곳에 '안쪽 모서리 채움' 세모 2개를 그리고, 벽 그림 사이에 빈틈(어두운 바탕)이 남아서
    // V자 계단·검은 네모로 보였음 → 같은 벽 무늬(땅_가운데_반복) 한 장을 그 위에 덮음 (바닥 띠 그림보다는 아래)
    // 메뉴 9를 다시 눌러도 지워지지 않게 '땅 그림' 밖의 '땅 그림 덧댐'에 둠
    static void Patch(Transform root)
    {
        Transform art = root.Find("땅 그림");
        SpriteRenderer src = null;
        if (art != null)
            foreach (SpriteRenderer r in art.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.sprite != null && r.sprite.name == "땅_가운데_반복") { src = r; break; }
        if (src == null) { Debug.LogWarning("[새맵] 벽 무늬(땅_가운데_반복) 그림을 못 찾아 덧대기 못 함"); return; }

        Transform holder = root.Find("땅 그림 덧댐");
        if (holder == null)
        {
            holder = new GameObject("땅 그림 덧댐").transform;
            holder.SetParent(root, false);
            Undo.RegisterCreatedObjectUndo(holder.gameObject, "덧댐");
        }
        const string name = "노란 문 오른쪽 기둥 (x 110.5~114, y 26.5~31.85)";
        for (int i = holder.childCount - 1; i >= 0; i--)
            if (holder.GetChild(i).name.StartsWith("노란 문 오른쪽 기둥")) Undo.DestroyObjectImmediate(holder.GetChild(i).gameObject);

        GameObject g = new GameObject(name, typeof(SpriteRenderer));
        g.transform.SetParent(holder, false);
        Undo.RegisterCreatedObjectUndo(g, "덧댐");
        // 위 끝 31.85: 바닥 띠 그림의 아래 V자 테두리까지 덮고, 바닥 윗면(32.0~32.5)은 그대로 보이게
        float x0 = 110.5f, x1 = 114f, y0 = 26.5f, y1 = 31.85f;
        g.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, src.transform.position.z);
        SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
        sr.sprite = src.sprite;
        sr.sharedMaterial = src.sharedMaterial;
        sr.color = src.color;
        if (src.drawMode == SpriteDrawMode.Simple)
        {
            // 늘린 그림이면: 원래 조각과 같은 배율로 덮을 만큼 늘림
            Vector2 baseSize = src.sprite.bounds.size;
            g.transform.localScale = new Vector3((x1 - x0) / baseSize.x, (y1 - y0) / baseSize.y, 1f);
        }
        else
        {
            sr.drawMode = src.drawMode;
            sr.tileMode = src.tileMode;
            sr.size = new Vector2(x1 - x0, y1 - y0);
        }
        // 그림 기준점이 가운데가 아니어서 실제 그려진 범위를 보고 자리를 맞춤
        Vector3 want = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
        Vector3 have = sr.bounds.center;
        g.transform.position += new Vector3(want.x - have.x, want.y - have.y, 0f);
        sr.sortingLayerID = src.sortingLayerID;
        sr.sortingOrder = -560;   // 벽 그림·모서리 채움·바닥 띠(-564)의 아래쪽 V자 테두리 위
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 기둥 이음새 덧댐: " + name);
    }

    // 시험용: Temp/area.txt "x0 y0 x1 y1" 안에 걸친 그림 조각(SpriteRenderer)을 그리는 순서대로 적기
    [MenuItem("Tools/새맵/테스트 이동/구역 그림 조각 적기 (Temp-area.txt)")]
    static void DumpArt()
    {
        string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Temp", "area.txt");
        string[] v = System.IO.File.ReadAllText(file).Trim().Split(' ');
        Rect a = Rect.MinMaxRect(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]), float.Parse(v[3]));
        var list = new System.Collections.Generic.List<SpriteRenderer>();
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            Bounds b = r.bounds;
            if (!r.enabled || b.max.x < a.xMin || b.min.x > a.xMax || b.max.y < a.yMin || b.min.y > a.yMax) continue;
            if (b.size.x > 60f) continue;   // 배경
            list.Add(r);
        }
        list.Sort((p, q) => p.sortingOrder.CompareTo(q.sortingOrder));
        string s = "[새맵 테스트] 그림 조각 " + list.Count + "개 (" + a + "):";
        foreach (SpriteRenderer r in list)
        {
            string path = r.name; for (Transform t = r.transform.parent; t != null && t.parent != null; t = t.parent) path = t.name + "/" + path;
            Bounds b = r.bounds;
            s += "\n  " + r.sortingOrder + " | " + path + " | " + (r.sprite != null ? r.sprite.name : "-") + " | x " + b.min.x.ToString("0.##") + "~" + b.max.x.ToString("0.##") + " y " + b.min.y.ToString("0.##") + "~" + b.max.y.ToString("0.##") + " | 색 " + r.color;
        }
        Debug.Log(s);
    }

    static bool Near(float a, float b) { return Mathf.Abs(a - b) < 0.05f; }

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
