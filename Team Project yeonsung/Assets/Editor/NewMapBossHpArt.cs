using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-30 작가님 보스 체력바 그림 연결. 메뉴: Tools > 새맵 > 32. 보스 체력바 그림 넣기 (여러 번 눌러도 같은 결과)
// 그림: Assets/Map/NewMapArt/UI/보스HP/ — 보스HP_틀(틀만, 원본 '보스HP창x'를 내용만 잘라 절반 크기), 보스HP_채움(빨간 체력, 원본 '보스HP')
// 원본 3장은 같은 폴더 '원본'에 그대로 둠
public static class NewMapBossHpArt
{
    const string Dir = "Assets/Map/NewMapArt/UI/보스HP/";

    [MenuItem("Tools/새맵/32. 보스 체력바 그림 넣기")]
    static void Apply()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("새맵", "Play를 끄고 실행해 주세요.", "확인"); return; }
        Sprite frame = Load("보스HP_틀"), fill = Load("보스HP_채움");
        if (frame == null || fill == null) { Debug.LogWarning("[새맵] 보스 체력바 그림을 못 찾았어요: " + Dir); return; }
        int n = 0;
        foreach (BossHpBar bar in Object.FindObjectsByType<BossHpBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(bar, "보스 체력바 그림");
            bar.frameSprite = frame;
            bar.fillSprite = fill;
            n++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 보스 체력바 그림 연결: " + n + "개. Ctrl+S로 저장해 주세요.");
    }

    static Sprite Load(string name)
    {
        string path = Dir + name + ".png";
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        if (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
