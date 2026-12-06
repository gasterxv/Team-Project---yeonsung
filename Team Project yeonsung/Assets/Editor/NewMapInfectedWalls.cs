using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [11-29] 작가님 감염벽 그림(감염벽_01·02·03)을 아직 보라 네모였던 벽들에 넣음.
//   - 웨이브 방 감염벽 2개: 웨이브가 시작되면 위에서 이 그림이 자라나 통로를 막음 (WaveRoom.wallPieces)
//   - 보스방 입구·출구 문 2개: 보라 네모 대신 이 그림 (문이 열리면 같이 사라짐)
//   - 노란 문(감염된 문): 주황 네모 대신 이 그림 (감염핵을 부수면 같이 사라짐)
// 메뉴: Tools > 새맵 > 20. 감염벽 그림 넣기 (여러 번 눌러도 같은 결과)
public static class NewMapInfectedWalls
{
    const string Dir = "Assets/Map/NewMapArt/오브젝트/";
    static readonly string[] Names = { "감염벽_01.png", "감염벽_02.png", "감염벽_03.png" };
    const float DoorArtWidth = 1.2f;
    const string DoorArtName = "감염벽 그림";

    [MenuItem("Tools/새맵/20. 감염벽 그림 넣기")]
    static void Apply()
    {
        Sprite[] pieces = LoadPieces();
        if (pieces == null) return;
        string log = "";

        // 웨이브 방
        foreach (WaveRoom w in Object.FindObjectsByType<WaveRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(w, "감염벽 그림");
            w.wallPieces = pieces;
            w.wallArtWidth = 1.2f;
            EditorUtility.SetDirty(w);
            log += "웨이브 방 " + w.name + ": 감염벽 그림 연결\n";
        }

        // 보스방 문
        foreach (BossRoomDoor d in Object.FindObjectsByType<BossRoomDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform old = d.transform.Find(DoorArtName);
            SpriteRenderer placeholder = d.GetComponent<SpriteRenderer>();
            // 보라 네모(Square) 임시 문만 바꿈. 이미 문 그림이 있는 문(예전 보스방 [보스방] 문)은 그대로 둠
            bool isPlaceholder = placeholder != null && (placeholder.sprite == null || placeholder.sprite.name == "Square");
            if (old == null && !isPlaceholder) { log += d.name + ": 이미 문 그림이 있어서 그대로 둠\n"; continue; }
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            BoxCollider2D col = d.GetComponent<BoxCollider2D>();
            int layer = placeholder != null ? placeholder.sortingLayerID : 0;
            int order = placeholder != null ? placeholder.sortingOrder : 3;
            if (col == null) { log += d.name + ": 충돌 상자가 없어서 건너뜀\n"; continue; }
            Bounds b = col.bounds;
            if (!col.enabled || b.size.y < 0.01f)
            {
                // 꺼져 있으면 bounds가 0이라 크기를 직접 계산
                Vector3 ls = d.transform.lossyScale;
                Vector2 c = (Vector2)d.transform.position + Vector2.Scale(col.offset, ls);
                Vector2 sz = Vector2.Scale(col.size, new Vector2(Mathf.Abs(ls.x), Mathf.Abs(ls.y)));
                b = new Bounds(c, sz);
            }
            // 보라 네모는 지움 (문 스크립트가 닫힐 때 자식 그림까지 같이 켜고 끔)
            if (placeholder != null) Undo.DestroyObjectImmediate(placeholder);

            GameObject art = new GameObject(DoorArtName);
            Undo.RegisterCreatedObjectUndo(art, "감염벽 그림");
            art.transform.SetParent(d.transform, false);
            art.transform.position = new Vector3(b.center.x, b.max.y, d.transform.position.z);
            Vector3 dls = d.transform.lossyScale;
            art.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(dls.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(dls.y)), 1f);
            int n = InfectedWallArt.Build(art.transform, pieces, DoorArtWidth, b.size.y, layer, order).Count;
            log += d.name + ": 감염벽 그림 " + n + "조각 (높이 " + b.size.y.ToString("0.0") + ")\n";
        }

        log += YellowDoorArt(pieces);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 감염벽 그림:\n" + log);
    }

    // 노란 문 감염벽 그림 폭 (12-07): 그림 칸(1.2) 그대로 쓰면 위 땅 기둥(1.2 + 양옆 벽 띠 테두리 → 약 1.27로 보임)보다
    // 보라 그림이 좁아 보였음(약 1.06) → 1.2배로 넓혀 기둥과 폭을 맞춤. 충돌(문 막힘)은 그대로
    const float YellowDoorWidthScale = 1.2f;

    [MenuItem("Tools/새맵/20-1. 노란 문 감염벽 폭 맞추기")]
    static void ApplyYellowDoorOnly()
    {
        Sprite[] pieces = LoadPieces();
        if (pieces == null) return;
        string log = YellowDoorArt(pieces);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 노란 문 감염벽 그림:\n" + log + "Ctrl+S로 저장해 주세요.");
    }

    static string YellowDoorArt(Sprite[] pieces)
    {
        string log = "";
        // 노란 문(감염된 문): 감염핵을 부수면 문 오브젝트가 통째로 꺼지므로 자식 그림도 같이 사라짐
        foreach (InfectedDoor d in Object.FindObjectsByType<InfectedDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SpriteRenderer box = d.GetComponent<SpriteRenderer>();
            if (box == null) { log += d.name + ": 그림 칸이 없어서 건너뜀\n"; continue; }
            Transform old = d.transform.Find(DoorArtName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            Vector3 ls = d.transform.lossyScale;
            Vector2 size = box.drawMode != SpriteDrawMode.Simple ? box.size : (Vector2)box.sprite.bounds.size;
            size = Vector2.Scale(size, new Vector2(Mathf.Abs(ls.x), Mathf.Abs(ls.y)));   // 그림 칸 1.2 × 4.4 (벽에 박힌 느낌)
            Undo.RecordObject(box, "감염벽 그림");
            box.enabled = false;   // 주황 네모는 지우지 않고 끄기만

            GameObject art = new GameObject(DoorArtName);
            Undo.RegisterCreatedObjectUndo(art, "감염벽 그림");
            art.transform.SetParent(d.transform, false);
            art.transform.position = new Vector3(d.transform.position.x, d.transform.position.y + size.y * 0.5f, d.transform.position.z);
            art.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(ls.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f);
            int n = InfectedWallArt.Build(art.transform, pieces, size.x, size.y, box.sortingLayerID, box.sortingOrder).Count;
            // 폭을 Build에 넘기면 조각 수·세로 비율이 바뀌어 모양이 달라짐 → 쌓은 그대로 가로만 늘림
            Vector3 als = art.transform.localScale;
            art.transform.localScale = new Vector3(als.x * YellowDoorWidthScale, als.y, als.z);
            log += d.name + ": 감염벽 그림 " + n + "조각 (높이 " + size.y.ToString("0.0") + ")\n";
        }
        return log;
    }

    static Sprite[] LoadPieces()
    {
        Sprite[] result = new Sprite[Names.Length];
        for (int i = 0; i < Names.Length; i++)
        {
            string path = Dir + Names[i];
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("[새맵] 그림이 없어요: " + path); return null; }
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(ti.spritePixelsPerUnit, 100f) || ti.maxTextureSize < 2048)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 2048;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            result[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (result[i] == null) { Debug.LogError("[새맵] 그림을 그림 조각(Sprite)으로 못 읽었어요: " + path); return null; }
        }
        return result;
    }
}
