using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 11-30 사용자: 타이틀 → 테스트 맵(메인씬 테스트)으로. 타이틀 시작 버튼은 이미 '메인씬 테스트'를 여는데 빌드 목록에 없어서
// 빌드한 게임에선 안 열렸음. 빌드 목록 순서: Title(게임 켜면 처음) → 메인씬 테스트 → ResultScene → 나머지(원래 맵·튜토리얼은 그대로 둠)
public static class NewMapBuildScenes
{
    static readonly string[] Order = { "Assets/Scenes/Title.unity", "Assets/Scenes/메인씬 테스트.unity", "Assets/Scenes/ResultScene.unity" };

    [MenuItem("Tools/새맵/30. 빌드 목록에 테스트 맵 넣기 (타이틀이 처음)")]
    static void Apply()
    {
        List<EditorBuildSettingsScene> old = EditorBuildSettings.scenes.ToList();
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
        foreach (string path in Order)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) { Debug.LogWarning("[새맵] 장면이 없어요: " + path); continue; }
            list.Add(new EditorBuildSettingsScene(path, true));
        }
        foreach (EditorBuildSettingsScene s in old)
            if (!list.Any(x => x.path == s.path)) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("[새맵] 빌드 목록: " + string.Join(" → ", list.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path) + (s.enabled ? "" : "(꺼짐)"))));
    }
}
