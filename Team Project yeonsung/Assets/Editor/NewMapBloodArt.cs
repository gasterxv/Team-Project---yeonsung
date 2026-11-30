using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 혈류 그림 (작가님 11-30): 800×300 반복 조각(혈류_반복) + 흐르는 4장(혈류_1~4). 그림은 Assets/Map/NewMapArt/혈류/
// 메뉴: Tools > 새맵 > 27. 혈류 그림 넣기 — 여러 번 눌러도 같은 결과
// - 맵의 혈류(새맵_회색상자/혈류 아래 BloodFlow)마다 '혈류 그림' 자식: 가로로 반복(Tiled), 물결 윗면을 혈류 윗면에 맞춤
// - 높이는 혈류 깊이에 맞춰 줄임 (땅 그림 위로 삐져나오지 않게), 4장을 차례로 바꿔 흐르게 (BloodArtAnimator)
// - 예전 빨간 네모 그림은 끄고(충돌·즉사는 그대로), 흰 줄무늬(BloodFlow streakCount)는 0
public static class NewMapBloodArt
{
    const string Dir = "Assets/Map/NewMapArt/혈류/";
    const float PPU = 300f / 1.75f;        // 그림 높이 300px = 1.75칸 (깊이 1.5칸 혈류 + 물결)
    const float SurfaceFromTopPx = 32f;    // 그림 위에서 물결 가운데(혈류 윗면)까지
    const string ChildName = "혈류 그림";

    [MenuItem("Tools/새맵/27. 혈류 그림 넣기 (작가님 그림)")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        Sprite tile = Load("혈류_반복");
        Sprite[] frames = { Load("혈류_1"), Load("혈류_2"), Load("혈류_3"), Load("혈류_4") };
        if (tile == null) { Debug.LogWarning("[새맵] " + Dir + "혈류_반복.png 가 없어요."); return; }
        GameObject root = GameObject.Find("새맵_회색상자");
        Transform group = root != null ? root.transform.Find("혈류") : null;
        if (group == null) { Debug.LogWarning("[새맵] 새맵_회색상자/혈류 가 없어요."); return; }
        Undo.SetCurrentGroupName("혈류 그림");
        int undo = Undo.GetCurrentGroup();
        string log = "";

        foreach (BloodFlow flow in group.GetComponentsInChildren<BloodFlow>(true))
        {
            BoxCollider2D col = flow.GetComponent<BoxCollider2D>();
            if (col == null) continue;
            Bounds b = col.bounds;
            float depth = b.size.y;

            // 예전 그림 끄기
            SpriteRenderer body = flow.GetComponent<SpriteRenderer>();
            if (body != null && body.enabled) { Undo.RecordObject(body, "혈류 네모 끔"); body.enabled = false; }
            Undo.RecordObject(flow, "줄무늬 끔");
            flow.streakCount = 0;

            Transform t = flow.transform.Find(ChildName);
            GameObject g;
            if (t != null) g = t.gameObject;
            else
            {
                g = new GameObject(ChildName);
                Undo.RegisterCreatedObjectUndo(g, ChildName);
                g.transform.SetParent(flow.transform, false);
            }
            SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
            if (sr == null) sr = Undo.AddComponent<SpriteRenderer>(g);
            Undo.RecordObject(sr, ChildName);
            Undo.RecordObject(g.transform, ChildName);

            // 높이: 물결 윗면 ~ 혈류 바닥. 그림 1장 = 1.75칸 → 깊이에 맞춰 크기 비율(s)을 줄임 (가로도 같은 비율 → 모양 그대로)
            float artH = depth + SurfaceFromTopPx / PPU;          // 그림이 덮을 높이 (물결 포함)
            float s = artH / 1.75f;
            float parentSx = Mathf.Abs(flow.transform.lossyScale.x), parentSy = Mathf.Abs(flow.transform.lossyScale.y);
            g.transform.localScale = new Vector3(s / parentSx, s / parentSy, 1f);
            g.transform.rotation = Quaternion.identity;
            // 그림 기준점이 가운데 → 그림 위끝 = 혈류 윗면 + 물결 높이
            float top = b.max.y + SurfaceFromTopPx / PPU * s;
            g.transform.position = new Vector3(b.center.x, top - 1.75f * s * 0.5f, flow.transform.position.z);

            sr.sprite = tile;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(b.size.x / s, 1.75f);
            sr.sortingLayerID = body != null ? body.sortingLayerID : 0;
            sr.sortingOrder = body != null ? body.sortingOrder : 5;
            sr.color = Color.white;

            BloodArtAnimator anim = g.GetComponent<BloodArtAnimator>();
            if (anim == null) anim = Undo.AddComponent<BloodArtAnimator>(g);
            Undo.RecordObject(anim, ChildName);
            anim.frames = frames;
            anim.frameTime = 0.12f;
            log += "\n  " + flow.name + ": x " + b.min.x.ToString("0.#") + "~" + b.max.x.ToString("0.#") + ", 윗면 y " + b.max.y.ToString("0.#") + ", 깊이 " + depth.ToString("0.##") + " → 그림 높이 " + artH.ToString("0.##");
        }

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 혈류 그림 넣음:" + log + "\nCtrl+S로 저장해 주세요.");
    }

    static Sprite Load(string name)
    {
        string path = Dir + name + ".png";
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        bool dirty = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
        if (Mathf.Abs(imp.spritePixelsPerUnit - PPU) > 0.01f) { imp.spritePixelsPerUnit = PPU; dirty = true; }
        TextureImporterSettings st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        if (st.spriteMeshType != SpriteMeshType.FullRect) { st.spriteMeshType = SpriteMeshType.FullRect; imp.SetTextureSettings(st); dirty = true; }   // 반복(Tiled)에 필요
        if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
        if (dirty) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // 시험용: 맵의 혈류 오브젝트 목록과 그림 설정 적기
    [MenuItem("Tools/새맵/테스트 이동/혈류 오브젝트 적기 (시험)")]
    static void Dump()
    {
        GameObject root = GameObject.Find("새맵_회색상자");
        if (root == null) return;
        string s = "[혈류 목록]\n";
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.Contains("혈류") || t.name.Contains("혈류점프맵") || t.name.Contains("[")) continue;
            Collider2D c = t.GetComponent<Collider2D>();
            SpriteRenderer r = t.GetComponent<SpriteRenderer>();
            s += "  " + (t.parent != null ? t.parent.name + "/" : "") + t.name + (t.gameObject.activeInHierarchy ? "" : " (꺼짐)")
                + (c != null ? " 충돌 x " + c.bounds.min.x.ToString("0.##") + "~" + c.bounds.max.x.ToString("0.##") + " y " + c.bounds.min.y.ToString("0.##") + "~" + c.bounds.max.y.ToString("0.##") + (c.isTrigger ? " 트리거" : "") : "")
                + (r != null ? " 그림 " + (r.sprite != null ? r.sprite.name : "-") + " " + r.drawMode + " 색 " + r.color + " 층 " + r.sortingLayerName + "/" + r.sortingOrder : "")
                + " 크기 " + t.lossyScale.ToString("0.##") + " 자식 " + t.childCount;
            foreach (Component comp in t.GetComponents<Component>()) s += " [" + comp.GetType().Name + "]";
            s += "\n";
        }
        Debug.Log(s);
    }
}
