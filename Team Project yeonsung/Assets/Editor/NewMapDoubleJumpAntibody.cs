using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-30 사용자: 더블 점프 항체 만들어서 넣기. 초록 네모(임시) 대신 Y자 항체 그림(코드로 그림, 맵 그림처럼 검은 테두리)
// - 그림: Assets/Map/NewMapArt/오브젝트/더블점프항체.png (없을 때만 그림)
// - 항체 방의 '[항체 = 더블점프]'(AntibodyPickup)에 '더블 점프 항체 그림' 자식 + PickupFloat(둥실·빛·반짝, 주우면 터지는 빛과 안내 글자)
// - 원래 초록 네모 그림은 비움(줍기·체크포인트 되돌리기는 그대로)
// 메뉴: Tools > 새맵 > 29. 더블 점프 항체 그림 넣기 — 여러 번 눌러도 같은 결과
public static class NewMapDoubleJumpAntibody
{
    const string ArtPath = "Assets/Map/NewMapArt/오브젝트/더블점프항체.png";
    const string ChildName = "더블 점프 항체 그림";

    [MenuItem("Tools/새맵/29. 더블 점프 항체 그림 넣기")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        Sprite art = MakeArt();
        AntibodyPickup pickup = Object.FindFirstObjectByType<AntibodyPickup>(FindObjectsInactive.Include);
        if (pickup == null) { Debug.LogWarning("[새맵] 더블 점프 항체(AntibodyPickup)를 못 찾았어요."); return; }
        Undo.SetCurrentGroupName("더블 점프 항체 그림");
        int undo = Undo.GetCurrentGroup();
        GameObject root = pickup.gameObject;

        // 원래 초록 네모: 그림만 비움 (AntibodyPickup이 다시 켜도 아무것도 안 그려짐)
        SpriteRenderer square = root.GetComponent<SpriteRenderer>();
        if (square != null && square.sprite != null) { Undo.RecordObject(square, "초록 네모 비움"); square.sprite = null; }

        Collider2D col = root.GetComponent<Collider2D>();
        float floorY = col != null ? col.bounds.min.y - 0.1f : root.transform.position.y - 0.5f;   // 원래 네모 아래 = 바닥
        float cx = col != null ? col.bounds.center.x : root.transform.position.x;

        Transform t = root.transform.Find(ChildName);
        GameObject g;
        if (t != null) g = t.gameObject;
        else
        {
            g = new GameObject(ChildName);
            Undo.RegisterCreatedObjectUndo(g, ChildName);
            g.transform.SetParent(root.transform, false);
        }
        Undo.RecordObject(g.transform, ChildName);
        Vector3 ls = root.transform.lossyScale;
        g.transform.localScale = new Vector3(1f / Mathf.Abs(ls.x), 1f / Mathf.Abs(ls.y), 1f);   // 부모 크기와 상관없이 그림 원래 크기
        float h = art.bounds.size.y;
        g.transform.position = new Vector3(cx, floorY + 0.25f + h * 0.5f, root.transform.position.z);   // 바닥에서 살짝 떠 있게

        SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
        if (sr == null) sr = Undo.AddComponent<SpriteRenderer>(g);
        Undo.RecordObject(sr, ChildName);
        sr.sprite = art;
        sr.color = Color.white;
        sr.sortingLayerName = "Objects";
        sr.sortingOrder = 5;

        PickupFloat f = g.GetComponent<PickupFloat>();
        if (f == null) f = Undo.AddComponent<PickupFloat>(g);
        Undo.RecordObject(f, ChildName);
        f.pickupTitle = "이단 점프!";
        f.pickupSub = "공중에서 ↑를 한 번 더 누르면 한 번 더 뛰어요";

        // 줍는 범위를 그림 크기에 맞춤 (트리거)
        BoxCollider2D box = col as BoxCollider2D;
        if (box != null)
        {
            Undo.RecordObject(box, "줍는 범위");
            Vector2 world = new Vector2(art.bounds.size.x * 0.9f, h + 0.3f);
            box.size = new Vector2(world.x / Mathf.Abs(ls.x), world.y / Mathf.Abs(ls.y));
            Vector3 centerWorld = new Vector3(cx, floorY + 0.1f + world.y * 0.5f, 0f);
            box.offset = (Vector2)root.transform.InverseTransformPoint(centerWorld);
        }

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 더블 점프 항체 그림 넣음: " + root.name + " (x " + cx.ToString("0.#") + ", 바닥 y " + floorY.ToString("0.#") + "). Ctrl+S로 저장해 주세요.");
    }

    // ---------------- 그림: Y자 항체 (무거운 사슬 + 가벼운 사슬 + 끝 동그라미, 가운데 위쪽 화살표 두 개 = 이단 점프) ----------------
    static Sprite MakeArt()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if (existing != null) return existing;

        const int W = 160, H = 200;
        Color[] col = new Color[W * H];
        bool[] mask = new bool[W * H];
        Color heavy = new Color(0.27f, 0.88f, 0.66f), heavyDark = new Color(0.12f, 0.55f, 0.42f);
        Color light = new Color(0.58f, 1f, 0.84f), bulb = new Color(0.86f, 1f, 0.93f);

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                Color c = Color.clear;
                bool on = false;
                // 가벼운 사슬 (바깥쪽, 먼저 그려서 무거운 사슬 뒤로)
                if (Seg(p, new Vector2(60, 98), new Vector2(26, 146)) < 7f || Seg(p, new Vector2(100, 98), new Vector2(134, 146)) < 7f) { c = light; on = true; }
                // 무거운 사슬 (줄기 + 두 팔)
                float dHeavy = Mathf.Min(Seg(p, new Vector2(80, 16), new Vector2(80, 94)) - 13f,
                               Mathf.Min(Seg(p, new Vector2(80, 94), new Vector2(42, 150)) - 12f, Seg(p, new Vector2(80, 94), new Vector2(118, 150)) - 12f));
                if (dHeavy < 0f)
                {
                    // 오른쪽 아래가 조금 어둡게 (입체감)
                    float shade = Mathf.Clamp01((x - 70f) / 40f) * 0.5f + Mathf.Clamp01((60f - y) / 60f) * 0.3f;
                    c = Color.Lerp(heavy, heavyDark, shade);
                    if (dHeavy > -4f && x < 80) c = Color.Lerp(c, Color.white, 0.25f);   // 왼쪽 가장자리 밝게
                    on = true;
                }
                // 끝 동그라미 (항원과 붙는 곳)
                if ((p - new Vector2(36, 158)).magnitude < 11f || (p - new Vector2(124, 158)).magnitude < 11f) { c = bulb; on = true; }
                // 가운데 위쪽 화살표 두 개 (이단 점프)
                for (int k = 0; k < 2; k++)
                {
                    float cy = 128f + k * 20f;
                    if (Seg(p, new Vector2(71, cy - 6), new Vector2(80, cy + 4)) < 3.6f || Seg(p, new Vector2(80, cy + 4), new Vector2(89, cy - 6)) < 3.6f) { c = Color.white; on = true; }
                }
                col[y * W + x] = c;
                mask[y * W + x] = on;
            }

        // 검은 테두리 4칸
        const int R = 4;
        Color ink = new Color(0.06f, 0.03f, 0.04f, 1f);
        Color[] outp = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (mask[y * W + x]) { outp[y * W + x] = col[y * W + x]; continue; }
                bool edge = false;
                for (int dy = -R; dy <= R && !edge; dy++)
                    for (int dx = -R; dx <= R && !edge; dx++)
                    {
                        if (dx * dx + dy * dy > R * R) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < W && ny < H && mask[ny * W + nx]) edge = true;
                    }
                outp[y * W + x] = edge ? ink : Color.clear;
            }

        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels(outp); tex.Apply();
        string full = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), ArtPath);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));
        System.IO.File.WriteAllBytes(full, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ArtPath);
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 154f;   // 높이 약 1.3칸 (플레이어와 비슷)
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
    }

    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }
}
