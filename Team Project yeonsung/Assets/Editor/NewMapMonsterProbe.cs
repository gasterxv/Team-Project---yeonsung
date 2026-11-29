using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// 테스트용 기록 도구 (게임에는 영향 없음): Play 중 몬스터 상태 변화, 몬스터 공격 판정(공격 상자·몸통박치기)이
// 플레이어와 겹쳤는지, 플레이어 체력이 실제로 줄었는지를 Editor.log에 "[몬스터 기록]"으로 적습니다.
// 메뉴: Tools > 새맵 > 테스트 이동 > 몬스터 기록 켜기·끄기
public static class NewMapMonsterProbe
{
    static bool on;
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    class BoxInfo { public int hpAtSpawn; public bool overlapped; public string flagsAtOverlap = ""; public string owner; public float spawnTime; }
    static readonly Dictionary<int, BoxInfo> boxes = new Dictionary<int, BoxInfo>();
    static readonly Dictionary<int, EnemyBase.MonsterState> states = new Dictionary<int, EnemyBase.MonsterState>();
    static readonly Dictionary<int, float> stateSince = new Dictionary<int, float>();
    static readonly Dictionary<int, bool> touchedInAttack = new Dictionary<int, bool>();
    static readonly Dictionary<int, int> hpAtAttack = new Dictionary<int, int>();
    static int lastHp = -1;
    static string lastPlayerState = "";
    static string lastBossState = "";
    static float nextBossLog;
    static bool god;

    [MenuItem("Tools/새맵/테스트 이동/시험용 플레이어 무적 켜기·끄기")]
    static void ToggleGod() { god = !god; Debug.Log("[몬스터 기록] 시험용 무적 " + (god ? "켬" : "끔")); }
    static readonly Dictionary<int, string> sprites = new Dictionary<int, string>();

    [MenuItem("Tools/새맵/테스트 이동/몬스터 기록 켜기·끄기")]
    static void Toggle()
    {
        on = !on;
        boxes.Clear(); states.Clear(); stateSince.Clear(); touchedInAttack.Clear(); hpAtAttack.Clear(); lastHp = -1;
        EditorApplication.update -= Tick;
        if (on) EditorApplication.update += Tick;
        Debug.Log("[몬스터 기록] " + (on ? "켬" : "끔"));
    }

    // 플레이어 공격이 몬스터 피격 센서에 닿았을 때와 같은 함수(NotifyPlayerAttack)로 가장 가까운 몬스터를 한 대 때림
    [MenuItem("Tools/새맵/테스트 이동/가장 가까운 몬스터 한 대 때리기 (10)")]
    static void HitNearest()
    {
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        if (p == null) return;
        EnemyBase best = null; float bd = float.MaxValue;
        foreach (EnemyBase e in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (e.IsDead) continue;
            float d = Vector2.Distance(e.transform.position, p.transform.position);
            if (d < bd) { bd = d; best = e; }
        }
        if (best == null) return;
        best.NotifyPlayerAttack(10);
        Debug.Log($"[몬스터 기록] {Time.time:0.00} 시험 타격: {best.name}#{best.GetInstanceID()} (거리 {bd:0.0}) → 상태 {best.CurrentState}");
    }

    // 보스 한 대 때리기 (플레이어 공격과 같은 함수). 3번 맞으면 보스가 전투를 시작함
    [MenuItem("Tools/새맵/테스트 이동/보스 한 대 때리기 (10)")]
    static void HitBoss()
    {
        BossController b = Object.FindFirstObjectByType<BossController>();
        if (b == null) { Debug.Log("[몬스터 기록] 보스 없음"); return; }
        b.NotifyPlayerAttack(10);
        Debug.Log($"[몬스터 기록] {Time.time:0.00} 시험: 보스 타격 → 상태 {b.CurrentState}, 체력 {b.CurrentHP}");
    }

    // Temp/teleport.txt 위치에서 가장 가까운 움직이는 발판 위로 플레이어를 옮김
    [MenuItem("Tools/새맵/테스트 이동/가까운 움직이는 발판 위로 (Temp-teleport.txt)")]
    static void OntoMovingPlatform()
    {
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Temp", "teleport.txt");
        if (p == null || !System.IO.File.Exists(file)) return;
        string[] v = System.IO.File.ReadAllText(file).Trim().Split(' ');
        Vector2 want = new Vector2(float.Parse(v[0]), float.Parse(v[1]));
        float above = v.Length >= 3 ? float.Parse(v[2]) : 0.3f;   // 세 번째 값: 발판 윗면에서 얼마나 위에 놓을지 (기본 0.3 = 바로 위에 섬)
        Collider2D best = null; float bd = float.MaxValue;
        foreach (MovingPlatform m in Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None))
        {
            Collider2D c = m.GetComponent<Collider2D>();
            if (c == null) continue;
            float d = Vector2.Distance(c.bounds.center, want);
            if (d < bd) { bd = d; best = c; }
        }
        if (best == null) return;
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        Vector2 to = new Vector2(best.bounds.center.x, best.bounds.max.y + above);
        if (rb != null) { rb.position = to; rb.linearVelocity = Vector2.zero; }
        p.transform.position = to;
        Debug.Log($"[몬스터 기록] {Time.time:0.00} 시험: 움직이는 발판 '{best.name}' 위로 ({to.x:0.0}, {to.y:0.0})");
    }

    // 움직이는 발판 위(Temp/teleport.txt의 세 번째 값 높이)에 놓고 0.12초 뒤 C — 발판 위에서 C를 쓴 상황을 정확한 타이밍으로 재현
    static float specialAt = -1f;
    [MenuItem("Tools/새맵/테스트 이동/움직이는 발판 위에서 C 시험")]
    static void PlatformDiveTest()
    {
        OntoMovingPlatform();
        specialAt = Time.time + 0.12f;
        EditorApplication.update -= SpecialTick;
        EditorApplication.update += SpecialTick;
    }
    static void SpecialTick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= SpecialTick; return; }
        if (specialAt >= 0f && Time.time >= specialAt) { specialAt = -1f; EditorApplication.update -= SpecialTick; StartSpecial(); }
    }

    // 때리고 잠깐 뒤 일시정지 (짧은 피격 이펙트를 화면으로 확인하려고). 다시 움직이려면 '일시정지 풀기'
    static float pauseAt = -1f;
    [MenuItem("Tools/새맵/테스트 이동/가장 가까운 몬스터 때리고 0.06초 뒤 멈춤")]
    static void HitAndPause()
    {
        HitNearest();
        pauseAt = Time.time + 0.06f;
        EditorApplication.update -= PauseTick;
        EditorApplication.update += PauseTick;
    }
    static void PauseTick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= PauseTick; return; }
        if (pauseAt >= 0f && Time.time >= pauseAt) { EditorApplication.isPaused = true; pauseAt = -1f; EditorApplication.update -= PauseTick; }
    }
    [MenuItem("Tools/새맵/테스트 이동/일시정지 풀기")]
    static void Unpause() { EditorApplication.isPaused = false; }

    // F 키와 같은 함수(HealPotionUse)로 회복 캡슐 사용
    [MenuItem("Tools/새맵/테스트 이동/회복 캡슐 사용 (F와 같음)")]
    static void UseCapsule()
    {
        foreach (NanoCapsuleUse n in Object.FindObjectsByType<NanoCapsuleUse>(FindObjectsSortMode.None))
            if (n.isActiveAndEnabled) { n.HealPotionUse(); Debug.Log($"[몬스터 기록] {Time.time:0.00} 시험: 회복 캡슐 사용 ({n.name})"); }
    }

    // C 키와 같은 함수(TryStartSpecialAttack)로 특수공격 시작 (공중에 있을 때만 됨)
    [MenuItem("Tools/새맵/테스트 이동/특수공격 시작 (C와 같음)")]
    static void StartSpecial()
    {
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        if (p == null) return;
        MethodInfo m = typeof(PlayerController).GetMethod("TryStartSpecialAttack", F);
        m?.Invoke(p, null);
        Debug.Log($"[몬스터 기록] {Time.time:0.00} 시험: 특수공격 시작 요청");
    }

    static string Flags(PlayerController p)
    {
        object kb = typeof(PlayerController).GetField("isKnockedBack", F)?.GetValue(p);
        object si = typeof(PlayerController).GetField("isSpecialInvincible", F)?.GetValue(p);
        object hi = typeof(PlayerController).GetField("isHitInvincible", F)?.GetValue(p);
        object da = typeof(PlayerController).GetField("isDashing", F)?.GetValue(p);
        return "넉백=" + kb + " 특수무적=" + si + " 피격무적=" + hi + " 대쉬=" + da;
    }

    static bool Overlaps(Collider2D a, PlayerController p)
    {
        foreach (Collider2D c in p.GetComponentsInChildren<Collider2D>())
        {
            if (c.isTrigger || !c.enabled) continue;
            ColliderDistance2D d = a.Distance(c);
            if (d.isValid && d.distance <= 0.02f) return true;
        }
        return false;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        if (p == null) return;
        float t = Time.time;
        if (lastHp >= 0 && p.CurrentHealth != lastHp)
            Debug.Log($"[몬스터 기록] {t:0.00} 플레이어 체력 {lastHp} → {p.CurrentHealth}");
        lastHp = p.CurrentHealth;

        // 플레이어 무적·특수공격 상태와 회복 캡슐 상태가 바뀌면 기록 (웨이브 후 회복 안 됨 / 피 안 닳음 원인 찾기)
        string pstate = "체력=" + p.CurrentHealth + " 죽음=" + p.IsDead + " " + Flags(p)
            + " 특수공격중=" + typeof(PlayerController).GetField("isSpecialAttacking", F)?.GetValue(p)
            + " 단계=" + typeof(PlayerController).GetField("specialPhase", F)?.GetValue(p)
            + " 플레이어켜짐=" + p.isActiveAndEnabled + " 시간배율=" + Time.timeScale;
        foreach (NanoCapsuleUse n in Object.FindObjectsByType<NanoCapsuleUse>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            pstate += $" | 캡슐[{n.name} 켜짐={n.isActiveAndEnabled} 사용중={typeof(NanoCapsuleUse).GetField("HealPotion", F)?.GetValue(n)} 남음={n.RemainingCount}]";
        if (pstate != lastPlayerState) { Debug.Log($"[몬스터 기록] {t:0.00} 상태: {pstate}"); lastPlayerState = pstate; }

        // 시험용 무적: 맞아도 체력이 안 줄게 (보스 패턴을 오래 보려고)
        if (god) typeof(PlayerController).GetField("isHitInvincible", F)?.SetValue(p, true);

        // 보스 상태 변화
        BossController boss = Object.FindFirstObjectByType<BossController>();
        if (boss != null)
        {
            string bs = boss.CurrentState + " 체력=" + boss.CurrentHP;
            string st = boss.CurrentState.ToString();
            if (t >= nextBossLog)
            {
                nextBossLog = t + 1f;
                object body = typeof(BossController).GetField("bodySensor", F)?.GetValue(boss);
                object p1 = typeof(BossController).GetField("pattern1Sensor", F)?.GetValue(boss);
                Rigidbody2D brb = boss.GetComponent<Rigidbody2D>();
                object grounded = typeof(BossController).GetMethod("IsGrounded", F)?.Invoke(boss, null);
                Collider2D pcol = typeof(BossController).GetField("playerBodyCollider", F)?.GetValue(boss) as Collider2D;
                Transform gc = typeof(BossController).GetField("groundCheck", F)?.GetValue(boss) as Transform;
                Debug.Log($"[몬스터 기록] {t:0.00}   보스 땅={grounded} 땅확인점={(gc != null ? gc.position.ToString("F2") : "-")} 보는플레이어={(pcol != null ? pcol.name + " x " + pcol.bounds.center.x.ToString("F1") + " 켜짐=" + pcol.isActiveAndEnabled : "없음")}");
                Debug.Log($"[몬스터 기록] {t:0.00}   보스 {st} 위치 {boss.transform.position.x:0.0},{boss.transform.position.y:0.0} 속도 {(brb != null ? brb.linearVelocity.ToString("F1") : "-")} 돌진바닥={(body as BossSensor)?.IsTouchingDashFloor} 패턴1범위에플레이어={(p1 as BossSensor)?.HasPlayer} 방향={boss.FacingDirection}");
            }
            if (st != lastBossState)
            {
                Debug.Log($"[몬스터 기록] {t:0.00} 보스 {lastBossState} → {bs} 위치 {boss.transform.position.x:0.0},{boss.transform.position.y:0.0}");
                lastBossState = st;
            }
        }

        // 몬스터 상태 변화
        foreach (EnemyBase e in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            int id = e.GetInstanceID();
            EnemyBase.MonsterState s = e.CurrentState;
            if (!states.TryGetValue(id, out EnemyBase.MonsterState prev) || prev != s)
            {
                string held = stateSince.TryGetValue(id, out float since) ? $" (앞 상태 {t - since:0.00}초)" : "";
                Debug.Log($"[몬스터 기록] {t:0.00} {e.GetType().Name}#{id} {prev} → {s}{held} 위치 {e.transform.position.x:0.0},{e.transform.position.y:0.0}");
                // 간염 몸통박치기 결과
                if (e is JabMob2 && prev == EnemyBase.MonsterState.Attack && states.ContainsKey(id))
                    Debug.Log($"[몬스터 기록]   간염 박치기 끝: 몸 닿음={(touchedInAttack.TryGetValue(id, out bool tc) && tc)}, 체력 {(hpAtAttack.TryGetValue(id, out int h0) ? h0 : -1)} → {p.CurrentHealth}");
                if (e is JabMob2 && s == EnemyBase.MonsterState.Attack) { touchedInAttack[id] = false; hpAtAttack[id] = p.CurrentHealth; }
                states[id] = s; stateSince[id] = t;
            }
            else if (s == EnemyBase.MonsterState.GetDamage && t - stateSince[id] > 3f && t - stateSince[id] < 3.1f)
                Debug.Log($"[몬스터 기록] {t:0.00} {e.GetType().Name}#{id} 피격 상태로 3초째 멈춰 있음!");
            // 뎅기 공격 중 보이는 그림 순서 (돌아오는 모션 확인용)
            if (e is JabMob1)
            {
                SpriteRenderer sr = e.GetComponentInChildren<SpriteRenderer>();
                string sp = sr != null && sr.sprite != null ? sr.sprite.name : "-";
                if (!sprites.TryGetValue(id, out string ps) || ps != sp)
                {
                    sprites[id] = sp;
                    if (s == EnemyBase.MonsterState.Attack || (ps != null && ps.Contains("attack")))
                        Debug.Log($"[몬스터 기록] {t:0.00}   뎅기#{id} 그림 {sp} (상태 {s}, 이 상태 {t - stateSince[id]:0.00}초째)");
                }
            }
            if (e is JabMob2 && s == EnemyBase.MonsterState.Attack)
            {
                Collider2D body = typeof(JabMob2).GetField("attackBodyCollider", F)?.GetValue(e) as Collider2D;
                if (body != null && Overlaps(body, p) && !touchedInAttack[id])
                {
                    touchedInAttack[id] = true;
                    Debug.Log($"[몬스터 기록] {t:0.00}   간염 몸이 플레이어에 닿음. 체력 {p.CurrentHealth} {Flags(p)}");
                }
            }
        }

        // 뎅기 공격 상자
        HashSet<int> alive = new HashSet<int>();
        foreach (EnemyHitbox hb in Object.FindObjectsByType<EnemyHitbox>(FindObjectsSortMode.None))
        {
            if (!hb.gameObject.activeInHierarchy) continue;
            int id = hb.GetInstanceID();
            alive.Add(id);
            Collider2D c = hb.GetComponent<Collider2D>();
            if (!boxes.TryGetValue(id, out BoxInfo info))
            {
                EnemyBase owner = typeof(EnemyHitbox).GetField("owner", F)?.GetValue(hb) as EnemyBase;
                info = new BoxInfo { hpAtSpawn = p.CurrentHealth, owner = owner != null ? owner.name + "#" + owner.GetInstanceID() : "없음", spawnTime = t };
                boxes[id] = info;
                Bounds b = c != null ? c.bounds : new Bounds(hb.transform.position, Vector3.zero);
                Debug.Log($"[몬스터 기록] {t:0.00} 공격 상자 생김 ({info.owner}) 범위 x {b.min.x:0.00}~{b.max.x:0.00} y {b.min.y:0.00}~{b.max.y:0.00} / 플레이어 x {p.transform.position.x:0.00} y {p.transform.position.y:0.00}");
            }
            if (c != null && !info.overlapped && Overlaps(c, p))
            {
                info.overlapped = true;
                info.flagsAtOverlap = Flags(p);
                Debug.Log($"[몬스터 기록] {t:0.00}   공격 상자가 플레이어에 닿음. 체력 {p.CurrentHealth} {info.flagsAtOverlap}");
            }
        }
        List<int> gone = new List<int>();
        foreach (var kv in boxes) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
        foreach (int id in gone)
        {
            BoxInfo i = boxes[id];
            Debug.Log($"[몬스터 기록] {t:0.00} 공격 상자 사라짐 ({i.owner}, {t - i.spawnTime:0.00}초): 닿음={i.overlapped}, 체력 {i.hpAtSpawn} → {p.CurrentHealth}" +
                      (i.overlapped && p.CurrentHealth >= i.hpAtSpawn ? "  ← 닿았는데 체력 안 줄음! " + i.flagsAtOverlap : ""));
            boxes.Remove(id);
        }
    }
}
