using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-29: 보스방 출구 → 게임 클리어. 여러 번 눌러도 같은 결과.
// ① 출구 문(감염벽 그림)은 그대로: 보스전 중엔 막고, 보스를 잡으면 녹아 없어짐 (사용자: 감염벽은 있어야 함)
// ② 출구 영역(x 196~201, y 0~4)에 ExitWalkOut: 문이 열린 뒤 들어서면 저절로 오른쪽으로 걸어 나가며 화면이 하얗게 → 팀원 GameClearTrigger로 결과 화면
//    (팀원 GameClearTrigger의 '닿으면 바로 클리어'·F9 시험 키는 끔)
// ③ 출구 통로: 문 자리(문 높이 4칸)부터 오른쪽으로 바닥·천장이 쭉 이어지는 땅 블록 (x 201~CorridorEnd, 끝은 벽)
//    → 땅 그림(메뉴 9)·오브젝트 그림(메뉴 10)을 다시 만듦. 예전 '안 보이는 바닥'은 꺼 둠
// ④ 카메라: 걸어 나갈 때 따라감 (보스전 중엔 닫힌 감염벽이 벽 역할 → 통로가 안 보임). 화면 오른쪽 제한은 통로 끝 벽
public static class NewMapGameClear
{
    const string Name = "게임 클리어 (출구 끝에 닿으면 결과 화면)";
    // 11-30 보스방 가로 1.8배(메뉴 28): 보스방 오른쪽 안쪽 x 199 → 214.9, 오른쪽 벽(출구 문 위) 214.9~215.9, 통로 215.9~252.6
    // 오른쪽 벽 폭 = 출구 감염벽 그림 폭(약 1.04) → 감염벽과 그 위 벽이 일자 (사용자 11-30). 출구 문은 이 벽 가운데(215.2~215.6)
    // (통로 바닥은 보스방이 넓어진 아래 부분까지 덮도록 x 201부터)
    public const float RoomRight = 214.9f, WallRight = 215.9f;
    const float CorridorStart = WallRight, CorridorEnd = 252.6f, FloorStart = 201f, DoorTop = 4f;

    [MenuItem("Tools/새맵/23. 보스방 출구: 걸어 나가며 게임 클리어")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        Transform room = root != null ? root.transform.Find("보스방") : null;
        if (room == null) { Debug.LogWarning("[새맵] 새맵_회색상자/보스방이 없어요. 메뉴 18을 먼저 눌러 주세요."); return; }
        string log = "";

        // ① 출구 문 감염벽 그림 되살리기 (전에 이 메뉴가 꺼 둔 것)
        BossRoomController rc = room.GetComponentInChildren<BossRoomController>(true);
        BossRoomDoor exit = rc != null ? rc.exitDoor : null;
        if (exit != null)
        {
            int n = 0;
            foreach (Transform c in exit.GetComponentsInChildren<Transform>(true))
            {
                if (c == exit.transform || c.gameObject.activeSelf) continue;
                Undo.RecordObject(c.gameObject, "출구 감염벽 그림 켬");
                c.gameObject.SetActive(true);
                n++;
            }
            log += "\n  출구 문 감염벽 그림: " + (n > 0 ? n + "개 다시 켬" : "켜져 있음");
        }
        else log += "\n  !! 출구 문을 못 찾음";

        // ② 출구 영역
        Transform t = room.Find(Name);
        GameObject g;
        if (t != null) g = t.gameObject;
        else
        {
            g = new GameObject(Name);
            Undo.RegisterCreatedObjectUndo(g, "게임 클리어");
            g.transform.SetParent(room, false);
        }
        Undo.RecordObject(g.transform, "게임 클리어 위치");
        g.transform.position = new Vector3((RoomRight - 3f + WallRight) * 0.5f, 2f, 0f);   // 보스방 오른쪽 끝 3칸 ~ 오른쪽 벽 끝

        // (?? 대신 if: 에디터에서 없는 컴포넌트가 '가짜 null'로 와서 ?? 가 안 먹힘)
        BoxCollider2D box = g.GetComponent<BoxCollider2D>();
        if (box == null) box = Undo.AddComponent<BoxCollider2D>(g);
        Undo.RecordObject(box, "게임 클리어 영역");
        box.isTrigger = true;
        box.size = new Vector2(WallRight - (RoomRight - 3f), 4f);   // 출구 문 3칸 앞부터 (걸어 나가는 모습이 보임), y 0~4

        GameClearTrigger clear = g.GetComponent<GameClearTrigger>();
        if (clear == null) clear = Undo.AddComponent<GameClearTrigger>(g);
        Undo.RecordObject(clear, "게임 클리어 설정");
        clear.clearOnPlayerTouch = false;   // 걸어 나가기(ExitWalkOut)가 다 밝아진 뒤 Clear()를 부름
        clear.useTestKey = false;

        ExitWalkOut walk = g.GetComponent<ExitWalkOut>();
        if (walk == null) walk = Undo.AddComponent<ExitWalkOut>(g);
        Undo.RecordObject(walk, "걸어 나가기");
        walk.exitDoor = exit;
        walk.fadeDelay = 1.6f;   // 통로를 약 7칸 걸어 들어간 뒤 밝아지기 시작
        walk.fadeTime = 2.4f;
        log += "\n  출구 영역 x " + (RoomRight - 3f) + "~" + WallRight + ": 보스를 잡은 뒤 들어서면 저절로 걸어 나가며 하얗게 → 결과 화면";

        // 예전 '안 보이는 바닥'은 꺼 둠 (진짜 통로 바닥이 생김)
        Transform ft = g.transform.Find("출구 밖 바닥 (안 보임)");
        if (ft != null && ft.gameObject.activeSelf) { Undo.RecordObject(ft.gameObject, "안 보이는 바닥 끔"); ft.gameObject.SetActive(false); log += "\n  예전 안 보이는 바닥 끔"; }

        // ③ 출구 통로 땅 블록 (보스방 오른쪽 벽 블록을 본떠 만듦 → 같은 레이어·태그·그림 방식)
        GameObject template = BossRoomWall(root);
        if (template == null) { Debug.LogWarning("[새맵] 보스방 오른쪽 벽 블록(문 위)을 못 찾아 통로를 못 만들었어요. 메뉴 28을 먼저 눌러 주세요."); return; }
        // 위아래는 맵 맨 아래(-34)·맨 위(48)까지 채움 → 맵이 오른쪽으로 넓어져도 다른 방(함정 2 B 등)에서 카메라가 빈 곳으로 새지 않음
        Corridor(template, "[출구 통로] 바닥", FloorStart, CorridorEnd, -34f, 0f);
        Corridor(template, "[출구 통로] 천장", CorridorStart, CorridorEnd, DoorTop, 48f);
        Corridor(template, "[출구 통로] 끝 벽", CorridorEnd, CorridorEnd + 4f, -34f, 48f);
        log += "\n  출구 통로: 바닥(윗면 y 0)·천장(아랫면 y " + DoorTop + ") x " + CorridorStart + "~" + CorridorEnd + ", 끝 벽";
        // 통로 빈 공간을 막는 다른 땅 블록이 있으면 알려 줌
        foreach (BoxCollider2D c in template.transform.parent.GetComponentsInChildren<BoxCollider2D>(true))
        {
            if (c.isTrigger || c.name.StartsWith("[출구 통로]")) continue;
            Bounds b = c.bounds;
            if (b.max.x > RoomRight + 0.05f && b.min.x < CorridorEnd && b.max.y > 0.05f && b.min.y < DoorTop - 0.05f)
                log += "\n  !! 통로를 막는 땅 블록: " + c.name + " x " + b.min.x.ToString("0.##") + "~" + b.max.x.ToString("0.##") + " y " + b.min.y.ToString("0.##") + "~" + b.max.y.ToString("0.##");
        }

        // ④ 카메라: 오른쪽 제한 없앰 (통로 끝 벽이 막음)
        Camera cam = Camera.main;
        CameraAirClamp clamp = cam != null ? cam.GetComponent<CameraAirClamp>() : null;
        if (clamp != null)
        {
            Undo.RecordObject(clamp, "카메라 오른쪽 끝");
            clamp.rightEdge = float.PositiveInfinity;
            log += "\n  카메라: 걸어 나갈 때 통로를 따라감 (오른쪽 제한 없음, 통로 끝 벽까지)";
        }
        else log += "\n  !! 카메라(CameraAirClamp)를 못 찾음";
        // 팀원 CameraFollow의 이동 범위(씬 값, 코드는 그대로)가 예전 맵 끝(오른쪽 203.5)이라 통로를 못 따라갔음 → 통로 끝 벽까지
        CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null && follow.useBounds && follow.boundsMax.x < CorridorEnd + 5.5f)
        {
            Undo.RecordObject(follow, "카메라 범위");
            follow.boundsMax = new Vector2(CorridorEnd + 5.5f, follow.boundsMax.y);
            log += "\n  카메라 따라가기 범위 오른쪽 끝 → x " + follow.boundsMax.x;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[새맵] 보스방 출구:" + log);
        // 땅이 바뀌었으니 땅 그림·오브젝트 그림 다시 (다른 메뉴들과 같은 방식)
        Physics2D.SyncTransforms();   // 옮긴 블록의 충돌 범위를 먼저 갱신 (안 하면 땅 그림이 옮기기 전 자리로 그려짐 — 11-30)
        EditorApplication.ExecuteMenuItem("Tools/새맵/9. 땅 그림 입히기 (다시 누르면 새로 만듦)");
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");
        Debug.Log("[새맵] 보스방 출구: 땅 그림 다시 만듦. Ctrl+S로 저장해 주세요.");
    }

    static void Corridor(GameObject template, string name, float x0, float x1, float y0, float y1)
    {
        Transform parent = template.transform.parent;
        Transform t = parent.Find(name);
        GameObject go;
        if (t != null) go = t.gameObject;
        else
        {
            go = Object.Instantiate(template, parent);
            go.name = name;
            Undo.RegisterCreatedObjectUndo(go, name);
        }
        if (!go.activeSelf) { Undo.RecordObject(go, name); go.SetActive(true); }
        // 블록 범위 맞추기 (위치 = 가운데, 충돌·그림 크기 = 범위) — NewMapFixes1129.SetBlock과 같은 방식
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Vector3 s = go.transform.lossyScale;
        Undo.RecordObject(go.transform, name);
        go.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, go.transform.position.z);
        Vector2 size = new Vector2((x1 - x0) / Mathf.Abs(s.x), (y1 - y0) / Mathf.Abs(s.y));
        if (col != null) { Undo.RecordObject(col, name); col.size = size; col.offset = Vector2.zero; }
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, name); sr.size = size; }
    }

    // 시험용 (Play 중): 보스에게 큰 피해를 줘서 바로 처치 → 진짜 죽음 처리·출구 열림을 거침
    [MenuItem("Tools/새맵/테스트 이동/보스 바로 처치 (시험)")]
    static void KillBoss()
    {
        int n = 0;
        foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None)) { b.TakeDamage(99999); n++; }   // 파일 이름은 ThrombusBoss.cs
        Debug.Log("[새맵 테스트] 보스 " + n + "마리에 큰 피해");
    }

    // 시험용 (Play 중): 보스에게 최대 체력의 20% 피해 (체력바 연출 확인)
    [MenuItem("Tools/새맵/테스트 이동/보스 체력 20% 깎기 (시험)")]
    static void HurtBoss()
    {
        var max = typeof(BossController).GetField("maxHP", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
            b.TakeDamage(Mathf.Max(1, (int)((max != null ? (int)max.GetValue(b) : 600) * 0.2f)));
    }

    // 시험용 (Play 중): 20% 깎고 0.05·0.3·0.8초 뒤 화면을 Temp/hpshot_번호_순서.png로 저장 (체력바 연출 사진)
    static int shotRound;
    static float shotStart;
    static int shotNext;
    static readonly float[] HitTimes = { 0.03f, 0.15f, 0.5f, 1.2f };
    static readonly float[] BounceTimes = { 0.6f, 1.2f, 1.8f, 2.6f, 3.4f, 4.4f, 5.6f, 7f, 8.5f };
    static float[] ShotTimes = HitTimes;
    [MenuItem("Tools/새맵/테스트 이동/보스 맞히고 화면 찍기 (시험)")]
    static void HurtBossShots()
    {
        HurtBoss();
        StartShots(HitTimes);
    }

    // 시험용 (Play 중): 보스 벽 튕기기(패턴 3)를 바로 시작하고 여러 번 화면을 찍음 (Temp/hpshot_번호_순서.png)
    [MenuItem("Tools/새맵/테스트 이동/보스 벽 튕기기 바로 + 화면 찍기 (시험)")]
    static void BounceShots()
    {
        var change = typeof(BossController).GetMethod("ChangeState", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
            if (change != null) change.Invoke(b, new object[] { BossController.BossState.Pattern3 });
        StartShots(BounceTimes);
    }

    // 시험용 (Play 중): 지금 게임 화면을 원래 크기로 Temp/shot.png에 저장
    [MenuItem("Tools/새맵/테스트 이동/게임 화면 찍기 (Temp-shot.png)")]
    static void Shot() { ScreenCapture.CaptureScreenshot("Temp/shot.png"); }

    // 시험용 (Play 중): 0.12초마다 16장 (Temp/seq_00~15.png) — 움직임 확인용
    static int seqLeft; static float seqNext; static int seqIndex;
    [MenuItem("Tools/새맵/테스트 이동/게임 화면 연속 찍기 (Temp-seq)")]
    static void Seq()
    {
        seqLeft = 16; seqIndex = 0; seqNext = 0f;
        EditorApplication.update -= SeqTick;
        EditorApplication.update += SeqTick;
    }
    static void SeqTick()
    {
        if (!EditorApplication.isPlaying || seqLeft <= 0) { EditorApplication.update -= SeqTick; return; }
        if (Time.realtimeSinceStartup < seqNext) return;
        seqNext = Time.realtimeSinceStartup + 0.12f;
        ScreenCapture.CaptureScreenshot("Temp/seq_" + seqIndex.ToString("00") + ".png");
        seqIndex++; seqLeft--;
    }

    // 시험용 (Play 중): 보스 체력·위치를 콘솔에 적기
    [MenuItem("Tools/새맵/테스트 이동/보스 체력 적기 (시험)")]
    static void LogBossHp()
    {
        foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
            Debug.Log("[새맵 테스트] 보스 체력 " + b.CurrentHP + " 상태 " + b.CurrentState + " 위치 " + b.transform.position.ToString("0.#"));
    }

    // 시험용 (Play 중): C 낙하공격 판정 하나를 보스 몸 한가운데에 놓고 0.3초 뒤 체력이 얼마 줄었는지 적기 (두 번 맞는지 확인)
    static BossController probeBoss; static int probeHpBefore; static float probeEnd; static GameObject probeHit;
    [MenuItem("Tools/새맵/테스트 이동/보스에 C 판정 한 번 (시험)")]
    static void ProbeCHit()
    {
        probeBoss = Object.FindFirstObjectByType<BossController>();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/PlayerFallingAttack.prefab");
        if (probeBoss == null || prefab == null) { Debug.LogWarning("[새맵 테스트] 보스나 C 판정 프리팹이 없음"); return; }
        Collider2D body = null;
        foreach (Collider2D c in probeBoss.GetComponentsInChildren<Collider2D>()) if (!c.isTrigger) { body = c; break; }
        Vector3 at = body != null ? body.bounds.center : probeBoss.transform.position;
        probeHpBefore = probeBoss.CurrentHP;
        probeHit = Object.Instantiate(prefab, at, Quaternion.identity);
        probeHit.transform.localScale = Vector3.one * 3f;   // 보스 몸 충돌 칸 여러 개에 동시에 닿게 크게
        probeEnd = Time.realtimeSinceStartup + 0.3f;
        EditorApplication.update -= ProbeTick;
        EditorApplication.update += ProbeTick;
    }
    static void ProbeTick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= ProbeTick; return; }
        if (Time.realtimeSinceStartup < probeEnd) return;
        EditorApplication.update -= ProbeTick;
        if (probeHit != null) Object.Destroy(probeHit);
        if (probeBoss != null) Debug.Log("[새맵 테스트] C 판정 한 번: 보스 체력 " + probeHpBefore + " → " + probeBoss.CurrentHP + " (줄어든 양 " + (probeHpBefore - probeBoss.CurrentHP) + ")");
    }

    // 시험용: 보스방 근처(x 170~225)에 걸친 큰 그림(가로나 세로 6 이상)을 콘솔에 적기 — 배경이 뭔지 확인
    [MenuItem("Tools/새맵/테스트 이동/보스방 큰 그림 적기 (시험)")]
    static void DumpBossRoomArt()
    {
        var area = new Rect(170f, -10f, 55f, 30f);
        string s = "[새맵 테스트] 보스방 큰 그림:";
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Bounds b = r.bounds;
            if (b.size.x < 2.5f && b.size.y < 2.5f) continue;
            if (b.max.x < 185f || b.min.x > 200f || b.max.y < 2f || b.min.y > 8f) continue;   // 보스방 가운데를 덮는 것만
            string path = r.name; for (Transform t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            s += "\n  " + path + " | x " + b.min.x.ToString("0.#") + "~" + b.max.x.ToString("0.#") + " y " + b.min.y.ToString("0.#") + "~" + b.max.y.ToString("0.#")
                 + " | 순서 " + r.sortingLayerName + "/" + r.sortingOrder + " | z " + r.transform.position.z.ToString("0.#")
                 + (r.GetComponent<ParallaxTile>() != null || r.GetComponentInParent<ParallaxTile>() != null ? " | 따라다님" : "");
        }
        Debug.Log(s);
    }

    static void StartShots(float[] times)
    {
        ShotTimes = times;
        shotRound++;
        shotStart = Time.realtimeSinceStartup;
        shotNext = 0;
        EditorApplication.update -= ShotTick;
        EditorApplication.update += ShotTick;
    }
    static void ShotTick()
    {
        if (!EditorApplication.isPlaying || shotNext >= ShotTimes.Length) { EditorApplication.update -= ShotTick; return; }
        if (Time.realtimeSinceStartup - shotStart < ShotTimes[shotNext]) return;
        ScreenCapture.CaptureScreenshot("Temp/hpshot_" + shotRound + "_" + shotNext + ".png");
        shotNext++;
    }

    [MenuItem("Tools/새맵/테스트 이동/보스 벽 튕기기 바로 + 화면 찍기 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/보스 맞히고 화면 찍기 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/보스 체력 20% 깎기 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/보스 바로 처치 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/플레이어 즉사 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/지금 BGM 적기 (시험)", true)]
    static bool OnlyInPlay() { return EditorApplication.isPlaying; }

    // 시험용: 플레이어를 바로 죽임 (보스전에서 죽었을 때 BGM·초기화 확인)
    [MenuItem("Tools/새맵/테스트 이동/플레이어 즉사 (시험)")]
    static void KillPlayer()
    {
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        if (p != null) { p.KillInstantly(); Debug.Log("[새맵 테스트] 플레이어 즉사"); }
    }

    // 시험용: 지금 나오는 BGM 이름
    [MenuItem("Tools/새맵/테스트 이동/지금 BGM 적기 (시험)")]
    static void LogBgm()
    {
        string s = "[새맵 테스트] 지금 BGM:";
        if (SoundManager.Instance != null)
            foreach (AudioSource a in SoundManager.Instance.GetComponents<AudioSource>())
                if (a.loop && a.clip != null) s += " " + a.clip.name + (a.isPlaying ? "(재생 중)" : "(멈춤)");
        Debug.Log(s);
    }

    // 보스방 오른쪽 벽(출구 문 위) 블록: 메뉴 28이 이름을 붙임. 없으면 예전 자리(x 199~201)
    public static GameObject BossRoomWall(GameObject root)
    {
        Transform ground = root.transform.Find("땅");
        Transform named = ground != null ? ground.Find("[보스방] 오른쪽 벽") : null;
        return named != null ? named.gameObject : GroundAt(root, 200f, DoorTop + 2f);
    }

    static GameObject GroundAt(GameObject root, float x, float y)
    {
        Transform ground = root.transform.Find("땅");
        if (ground == null) return null;
        foreach (BoxCollider2D c in ground.GetComponentsInChildren<BoxCollider2D>(true))
            if (!c.isTrigger && c.bounds.Contains(new Vector3(x, y, c.bounds.center.z))) return c.gameObject;
        return null;
    }
}
