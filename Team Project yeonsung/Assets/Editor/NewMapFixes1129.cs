using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 11-29 사용자 요청 모음. 메뉴: Tools > 새맵 > 17. 11-29 요청 (발판·혈류·매복·몬스터 피격) — 여러 번 눌러도 같은 결과
// ① 밟으면 깜빡이며 사라지는 발판: 사라지기까지 1초 → 0.6초
// ② 혈류 위 무너지는 계단(사진 3): 가운데 발판 끄고, 첫 번째를 왼쪽(x 133.5~136.5)으로, 세 번째를 혈류 끝(x 149.9~151.9)·같은 높이로
//    → 첫 번째에서 세 번째(간격 13.4칸)는 점프만으론 못 가고 점프+대쉬로 감. 첫 번째 자리와 겹치는 가로 셔틀 혈소판은 끔
// ③ 혈류: 몬스터 몸이 닿으면 죽음 (BloodKillsMonsters)
// ④ 위쪽 혈류 복도(사진 2): 2번 혈소판에 간염, 3번 혈소판에 뎅기 — 가까이 가면 나타남(매복), 발판과 같이 움직임
// ⑤ 뎅기·간염 프리팹: 맞을 때 빨갛게 반짝 + 피격 이펙트 (MonsterHitFeedback)
// 블록을 옮겼으니 실행 뒤 메뉴 10(오브젝트 그림)을 다시 누름 (이 메뉴가 자동으로 부름)
public static class NewMapFixes1129
{
    const string DenguePath = "Assets/Prefabs/Enemy/JabMob/DengueMonster.prefab";
    const string HepatitisPath = "Assets/Prefabs/Enemy/JabMob/HepatitisMonster.prefab";
    static readonly List<string> log = new List<string>();

    [MenuItem("Tools/새맵/17. 11-29 요청 (발판·혈류·매복·몬스터 피격)")]
    static void Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        if (root == null) { Debug.LogWarning("[새맵] 새맵_회색상자가 없어요."); return; }
        log.Clear();
        Undo.SetCurrentGroupName("새맵 11-29 요청");
        int group = Undo.GetCurrentGroup();

        FasterBreak(root);
        Stair(root);
        BloodKills(root);
        CorridorAmbush(root);
        PrefabHitFeedback();

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");
        Debug.Log("[새맵] 11-29 요청:\n  " + string.Join("\n  ", log) + "\nCtrl+S로 저장해 주세요.");
    }

    // ---------------- 18. 보스방 (11-29) ----------------
    // 보스방을 조금 키우고(천장 10.8 → 13.5, 오른쪽 벽 197.2 → 199), 적혈구 발판을 작게(폭 3 → 2),
    // 팀원 보스(ThrombusBoss 프리팹, EnemyScenes와 같은 것)와 보스방 장치(BossRoomController·입구/출구 문)를 넣음.
    // 들어오면 문이 닫히고, 보스를 3번 때리면 전투 시작, 보스를 잡으면 문이 열림. 죽으면 보스·발판이 처음으로 (팀원 코드 그대로).
    // 여러 번 눌러도 같은 결과 (이미 있으면 건너뜀). 땅을 바꿨으니 메뉴 9·10을 자동으로 다시 누름
    const string BossPath = "Assets/Prefabs/Enemy/Boss/ThrombusBoss.prefab";

    [MenuItem("Tools/새맵/18. 보스방: 크기·발판·보스 넣기")]
    static void BossRoom()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "메인씬 테스트")
        {
            EditorUtility.DisplayDialog("새맵", "Play를 끄고 '메인씬 테스트' 씬에서 실행해 주세요.", "확인");
            return;
        }
        GameObject root = GameObject.Find("새맵_회색상자");
        if (root == null) return;
        log.Clear();
        Undo.SetCurrentGroupName("새맵 보스방");
        int group = Undo.GetCurrentGroup();

        // 땅: 천장·오른쪽 벽
        Transform ground = root.transform.Find("땅");
        GameObject ceil = FindBlock(ground, 178.3f, 197.2f, 10.8f, 46f) ?? FindBlock(ground, 178.3f, 199f, 13.5f, 46f);
        GameObject wall = FindBlock(ground, 197.2f, 201f, 4f, 46f) ?? FindBlock(ground, 199f, 201f, 4f, 46f);
        if (ceil != null) SetBlock(ceil, 178.3f, 199f, 13.5f, 46f);
        if (wall != null) SetBlock(wall, 199f, 201f, 4f, 46f);
        log.Add("보스방 천장 " + (ceil != null ? "10.8 → 13.5" : "못 찾음") + ", 오른쪽 벽 " + (wall != null ? "197.2 → 199" : "못 찾음"));

        // 발판: 폭 3 → 2 (가운데 그대로), 높이 윗면 3 → 4.6
        // 보스 키가 약 3.4라서 발판 밑면(2.4)에 걸려 돌진이 멈추지 않고 영원히 걸려 있었음 → 밑면 4.0으로 올려 보스가 밑으로 지나가게 (플레이어는 이단 점프로)
        List<BreakablePlatform> plats = new List<BreakablePlatform>();
        foreach (float cx in new[] { 184.5f, 190.5f })
        {
            BreakablePlatform b = FindAt<BreakablePlatform>(root, cx, 3f) ?? FindAt<BreakablePlatform>(root, cx, 4.6f);
            if (b == null) continue;
            PlaceBlock(b.gameObject, cx - 1f, cx + 1f, 4.6f);
            // 11-29 사용자: 보스 패턴(돌진·튕기기)에 방해되면 빼기 → 꺼 둠 (지우지 않음)
            if (b.gameObject.activeSelf) { Undo.RecordObject(b.gameObject, "보스방 발판 끔"); b.gameObject.SetActive(false); }
        }
        log.Add("보스방 적혈구 발판: 꺼 둠 (보스 패턴 방해)");

        // 표시 네모는 그림만 끔 (지우지 않음)
        foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.name != "[보스방 입구 문]" && r.name != "[출구 문]" && r.name != "[보스]") continue;
            if (!r.enabled) continue;
            Undo.RecordObject(r, "표시 끔");
            r.enabled = false;
        }

        Transform br = root.transform.Find("보스방");
        if (br == null)
        {
            GameObject g = new GameObject("보스방");
            Undo.RegisterCreatedObjectUndo(g, "보스방");
            g.transform.SetParent(root.transform, false);
            br = g.transform;

            BossRoomDoor entrance = MakeDoor(br, "보스방 입구 문", 178.3f, 178.7f, 0f, 6f);
            BossRoomDoor exit = MakeDoor(br, "보스방 출구 문", 198.6f, 199f, 0f, 4f);

            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPath);
            GameObject boss = bossPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, br) : null;
            if (boss != null)
            {
                Undo.RegisterCreatedObjectUndo(boss, "보스");
                boss.name = "ThrombusBoss";
                boss.transform.position = new Vector3(192f, 3f, 0f);
                Physics2D.SyncTransforms();
                Collider2D bc = null;
                foreach (Collider2D c in boss.GetComponents<Collider2D>()) if (!c.isTrigger) { bc = c; break; }
                if (bc != null) boss.transform.position += new Vector3(0f, 0.02f - bc.bounds.min.y, 0f);   // 몸 아래가 바닥(0)에 닿게
            }

            GameObject ctrl = new GameObject("보스방 장치 (들어오면 문 닫힘)");
            Undo.RegisterCreatedObjectUndo(ctrl, "보스방 장치");
            ctrl.transform.SetParent(br, false);
            ctrl.transform.position = new Vector3(189f, 6.5f, 0f);
            BoxCollider2D trig = ctrl.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(18f, 13f);   // x 180~198, y 0~13 (입구 문을 지나 완전히 들어왔을 때)
            BossRoomController rc = ctrl.AddComponent<BossRoomController>();
            rc.entranceDoor = entrance;
            rc.exitDoor = exit;
            rc.bossRoot = boss;
            rc.platforms = plats.ToArray();
            log.Add("보스방 장치·입구/출구 문·보스(ThrombusBoss) 넣음" + (boss == null ? " — 보스 프리팹을 못 찾음!" : ""));
        }
        else log.Add("보스방 장치: 이미 있음");
        // 꺼 둔 발판은 보스방 장치가 부활 때 되살리지 않게 목록에서 뺌
        foreach (BossRoomController rc2 in br.GetComponentsInChildren<BossRoomController>(true))
        {
            if (rc2.platforms == null || rc2.platforms.Length == 0) continue;
            Undo.RecordObject(rc2, "보스방 발판 목록");
            rc2.platforms = new BreakablePlatform[0];
        }

        // 돌진 바닥: 보스는 'BoseRoomDashFloor' 태그 바닥을 밟고 있을 때만 돌진(패턴 2)을 함 → 없으면 점프만 반복했음 (11-29)
        // 방 가운데 6칸(185.5~191.5)만 빼고 양쪽 바닥에 둠. 걷기 점프는 착지할 때만 다음 행동을 골라서, 끝 4칸만 있으면 거의 안 밟아 돌진이 드물었음
        // (돌진 바닥에 착지하면 돌진, 가운데서는 플레이어가 가까우면 패턴 1, 체력 절반 이하면 패턴 3)
        foreach (var d in new[] { ("돌진 바닥 (왼쪽)", 178.8f, 185.5f), ("돌진 바닥 (오른쪽)", 191.5f, 198.5f) })
        {
            Transform t = br.Find(d.Item1);
            GameObject g;
            if (t == null)
            {
                g = new GameObject(d.Item1);
                Undo.RegisterCreatedObjectUndo(g, "돌진 바닥");
                g.transform.SetParent(br, false);
                g.tag = "BoseRoomDashFloor";
                g.AddComponent<BoxCollider2D>().isTrigger = true;
            }
            else { g = t.gameObject; Undo.RecordObject(g.transform, "돌진 바닥"); Undo.RecordObject(g.GetComponent<BoxCollider2D>(), "돌진 바닥"); }
            g.transform.position = new Vector3((d.Item2 + d.Item3) * 0.5f, 0.3f, 0f);
            g.GetComponent<BoxCollider2D>().size = new Vector2(d.Item3 - d.Item2, 0.6f);
            log.Add(d.Item1 + ": x " + d.Item2 + "~" + d.Item3);
        }
        // 보스 체력바 (보스전 시작하면 화면 위에)
        if (br.GetComponent<BossHpBar>() == null) { Undo.AddComponent<BossHpBar>(br.gameObject); log.Add("보스 체력바 추가"); }

        // 보스 자리: 오른쪽 발판(x 189.5~191.5)과 안 겹치게 x 194.5, 몸 아래가 바닥(0)에 닿게
        Transform bossT = br.Find("ThrombusBoss");
        if (bossT != null)
        {
            Undo.RecordObject(bossT, "보스 자리");
            bossT.position = new Vector3(194.5f, bossT.position.y, bossT.position.z);
            Physics2D.SyncTransforms();
            foreach (Collider2D c in bossT.GetComponents<Collider2D>())
                if (!c.isTrigger) { bossT.position += new Vector3(0f, 0.02f - c.bounds.min.y, 0f); break; }
            log.Add("보스 자리: x 194.5");
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorApplication.ExecuteMenuItem("Tools/새맵/9. 땅 그림 입히기 (다시 누르면 새로 만듦)");
        EditorApplication.ExecuteMenuItem("Tools/새맵/10. 오브젝트 그림 넣기 (발판·백혈구·감염핵)");
        Debug.Log("[새맵] 보스방:\n  " + string.Join("\n  ", log) + "\nCtrl+S로 저장해 주세요.");
    }

    static GameObject FindBlock(Transform group, float x0, float x1, float y0, float y1)
    {
        if (group == null) return null;
        foreach (BoxCollider2D c in group.GetComponentsInChildren<BoxCollider2D>(true))
        {
            Bounds b = c.bounds;
            if (Mathf.Abs(b.min.x - x0) < 0.05f && Mathf.Abs(b.max.x - x1) < 0.05f && Mathf.Abs(b.min.y - y0) < 0.05f && Mathf.Abs(b.max.y - y1) < 0.05f)
                return c.gameObject;
        }
        return null;
    }

    // 땅 블록 범위 바꾸기 (회색 상자 블록: 위치 = 가운데, 그림 Sliced 크기 = 충돌 크기)
    static void SetBlock(GameObject go, float x0, float x1, float y0, float y1)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Vector3 s = go.transform.lossyScale;
        Undo.RecordObject(go.transform, "땅 크기");
        go.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, go.transform.position.z);
        Vector2 size = new Vector2((x1 - x0) / Mathf.Abs(s.x), (y1 - y0) / Mathf.Abs(s.y));
        if (col != null) { Undo.RecordObject(col, "땅 크기"); col.size = size; col.offset = Vector2.zero; }
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, "땅 크기"); sr.size = size; }
    }

    static BossRoomDoor MakeDoor(Transform parent, string name, float x0, float x1, float y0, float y1)
    {
        GameObject g = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(g, name);
        g.transform.SetParent(parent, false);
        g.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
        g.tag = "BossRoomTacle";   // 보스 돌진이 여기 부딪혀 멈춤
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Map/Square.png");
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(x1 - x0, y1 - y0);
        sr.color = new Color(0.55f, 0.18f, 0.78f, 0.95f);   // 감염된 벽 색 (그림 오면 바꿈)
        sr.sortingOrder = 3;
        BoxCollider2D c = g.AddComponent<BoxCollider2D>();
        c.size = new Vector2(x1 - x0, y1 - y0);
        return g.AddComponent<BossRoomDoor>();
    }

    // ① 밟으면 사라지는 발판
    static void FasterBreak(GameObject root)
    {
        int n = 0;
        foreach (BreakablePlatform b in root.GetComponentsInChildren<BreakablePlatform>(true))
        {
            if (b.breakDelay <= 0.6f) continue;
            Undo.RecordObject(b, "발판 빨리");
            b.breakDelay = 0.6f;
            n++;
        }
        log.Add("밟으면 사라지는 발판 " + n + "개: 0.6초 뒤 사라짐");
    }

    // 윗면 y, 가운데 x로 발판 찾기
    static T FindAt<T>(GameObject root, float cx, float top) where T : Component
    {
        foreach (T c in root.GetComponentsInChildren<T>(true))
        {
            Collider2D col = c.GetComponent<Collider2D>();
            if (col == null) continue;
            Bounds b = col.bounds;
            if (!c.gameObject.activeSelf) b = new Bounds(c.transform.position, ((BoxCollider2D)col).size);   // 꺼진 것은 bounds가 비어 있음
            if (Mathf.Abs(b.center.x - cx) < 0.3f && Mathf.Abs(b.max.y - top) < 0.3f) return c;
        }
        return null;
    }

    static void PlaceBlock(GameObject go, float x0, float x1, float top)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        float h = col != null ? col.size.y : 0.6f;
        Undo.RecordObject(go.transform, "발판 옮김");
        go.transform.position = new Vector3((x0 + x1) * 0.5f, top - h * 0.5f, go.transform.position.z);
        if (col != null) { Undo.RecordObject(col, "발판 크기"); col.size = new Vector2(x1 - x0, h); col.offset = Vector2.zero; }
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) { Undo.RecordObject(sr, "발판 크기"); sr.size = new Vector2(x1 - x0, sr.size.y); }
    }

    // ②
    static void Stair(GameObject root)
    {
        BreakablePlatform first = FindAt<BreakablePlatform>(root, 142.5f, 4.5f) ?? FindAt<BreakablePlatform>(root, 135f, 4.5f);
        BreakablePlatform mid = FindAt<BreakablePlatform>(root, 146f, 3f);
        BreakablePlatform third = FindAt<BreakablePlatform>(root, 149.5f, 1.5f) ?? FindAt<BreakablePlatform>(root, 150.9f, 4.5f);
        MovingPlatform shuttle = FindAt<MovingPlatform>(root, 135f, 4.5f);
        if (first != null) PlaceBlock(first.gameObject, 133.5f, 136.5f, 4.5f);
        if (third != null) PlaceBlock(third.gameObject, 149.9f, 151.9f, 4.5f);
        if (mid != null && mid.gameObject.activeSelf) { Undo.RecordObject(mid.gameObject, "가운데 발판 끔"); mid.gameObject.SetActive(false); }
        if (shuttle != null && shuttle.gameObject.activeSelf) { Undo.RecordObject(shuttle.gameObject, "셔틀 끔"); shuttle.gameObject.SetActive(false); }
        log.Add("무너지는 계단: 첫 번째 " + (first != null ? "x 133.5~136.5" : "못 찾음") + ", 세 번째 " + (third != null ? "x 149.9~151.9" : "못 찾음")
                + ", 가운데 " + (mid != null ? "끔" : "못 찾음(이미 꺼짐?)") + ", 셔틀 혈소판 " + (shuttle != null ? "끔" : "못 찾음(이미 꺼짐?)"));
    }

    // ③
    static void BloodKills(GameObject root)
    {
        int n = 0;
        foreach (BloodFlow b in root.GetComponentsInChildren<BloodFlow>(true))
        {
            if (b.GetComponent<BloodKillsMonsters>() != null) continue;
            Undo.AddComponent<BloodKillsMonsters>(b.gameObject);
            n++;
        }
        log.Add("혈류에 '몬스터도 죽임' 추가: " + n + "개");
    }

    // ④
    static void CorridorAmbush(GameObject root)
    {
        if (root.transform.Find("혈류 복도 매복") != null) { log.Add("혈류 복도 매복: 이미 있음"); return; }
        MovingPlatform p2 = FindAt<MovingPlatform>(root, 127f, 33.5f), p3 = FindAt<MovingPlatform>(root, 137f, 33.5f);
        EnemyBase dengue = AssetDatabase.LoadAssetAtPath<EnemyBase>(DenguePath), hep = AssetDatabase.LoadAssetAtPath<EnemyBase>(HepatitisPath);
        if (p2 == null || p3 == null || dengue == null || hep == null) { log.Add("혈류 복도 매복: 혈소판/프리팹을 못 찾음"); return; }

        MonsterSpot s2 = MakeSpot(p2, hep, "간염"), s3 = MakeSpot(p3, dengue, "뎅기");
        GameObject zone = new GameObject("혈류 복도 매복");
        Undo.RegisterCreatedObjectUndo(zone, "매복 구역");
        zone.transform.SetParent(root.transform, false);
        zone.transform.position = new Vector3(121.5f, 35.75f, 0f);   // 1번 혈소판을 타고 가다 2번에 다가가는 곳 (x 119~124)
        BoxCollider2D box = zone.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(5f, 8.5f);
        AmbushZone az = zone.AddComponent<AmbushZone>();
        az.spots = new[] { s2, s3 };
        az.warnTime = 0.6f;
        az.floorY = 33.5f;
        log.Add("혈류 복도 매복: 2번 혈소판 간염, 3번 혈소판 뎅기 (x 119~124에 들어오면 나타남)");
    }

    static MonsterSpot MakeSpot(MovingPlatform platform, EnemyBase prefab, string kind)
    {
        GameObject g = new GameObject("[매복 몬스터 자리] " + kind + " (혈소판 위)");
        Undo.RegisterCreatedObjectUndo(g, "매복 자리");
        g.transform.SetParent(platform.transform, true);   // 발판의 자식 → 발판과 같이 움직임
        Bounds b = platform.GetComponent<Collider2D>().bounds;
        g.transform.position = new Vector3(b.center.x, b.max.y + 0.9f, 0f);   // 다른 몬스터 자리와 같게 윗면 + 0.9
        MonsterSpot ms = g.AddComponent<MonsterSpot>();
        ms.prefab = prefab;
        ms.waitForAmbush = true;
        ms.ridePlatform = platform;
        return ms;
    }

    // ⑤
    static void PrefabHitFeedback()
    {
        foreach (string path in new[] { DenguePath, HepatitisPath })
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            if (contents.GetComponent<MonsterHitFeedback>() == null) { contents.AddComponent<MonsterHitFeedback>(); changed = true; }
            if (changed) PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            log.Add(System.IO.Path.GetFileNameWithoutExtension(path) + ": 피격 반짝임·이펙트 " + (changed ? "추가" : "이미 있음"));
        }
    }
}
