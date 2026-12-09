using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// [12-10] 켜져 있는 에디터에서 바로 Windows 빌드 (빌드 목록에 켜진 씬 그대로). 결과: 저장소 맨 위 Builds/제출_최종/NANO_PURGE.exe
public static class NewMapBuildWindows
{
    [MenuItem("Tools/새맵/윈도우 빌드 (Builds-제출_최종)")]
    static void Build()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", ".."));
        string exe = System.IO.Path.Combine(root, "Builds", "제출_최종", "NANO_PURGE.exe");
        BuildReport r = BuildPipeline.BuildPlayer(scenes, exe, BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("[새맵 빌드] " + r.summary.result + " 오류 " + r.summary.totalErrors + " 크기 " + (r.summary.totalSize / (1024 * 1024)) + "MB 씬 " + string.Join(", ", scenes) + " → " + exe);
    }
}
