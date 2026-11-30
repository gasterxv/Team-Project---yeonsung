using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-29: 떠 있던 안내 글자 10개(상태창과 겹침) 대신 필요한 자리에 안내 팻말을 세움. 여러 번 눌러도 같은 결과.
// - 팻말 그림을 코드로 그려 Assets/Map/NewMapArt/오브젝트/안내팻말.png 로 저장 (없을 때만)
// - 팻말마다 GuideSign: 가까이 가면 화면 아래 가운데에 조작법 설명창
// - 팻말은 그 자리 바로 아래 땅 위에 세움. 옛 '[안내] …' 글자는 꺼 둠 (지우지 않음). 노란 문 앞 '감염핵을 제거하자'는 그대로
public static class NewMapGuideSigns
{
    const string ArtPath = "Assets/Map/NewMapArt/오브젝트/안내팻말.png";
    const string GroupName = "안내 팻말";

    struct Def { public string title; public float x, y; public string[] rows; }

    // x, y: 팻말을 세울 자리 (y에서 아래로 땅을 찾음)
    static readonly Def[] Signs =
    {
        new Def { title = "움직이기", x = 3f, y = 4f, rows = new[] { "← →|좌우로 움직이기", "↑|점프" } },
        // 11-29 사용자: C 설명은 X와 같은 팻말에 (따로 있던 '내려찍기' 팻말은 꺼 둠)
        new Def { title = "대쉬와 공격", x = 11.5f, y = 4f, rows = new[] {
            "Space|대쉬 — 앞으로 빠르게 미끄러지기", "|공중에서도 한 번 쓸 수 있어요",
            "X|공격 — 길을 막는 백혈구 벽도 부숴요",
            "C|공중에서 아래로 내려찍기", "|금 간 백혈구 바닥은 내려찍어서 부숴요" } },
        new Def { title = "체력 회복", x = 54f, y = 4f, rows = new[] {   // 완충 방 평평한 바닥
            "F|나노 캡슐로 체력 1칸 회복", "|쓰는 1초 동안 맞으면 취소돼요", "|캡슐은 체크포인트에서 다시 채워져요" } },
        new Def { title = "이단 점프", x = 114.3f, y = 3f, rows = new[] {   // 항체(x 113) 오른쪽
            "↑ ↑|공중에서 한 번 더 점프", "|이 방의 항체를 먹으면 쓸 수 있어요" } },
        new Def { title = "튕김 항체", x = 136.5f, y = 15f, rows = new[] {   // 11-30 혈류맵 높은 발판 (들어갈 때 처음 튕김 항체를 쓰기 직전)
            "↑ C|점프해서 항체 위로 내려찍기", "|높이 튕겨 올라요 — 너무 높은 벽은 이렇게 넘어요", "|튕기면 이단 점프도 다시 쓸 수 있어요" } },
        new Def { title = "큰 튕김 항체", x = 158f, y = 6f, rows = new[] {
            "↑ C|위에서 내려찍으면 아주 높이 튕겨요" } },
    };

    [MenuItem("Tools/새맵/24. 안내 팻말 세우기 (떠 있던 안내 글자 대신)")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        if (root == null) { Debug.LogWarning("[새맵] 새맵_회색상자가 없어요."); return; }
        Sprite art = MakeArt();
        List<string> log = new List<string>();
        Undo.SetCurrentGroupName("새맵 안내 팻말");
        int undo = Undo.GetCurrentGroup();

        // 옛 안내 글자 끄기
        int off = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("[안내]") || t.name.Contains("감염핵을 제거하자") || !t.gameObject.activeSelf) continue;
            if (t.GetComponent<TextMesh>() == null) continue;
            Undo.RecordObject(t.gameObject, "안내 글자 끔");
            t.gameObject.SetActive(false);
            off++;
        }
        log.Add("옛 안내 글자 " + off + "개 끔");

        Transform group = root.transform.Find(GroupName);
        if (group == null)
        {
            GameObject g = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(g, GroupName);
            g.transform.SetParent(root.transform, false);
            group = g.transform;
        }

        // 목록에서 빠진 팻말은 꺼 둠 (지우지 않음)
        foreach (Transform old in group)
        {
            bool listed = System.Array.Exists(Signs, d => "[팻말] " + d.title == old.name);
            if (listed || !old.gameObject.activeSelf) continue;
            Undo.RecordObject(old.gameObject, "팻말 끔");
            old.gameObject.SetActive(false);
            log.Add("목록에 없는 팻말 끔: " + old.name);
        }

        Physics2D.SyncTransforms();
        int groundMask = 1 << LayerMask.NameToLayer("Ground");
        foreach (Def d in Signs)
        {
            string name = "[팻말] " + d.title;
            Transform t = group.Find(name);
            GameObject s;
            if (t != null) s = t.gameObject;
            else
            {
                s = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(s, name);
                s.transform.SetParent(group, false);
            }
            float groundY = FindGround(d.x, d.y, groundMask);
            Undo.RecordObject(s.transform, name);
            s.transform.position = new Vector3(d.x, groundY, 0f);

            SpriteRenderer sr = s.GetComponent<SpriteRenderer>();
            if (sr == null) sr = Undo.AddComponent<SpriteRenderer>(s);
            Undo.RecordObject(sr, name);
            sr.sprite = art;
            sr.sortingLayerName = "Objects";
            sr.sortingOrder = -20;

            GuideSign gs = s.GetComponent<GuideSign>();
            if (gs == null) gs = Undo.AddComponent<GuideSign>(s);
            Undo.RecordObject(gs, name);
            gs.title = d.title;
            gs.rows = d.rows;
            log.Add(d.title + " (" + d.x + ", " + groundY.ToString("0.##") + ")");
        }

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 안내 팻말:\n  " + string.Join("\n  ", log) + "\nCtrl+S로 저장해 주세요.");
    }

    // (x, y)에서 아래로 가장 가까운 땅 윗면. 못 찾으면 y
    static float FindGround(float x, float y, int mask)
    {
        foreach (RaycastHit2D h in Physics2D.RaycastAll(new Vector2(x, y), Vector2.down, 40f, mask))
            if (!h.collider.isTrigger) return h.point.y;
        return y;
    }

    // ---------------- 팻말 그림 ----------------
    // 살덩이 받침 + 연골 같은 기둥 + 어두운 판(청록 테두리, 가운데 i 표시), 맵 그림처럼 검은 테두리
    static Sprite MakeArt()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if (existing != null) return existing;

        const int W = 200, H = 300;
        Color[] col = new Color[W * H];
        float[] mask = new float[W * H];
        Color flesh = new Color(0.66f, 0.17f, 0.26f), fleshLight = new Color(0.85f, 0.36f, 0.42f);
        Color bone = new Color(0.94f, 0.76f, 0.74f), boneShade = new Color(0.72f, 0.46f, 0.5f);
        Color boardTop = new Color(0.29f, 0.06f, 0.11f), boardBottom = new Color(0.17f, 0.03f, 0.07f);
        Color cyan = new Color(0.4f, 1f, 0.95f);

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = Color.clear;
                // 받침 (타원 살덩이)
                float ex = (x - 100f) / 50f, ey = (y - 16f) / 17f;
                if (ex * ex + ey * ey <= 1f)
                {
                    float shade = Mathf.Clamp01((y - 8f) / 22f);
                    c = Color.Lerp(flesh, fleshLight, shade * 0.7f);
                    // 작은 무늬
                    if (((x * 7 + y * 13) % 29) == 0) c *= 0.85f;
                    c.a = 1f;
                }
                // 기둥 (조금 구불구불)
                float cx = 100f + Mathf.Sin(y * 0.045f) * 3f;
                if (y >= 14 && y <= 200 && Mathf.Abs(x - cx) <= 12f)
                {
                    float u = (x - cx + 12f) / 24f;   // 0 왼쪽 ~ 1 오른쪽
                    c = Color.Lerp(bone, boneShade, Mathf.SmoothStep(0.35f, 1f, u));
                    if (u < 0.25f) c = Color.Lerp(c, Color.white, 0.25f);
                    if (y % 46 < 4) c = Color.Lerp(c, boneShade, 0.6f);   // 마디
                    c.a = 1f;
                }
                // 판 (둥근 네모)
                float d = RoundRect(x + 0.5f, y + 0.5f, 100f, 232f, 84f, 58f, 22f);
                if (d <= 0f)
                {
                    c = Color.Lerp(boardBottom, boardTop, (y - 174f) / 116f);
                    // 안쪽 청록 줄
                    if (d > -11f && d <= -7f) c = cyan;
                    else if (d > -14f && d <= -11f) c = Color.Lerp(c, cyan, 0.3f);
                    // i 표시: 점 + 막대 (빛 번짐 포함)
                    float dot = new Vector2(x - 100f, y - 260f).magnitude - 9f;
                    float bar = RoundRect(x + 0.5f, y + 0.5f, 100f, 220f, 8f, 23f, 7f);
                    float glyph = Mathf.Min(dot, bar);
                    if (glyph <= 0f) c = cyan;
                    else if (glyph < 10f) c = Color.Lerp(c, cyan, 0.35f * (1f - glyph / 10f));
                    c.a = 1f;
                }
                col[y * W + x] = c;
                mask[y * W + x] = c.a;
            }

        // 검은 테두리 (모양을 4칸 넓혀 뒤에 깔기)
        const int R = 4;
        Color[] outp = new Color[W * H];
        Color ink = new Color(0.07f, 0.01f, 0.03f, 1f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = col[y * W + x];
                if (c.a >= 1f) { outp[y * W + x] = c; continue; }
                bool edge = false;
                for (int dy = -R; dy <= R && !edge; dy++)
                    for (int dx = -R; dx <= R && !edge; dx++)
                    {
                        if (dx * dx + dy * dy > R * R) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        if (mask[ny * W + nx] >= 1f) edge = true;
                    }
                outp[y * W + x] = edge ? ink : Color.clear;
            }

        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels(outp);
        tex.Apply();
        string full = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), ArtPath);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));
        System.IO.File.WriteAllBytes(full, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ArtPath);

        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 170f;   // 높이 약 1.76칸 (플레이어보다 조금 큼)
        TextureImporterSettings st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        st.spriteAlignment = (int)SpriteAlignment.Custom;
        st.spritePivot = new Vector2(0.5f, 0.02f);   // 받침 아래쪽이 땅에 살짝 묻히게
        imp.SetTextureSettings(st);
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
    }

    // 가운데 (cx, cy), 반 너비 hw, 반 높이 hh, 모서리 r 인 둥근 네모까지 거리 (안쪽 음수)
    static float RoundRect(float x, float y, float cx, float cy, float hw, float hh, float r)
    {
        float qx = Mathf.Abs(x - cx) - (hw - r), qy = Mathf.Abs(y - cy) - (hh - r);
        return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }
}
