using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// [11-29] 작가님 플레이어 그림(공격 7장, 공격+, 점프 2장, 대쉬)으로 행동별 애니메이션을 만들어 Player.controller에 넣음.
// 기존 Idle·Walk와 같은 폴더, 같은 가져오기 설정(크기 기준 2500 등)을 그대로 따름.
// 상태 이름: Player_Attack(X 공격) / Player_Special(C 특수공격) / Player_Jump(올라갈 때) / Player_Fall(떨어질 때) / Player_Dash(대쉬)
// 어떤 상태를 보일지는 PlayerController.UpdateAnimation이 고름. 메뉴: Tools > 새맵 > 21. 플레이어 애니메이션 넣기 (여러 번 눌러도 같은 결과)
public static class NewMapPlayerAnimations
{
    const string Dir = "Assets/Resources/image/플레이어/";
    const string ControllerPath = Dir + "Player.controller";

    [MenuItem("Tools/새맵/21. 플레이어 애니메이션 넣기")]
    static void Apply()
    {
        string[] newImages = { "Attact_01", "Attact_02", "Attact_03", "Attact_04", "Attact_05", "Attact_06", "Attact_07",
                               "Attact+", "Jump_01", "Jump_02", "Dash" };
        if (!CopyImportSettings("Idle_01", newImages)) return;

        float attackTime = 0.4f;   // PlayerController.attackDuration 기본값과 같게 (공격 한 번 = 7장)
        string log = "";
        log += MakeClip("Player_Attack", new[] { "Attact_01", "Attact_02", "Attact_03", "Attact_04", "Attact_05", "Attact_06", "Attact_07" }, 7f / attackTime, false);
        log += MakeClip("Player_Special", new[] { "Attact+" }, 12f, true);
        log += MakeClip("Player_Jump", new[] { "Jump_01" }, 12f, true);
        log += MakeClip("Player_Fall", new[] { "Jump_02" }, 12f, true);
        log += MakeClip("Player_Dash", new[] { "Dash" }, 12f, true);

        AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (ac == null) { Debug.LogError("[새맵] Player.controller를 못 찾음"); return; }
        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        int row = 0;
        foreach (string name in new[] { "Player_Attack", "Player_Special", "Player_Jump", "Player_Fall", "Player_Dash" })
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + name + ".anim");
            AnimatorState st = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
            if (st == null)
            {
                st = sm.AddState(name, new Vector3(550f, 0f + row * 60f, 0f));
                log += "상태 추가: " + name + "\n";
            }
            st.motion = clip;
            row++;
        }
        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        Debug.Log("[새맵] 플레이어 애니메이션:\n" + log);
    }

    // 시험용: 6초 동안 플레이어가 보여 주는 그림이 바뀔 때마다 기록 (Play 중에만)
    static double recordUntil;
    static string lastSprite;
    [MenuItem("Tools/새맵/테스트 이동/플레이어 그림 6초 기록")]
    static void RecordSprites()
    {
        recordUntil = EditorApplication.timeSinceStartup + 6;
        lastSprite = null;
        EditorApplication.update -= Record;
        EditorApplication.update += Record;
        Debug.Log("[플레이어 그림] 기록 시작");
    }
    static void Record()
    {
        if (!Application.isPlaying || EditorApplication.timeSinceStartup > recordUntil)
        {
            EditorApplication.update -= Record;
            Debug.Log("[플레이어 그림] 기록 끝");
            return;
        }
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        if (p == null) return;
        SpriteRenderer r = p.GetComponent<SpriteRenderer>();
        string s = r != null && r.sprite != null ? r.sprite.name : "(없음)";
        if (s == lastSprite) return;
        lastSprite = s;
        Debug.Log("[플레이어 그림] " + Time.time.ToString("0.00") + " " + s);
    }

    // 기존 그림(Idle_01)과 같은 가져오기 설정을 새 그림에도
    static bool CopyImportSettings(string from, string[] names)
    {
        TextureImporter src = AssetImporter.GetAtPath(Dir + from + ".png") as TextureImporter;
        if (src == null) { Debug.LogError("[새맵] 기준 그림이 없음: " + from); return false; }
        TextureImporterSettings settings = new TextureImporterSettings();
        src.ReadTextureSettings(settings);
        foreach (string n in names)
        {
            string path = Dir + n + ".png";
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("[새맵] 그림이 없음: " + path); return false; }
            ti.SetTextureSettings(settings);
            ti.maxTextureSize = src.maxTextureSize;
            ti.textureCompression = src.textureCompression;
            ti.SaveAndReimport();
        }
        return true;
    }

    static string MakeClip(string clipName, string[] frames, float fps, bool loop)
    {
        string path = Dir + clipName + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool created = clip == null;
        if (created) clip = new AnimationClip();
        clip.frameRate = fps;
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + frames[i] + ".png") };
        // 마지막 장이 한 칸 동안 보이도록 끝에 한 번 더
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = keys[frames.Length - 1].value };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        AnimationClipSettings cs = AnimationUtility.GetAnimationClipSettings(clip);
        cs.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, cs);
        if (created) AssetDatabase.CreateAsset(clip, path);
        else EditorUtility.SetDirty(clip);
        foreach (ObjectReferenceKeyframe k in keys) if (k.value == null) return clipName + ": 그림 빠짐!\n";
        return clipName + ": " + frames.Length + "장, 초당 " + fps.ToString("0.#") + "장" + (loop ? " (반복)" : "") + "\n";
    }
}
