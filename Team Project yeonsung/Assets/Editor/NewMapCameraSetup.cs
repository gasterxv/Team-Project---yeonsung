using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: Tools > 새맵 > 15. 카메라: 방 바깥 땅 덜 보이게 (여러 번 눌러도 같은 결과)
// Main Camera에 CameraAirClamp를 붙임 (이미 있으면 그대로). 끄려면 Main Camera에서 CameraAirClamp 체크 해제
public static class NewMapCameraSetup
{
    // 메뉴: Tools > 새맵 > 16. 배경: 원경 살짝 흐리게 (여러 번 눌러도 같은 결과)
    // '원경_배경' 아래 원경을 '살짝 흐린' 그림(Resources/image/맵/원경/원경1·2_살짝흐림.png)으로 바꿈.
    //  - 원래 흐린 원경(Resources/image/원경1·2.PNG)은 너무 흐리고, 선명한 원본(맵/원경/원경1·2.png)은 앞 그림과 섞여 잘 안 보였음
    //  - 살짝흐림 그림은 선명한 원본을 0.18배로 줄였다 다시 키워 만든 것 (원본은 그대로)
    // 화면에 보이는 크기는 그대로 (그림마다 1칸당 픽셀 수가 달라서 크기를 맞춤). 메인씬은 안 건드림
    const string SharpDir = "Assets/Resources/image/맵/원경/";
    const string Suffix = "_살짝흐림";

    [MenuItem("Tools/새맵/16. 배경: 원경 살짝 흐리게")]
    static void SharpBackground()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        int n = 0;
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.sprite == null || !HasAncestor(r.transform, "원경_배경")) continue;
            string path = AssetDatabase.GetAssetPath(r.sprite);
            string file = System.IO.Path.GetFileNameWithoutExtension(path).Replace(Suffix, "");   // 원경1 / 원경2
            if (file != "원경1" && file != "원경2") continue;
            string sharpPath = SharpDir + file + Suffix + ".png";
            if (path == sharpPath) continue;   // 이미 바뀜
            TextureImporter ti = AssetImporter.GetAtPath(sharpPath) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.maxTextureSize < 4096 || Mathf.Abs(ti.spritePixelsPerUnit - 100f) > 0.01f))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.maxTextureSize = 4096;   // 3840px 그대로
                ti.SaveAndReimport();
            }
            Sprite sharp = AssetDatabase.LoadAssetAtPath<Sprite>(sharpPath);
            if (sharp == null) { Debug.LogWarning("[새맵] 살짝 흐린 원경을 못 찾음: " + sharpPath); continue; }
            Vector2 oldSize = r.sprite.bounds.size, newSize = sharp.bounds.size;
            Undo.RecordObject(r, "살짝 흐린 원경");
            Undo.RecordObject(r.transform, "살짝 흐린 원경");
            r.sprite = sharp;
            Vector3 s = r.transform.localScale;
            r.transform.localScale = new Vector3(s.x * oldSize.x / newSize.x, s.y * oldSize.y / newSize.y, s.z);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 배경: 살짝 흐린 원경으로 " + n + "장 바꿨어요. Ctrl+S로 저장해 주세요.");
    }

    static bool HasAncestor(Transform t, string name)
    {
        for (; t != null; t = t.parent) if (t.name == name) return true;
        return false;
    }

    [MenuItem("Tools/새맵/15. 카메라: 방 바깥 땅 덜 보이게")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        Camera cam = Camera.main;
        if (cam == null) { Debug.LogWarning("[새맵] Main Camera가 없어요."); return; }
        CameraAirClamp c = cam.GetComponent<CameraAirClamp>();
        if (c == null) c = Undo.AddComponent<CameraAirClamp>(cam.gameObject);
        Undo.RecordObject(c, "카메라 범위");
        c.margin = 1.5f;     // 방 끝에서 땅 1.5칸까지만
        c.moveSpeed = 6f;    // 방이 바뀔 때 범위가 천천히 바뀜 (11-29 사용자 요청: 느리게)
        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
        Debug.Log("[새맵] 카메라: 방 바깥 땅이 " + c.margin + "칸 넘게 안 보이게, 범위 바뀌는 빠르기 " + c.moveSpeed + "칸/초. Ctrl+S로 저장해 주세요.");
    }
}
