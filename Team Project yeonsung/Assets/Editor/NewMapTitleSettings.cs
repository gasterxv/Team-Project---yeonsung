using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// [11-30] 타이틀 SETTING 버튼 + 설정창. 메뉴: Tools > 새맵 > 33. 타이틀 설정 버튼·설정창 (Title 씬을 열고 누름, 여러 번 눌러도 같은 결과)
//   SETTING 버튼: QUIT 버튼을 복사해서 그림만 Setting.png로, GAME START와 QUIT 사이 빈자리에. 누르면 TitleMenu.OnSetting
//   설정창: '설정창' 오브젝트(SettingsWindow, 처음엔 꺼짐)를 만들고 TitleMenu.settingPanel에 연결 → OnSetting이 켜고 끔
//   그림: Assets/Map/NewMapArt/UI/설정창/ (작가님 설정창.zip + UI.zip의 나가기 버튼)
public static class NewMapTitleSettings
{
    const string Dir = "Assets/Map/NewMapArt/UI/설정창/";

    [MenuItem("Tools/새맵/33. 타이틀 설정 버튼·설정창")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "Title")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 Title 씬을 연 다음 눌러 주세요.", "확인");
            return;
        }
        TitleMenu menu = Object.FindFirstObjectByType<TitleMenu>(FindObjectsInactive.Include);
        GameObject quit = GameObject.Find("Quit 버튼");
        if (menu == null || quit == null) { Debug.LogWarning("[새맵] TitleMenu나 'Quit 버튼'을 못 찾았어요."); return; }

        // ---------- SETTING 버튼 ----------
        Transform parent = quit.transform.parent;
        Transform existing = parent.Find("Setting 버튼");
        GameObject setting = existing != null ? existing.gameObject : Object.Instantiate(quit, parent);
        if (existing == null) Undo.RegisterCreatedObjectUndo(setting, "SETTING 버튼");
        setting.name = "Setting 버튼";
        Transform start = parent.Find("Game Start 버튼");
        if (start != null) setting.transform.SetSiblingIndex(start.GetSiblingIndex() + 1);

        RectTransform r = (RectTransform)setting.transform;
        Undo.RecordObject(r, "SETTING 버튼");
        // [12-01] 사용자 시안 위치로 (가운데 높이 648·779·908) + 빛 번짐이 잘리지 않게 여백을 넣은 사본 그림
        r.anchoredPosition = new Vector2(160f, -715.5f);     // 12-01 사용자가 직접 맞춘 위치
        r.sizeDelta = new Vector2(415.2f, 163.2f);       // 여백 사본 346×136 × 1.2 (비율 그대로). Quit_여백.png도 같은 틀로 다시 만들어 Quit 버튼도 같은 크기·같은 x

        Image img = setting.GetComponent<Image>();
        Sprite settingSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Map/NewMapArt/UI/타이틀버튼/Setting_여백.png");   // 원본 Resources/image/UI/Setting.png는 그대로
        if (img != null && settingSprite != null) { Undo.RecordObject(img, "SETTING 버튼"); img.sprite = settingSprite; img.preserveAspect = true; }
        Text label = setting.GetComponentInChildren<Text>(true);
        if (label != null) { Undo.RecordObject(label, "SETTING 버튼"); label.text = "Setting"; }

        // [12-01 버그 수정] QUIT 버튼을 복사하면서 팀원 QuitButton(누르면 게임 종료)까지 따라와서 SETTING을 누르면 게임이 꺼졌음 → 떼어 냄
        foreach (QuitButton q in setting.GetComponents<QuitButton>()) Undo.DestroyObjectImmediate(q);

        Button button = setting.GetComponent<Button>();
        Undo.RecordObject(button, "SETTING 버튼");
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, menu.OnSetting);

        // ---------- 설정창 ----------
        GameObject win = null;
        foreach (SettingsWindow sw in Object.FindObjectsByType<SettingsWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { win = sw.gameObject; break; }
        if (win == null)
        {
            win = new GameObject("설정창", typeof(RectTransform), typeof(SettingsWindow));
            Undo.RegisterCreatedObjectUndo(win, "설정창");
        }
        SettingsWindow w = win.GetComponent<SettingsWindow>();
        Undo.RecordObject(w, "설정창 그림");
        w.panelSprite = LoadSprite(Dir + "설정창.png");
        w.barEmptySprite = LoadSprite(Dir + "조절바_비움.png");
        w.barFillSprite = LoadSprite(Dir + "조절바_채움.png");
        w.knobSprite = LoadSprite(Dir + "조절버튼.png");
        w.exitSprite = LoadSprite(Dir + "나가기-1.png");
        w.exitHoverSprite = LoadSprite(Dir + "나가기-2.png");
        win.SetActive(false);

        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("settingPanel").objectReferenceValue = win;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 타이틀 SETTING 버튼·설정창 연결 끝 (Title 씬 저장함)");
    }

    // 시험용 (Play 중): SETTING 버튼을 누른 것과 같게 (TitleMenu.OnSetting)
    [MenuItem("Tools/새맵/테스트 이동/설정창 열기·닫기 (시험)")]
    static void ToggleForTest()
    {
        TitleMenu m = Object.FindFirstObjectByType<TitleMenu>();
        if (m != null) m.OnSetting();
        foreach (SettingsWindow sw in Object.FindObjectsByType<SettingsWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Debug.Log("[새맵 테스트] 설정창 켜짐=" + sw.gameObject.activeSelf + " 볼륨 마스터 " + GameAudioSettings.Master + " BGM " + GameAudioSettings.Bgm + " SFX " + GameAudioSettings.Sfx + " / 전체 소리 " + AudioListener.volume);
    }

    // 시험용 (Play 중): SETTING 버튼 가운데를 누르면 무엇이 맞는지 적기 (클릭이 다른 것에 막히는지 확인)
    [MenuItem("Tools/새맵/테스트 이동/SETTING 버튼 위 클릭 대상 적기 (시험)")]
    static void ProbeClick()
    {
        GameObject b = GameObject.Find("Setting 버튼");
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (b == null || es == null) { Debug.Log("[새맵 테스트] 버튼 " + (b != null) + " EventSystem " + (es != null)); return; }
        Vector3[] c = new Vector3[4];
        ((RectTransform)b.transform).GetWorldCorners(c);
        Vector2 p = (c[0] + c[2]) * 0.5f;
        var data = new UnityEngine.EventSystems.PointerEventData(es) { position = p };
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(data, hits);
        string s = "[새맵 테스트] 화면 " + p + " 클릭 대상 (위에서부터), 입력 모듈 " + (es.currentInputModule != null ? es.currentInputModule.GetType().Name : "없음") + ":";
        foreach (var h in hits) s += "\n  " + h.gameObject.name + " (" + h.module.GetType().Name + ")";
        Debug.Log(s);
    }

    // 시험용 (Play 중): 게임이 보는 마우스 위치와 그 자리 UI 적기
    [MenuItem("Tools/새맵/테스트 이동/마우스 위치·아래 UI 적기 (시험)")]
    static void ProbeMouse()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        Vector2 p = UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
        string s = "[새맵 테스트] 마우스 " + p + " (옛 입력 " + (Vector2)Input.mousePosition + ") 화면 " + Screen.width + "x" + Screen.height + ":";
        if (es != null)
        {
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = p }, hits);
            foreach (var h in hits) s += "\n  " + h.gameObject.name;
        }
        GameObject b = GameObject.Find("Setting 버튼");
        if (b != null) { Vector3[] c = new Vector3[4]; ((RectTransform)b.transform).GetWorldCorners(c); s += "\n  (SETTING 버튼 범위 " + (Vector2)c[0] + " ~ " + (Vector2)c[2] + ")"; }
        Debug.Log(s);
    }

    [MenuItem("Tools/새맵/테스트 이동/마우스 위치·아래 UI 적기 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/SETTING 버튼 위 클릭 대상 적기 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/설정창 열기·닫기 (시험)", true)]
    static bool OnlyInPlay() { return EditorApplication.isPlaying; }

    static Sprite LoadSprite(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("[새맵] 그림 없음: " + path); return null; }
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
