using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// [12-09] 보스 2페이즈(분열). BossRoomController가 Awake에서 붙임.
// 팀원 보스 파일(ThrombusBoss.cs, CP949)은 안 고치고, 값만 읽고 바꿈 (BossHpBar·BossFx·BossIntro와 같은 방식).
//
// 1페이즈: 체력 = 원래 체력 × 2/3. 체력이 다 깎이면 (죽는 소리·큰 폭발 대신)
//          멈칫·번쩍·흔들림·부들부들 떨기 → 작가님 분열 그림 8장(Resources/보스분열) → 그 자리에서 작은 보스 2마리
// 2페이즈: 작은 보스 각각 원래 체력 × 1/3. 하나는 약간 붉게, 하나는 약간 보랏빛.
//          0.85배(분열 그림 마지막 장의 덩어리 크기)로 나와서 1초 동안 가만히(안 맞고 안 때림) 0.65배로 줄어든 뒤 전투.
//          둘 다 잡아야 BossRoomController의 원래 처치 처리(문 열림 → 출구 → 결과 화면).
// 플레이어가 죽으면: 작은 보스·작은 체력바를 지우고, BossRoomController가 1페이즈 보스를 새로 만듦.
//
// 주의: 1페이즈 보스가 죽을 때 BossRoomController가 '처치됐다'고 보는 곳이 세 군데(처치 신호, 매 프레임 확인, 부활 때 확인)라
//       세 곳이 다 지나가는 OnBossDefeated 맨 앞에서 TakesOverDefeat로 막음.
public class BossSplitPhase : MonoBehaviour
{
    [Header("체력 (원래 보스 체력 기준)")]
    public float phase1Ratio = 2f / 3f;
    public float miniRatio = 1f / 3f;
    [Header("작은 보스")]
    public float miniStartScale = 0.85f;
    public float miniScale = 0.65f;
    public float miniIdleTime = 0.6f;   // 나온 뒤 줄어드는 시간 (그다음 포효 약 1.75초)
    // [12-10] 색: 그림이 빨간색이라 곱하기로는 보라가 안 나옴 → 셰이더(Resources/보스분열/BossHue)로 색상을 돌림
    //   A = 더 진한 빨강, B = 보라 쪽. 체력바 체력 그림도 같은 값으로. 셰이더를 못 불러오면 아래 miniColors로 곱함
    public float[] miniHue = { 0f, -40f };   // [12-10 사용자] 보라 조금 연하게 (-60 → -40)
    public float[] miniSat = { 1.35f, 1f };
    public Color[] miniColors = { new Color(1f, 0.72f, 0.72f), new Color(0.88f, 0.7f, 1f) };
    [Header("연출 [12-10 느리게]")]
    public float lieTime = 1f;        // 바닥에 떨어진 뒤 가만히
    public float trembleTime = 0.7f;  // 갈라지기 전 떨기
    public float frameTime = 0.13f;   // 분열 그림 한 장 (8장)

    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly FieldInfo MaxField = typeof(BossController).GetField("maxHP", F);
    static readonly FieldInfo HpField = typeof(BossController).GetField("currentHP", F);
    static readonly FieldInfo DeathSoundField = typeof(BossController).GetField("deathSound", F);
    static readonly FieldInfo DeathSound2Field = typeof(BossController).GetField("deathSound2", F);
    static readonly FieldInfo DestroyField = typeof(BossController).GetField("destructionRequested", F);
    static readonly FieldInfo SpriteField = typeof(BossController).GetField("spriteRenderer", F);
    static readonly FieldInfo AnimatorField = typeof(BossController).GetField("animator", F);
    static readonly FieldInfo BodyField = typeof(BossController).GetField("bossBodyCollider", F);
    static readonly MethodInfo ChangeStateMethod = typeof(BossController).GetMethod("ChangeState", F);
    static readonly MethodInfo SetFacingMethod = typeof(BossController).GetMethod("SetFacing", F);

    // 분열 그림 마지막 장(boss_divide7)의 두 덩어리 가운데 (그림 기준점에서 몇 픽셀, 오른쪽이 +)
    static readonly float[] BlobOffsetPx = { -177.5f, 226.5f };
    static Sprite[] divideFrames;

    enum Step { Phase1, Splitting, Phase2, Done }
    Step step = Step.Phase1;

    BossRoomController room;
    GameObject template;   // BossRoomController가 처음에 만들어 둔 깨끗한 복사본 (꺼져 있음)
    int baseHp;
    BossController splittingBoss;
    readonly List<BossController> minis = new List<BossController>();
    readonly List<GameObject> miniRoots = new List<GameObject>();
    readonly List<BossHpBar> bars = new List<BossHpBar>();
    Coroutine running;

    static readonly HashSet<BossController> splitting = new HashSet<BossController>();
    static readonly HashSet<BossController> miniSet = new HashSet<BossController>();
    // BossFx: 분열하는 1페이즈 보스는 큰 폭발 연출을 안 함
    public static bool IsSplitting(BossController b) { return b != null && splitting.Contains(b); }
    // BossHpBar: 큰 체력바는 작은 보스를 안 잡음 (작은 보스는 작은 체력바가 따로 보여 줌)
    public static bool IsMini(BossController b) { return b != null && miniSet.Contains(b); }

    public bool Finished { get { return step == Step.Done; } }

    // BossRoomController.Awake에서 복사본을 만든 직후에 부름: 1페이즈 체력·소리를 지금 보스와 복사본 둘 다에 적용
    public static BossSplitPhase Attach(BossRoomController room, GameObject bossRoot, GameObject template)
    {
        BossSplitPhase s = room.gameObject.AddComponent<BossSplitPhase>();
        s.room = room;
        s.template = template;
        BossController b = bossRoot != null ? bossRoot.GetComponentInChildren<BossController>(true) : null;
        if (b == null || MaxField == null || HpField == null) { s.step = Step.Done; return s; }   // 못 읽으면 예전처럼 한 번에 끝
        s.baseHp = (int)MaxField.GetValue(b);
        s.SetupPhase1(b);
        if (template != null) s.SetupPhase1(template.GetComponentInChildren<BossController>(true));
        return s;
    }

    void SetupPhase1(BossController b)
    {
        if (b == null) return;
        int hp = Mathf.Max(1, Mathf.RoundToInt(baseHp * phase1Ratio));
        MaxField.SetValue(b, hp);
        HpField.SetValue(b, hp);
        // 1페이즈가 끝날 때는 죽는 소리 대신 기절 소리 (보스가 죽을 때 소리를 이 칸에서 꺼내 씀)
        AudioClip stun = Resources.Load<AudioClip>("사운드/Boss/보스스턴");
        if (stun != null && DeathSoundField != null) { DeathSoundField.SetValue(b, stun); DeathSound2Field.SetValue(b, stun); }
    }

    // BossRoomController.OnBossDefeated 맨 앞에서 부름. true면 원래 처치 처리(문 열림)를 하지 않음
    public bool TakesOverDefeat(BossController b)
    {
        if (step == Step.Done) return false;
        if (step == Step.Phase1)
        {
            if (b == null || b.CurrentState != BossController.BossState.Death) return true;
            StartSplit(b);
        }
        return true;
    }

    void StartSplit(BossController b)
    {
        step = Step.Splitting;
        splittingBoss = b;
        splitting.Add(b);
        // 보스가 죽는 애니메이션이 끝나면 스스로 지워지는데, 분열 연출이 더 길어서 그건 막고 여기서 지움
        if (DestroyField != null) DestroyField.SetValue(b, true);
        running = StartCoroutine(SplitRoutine(b));
    }

    IEnumerator SplitRoutine(BossController b)
    {
        GameObject root = room != null && room.bossRoot != null ? room.bossRoot : b.gameObject;
        SpriteRenderer sr = SpriteField != null ? SpriteField.GetValue(b) as SpriteRenderer : null;
        Animator an = AnimatorField != null ? AnimatorField.GetValue(b) as Animator : null;
        Collider2D bodyCol = BodyField != null ? BodyField.GetValue(b) as Collider2D : null;
        Bounds box = bodyCol != null ? bodyCol.bounds : new Bounds(b.transform.position, Vector3.one * 3f);
        Vector3 rootPos = root.transform.position;
        Sprite[] frames = DivideFrames();

        // 죽는 그림 대신 분열 그림 첫 장(평소 모습)으로
        if (an != null) an.enabled = false;
        if (sr != null && frames[0] != null) sr.sprite = frames[0];
        Transform art = sr != null ? sr.transform : null;
        Vector3 artPos = art != null ? art.localPosition : Vector3.zero;

        // 1) 짧은 연출: 멈칫 + 하얀 번쩍 + 흔들림, 그리고 부들부들 떨기
        GameFx.HitStop(0.12f);
        GameFx.Flash(box.center, 5f, new Color(1f, 0.95f, 0.95f, 0.9f), 0.2f);
        GameFx.HitSpark(box.center, 2.2f, Color.white, GameFx.EnemyRed, 14);
        GameFx.RingWave(box.center, 0.8f, 6f, 0.4f, new Color(1f, 0.45f, 0.5f, 0.85f));
        ScreenShake.Shake(0.4f, 0.35f);

        // 1-2) [12-10 사용자] 공중에서 잡혀도 바로 갈라지지 않고 먼저 바닥으로 '쿵' 떨어짐
        //   (죽으면 보스 파일이 몸을 공중에 고정하고 통과하게 바꾸므로, 바닥 높이를 직접 찾아 내려 줌)
        //   높이 점프 중에 죽으면 보스 파일이 몸을 바닥으로 '순간 이동'시키는데, 화면 위치는 물리 한 번 뒤에 따라옴
        //   → 물리 한 번 기다려 진짜 위치를 읽고, 몸(진짜 위치)은 바로 바닥에 두고 그림만 위에서 떨어뜨림
        float airFeet = lastFeetY > float.MinValue ? Mathf.Max(lastFeetY, box.min.y) : box.min.y;   // 죽기 바로 전 프레임에 보이던 발 높이 (보스 파일이 몸을 바닥으로 옮기기 전)
        yield return new WaitForFixedUpdate();
        if (b == null) yield break;
        if (bodyCol != null) box = bodyCol.bounds;
        float drop = DropToFloor(b, box);
        if (drop > 0.01f)
        {
            root.transform.position += Vector3.down * drop;
            Physics2D.SyncTransforms();
            box.center += Vector3.down * drop;
        }
        rootPos = root.transform.position;
        FindCeiling(box);   // 천장보다 위(화면 밖)에서 잡혔으면 천장 바로 아래에서 떨어지기 시작 (천장을 뚫고 내려오지 않게)
        if (ceilingY != float.MaxValue) airFeet = Mathf.Min(airFeet, ceilingY - box.size.y - 0.2f);
        float fall = airFeet - box.min.y;   // 그림이 떨어질 높이
        bool artIsRoot = art == null || art == root.transform;
        if (fall > 0.05f)
        {
            float fallen = 0f, v = 0f;
            while (fallen < fall)
            {
                if (b == null) yield break;
                v += 40f * Time.deltaTime;
                fallen = Mathf.Min(fall, fallen + v * Time.deltaTime);
                Vector3 up = Vector3.up * (fall - fallen);
                if (artIsRoot) root.transform.position = rootPos + up;
                else art.localPosition = artPos + art.parent.InverseTransformVector(up);
                yield return null;
            }
            if (artIsRoot) root.transform.position = rootPos;
            else art.localPosition = artPos;
        }
        Debug.Log("[보스 분열] 잡힌 높이 " + airFeet.ToString("0.##") + " → 바닥 " + box.min.y.ToString("0.##") + " (그림 " + fall.ToString("0.##") + " 떨어짐)");
        GameFx.Dust(new Vector2(box.center.x, box.min.y), 10, 0f, 5f, 1f);
        ScreenShake.Shake(0.35f, 0.25f);

        // 1-3) 쓰러진 채 잠깐 가만히 (숨 쉬듯 살짝 눌렸다 폈다)
        Vector3 artScale = art != null ? art.localScale : Vector3.one;
        for (float t = 0f; t < lieTime; t += Time.deltaTime)
        {
            if (b == null) yield break;
            if (art != null) art.localScale = Vector3.Scale(artScale, new Vector3(1f + 0.03f * Mathf.Sin(t * 5f), 1f - 0.04f * Mathf.Sin(t * 5f), 1f));
            yield return null;
        }
        if (art != null) art.localScale = artScale;

        // 1-4) 부들부들 떨다가
        for (float t = 0f; t < trembleTime; t += Time.deltaTime)
        {
            if (b == null) yield break;
            float k = t / trembleTime;
            if (art != null) art.localPosition = artPos + (Vector3)(Random.insideUnitCircle * Mathf.Lerp(0.05f, 0.14f, k));
            if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.55f), 0.5f + 0.5f * Mathf.Sin(t * 40f));
            yield return null;
        }
        if (art != null) art.localPosition = artPos;
        if (sr != null) sr.color = Color.white;

        // 2) 분열 그림 8장 (늘어나다가 5번째에서 찢어짐)
        for (int i = 0; i < frames.Length; i++)
        {
            if (b == null) yield break;
            if (sr != null && frames[i] != null) sr.sprite = frames[i];
            if (i == 5)
            {
                GameFx.Flash(box.center, 4f, new Color(1f, 0.6f, 0.6f, 0.8f), 0.18f);
                GameFx.BloodDrops(box.center, 24, 8f);
                GameFx.RingWave(box.center, 0.5f, 7f, 0.45f, GameFx.EnemyRed, 0.6f);
                ScreenShake.Shake(0.45f, 0.3f);
            }
            yield return new WaitForSeconds(frameTime);
        }

        // 3) 그 자리에서 작은 보스 2마리 (분열 그림 마지막 장의 두 덩어리 자리)
        float unit = (art != null ? Mathf.Abs(art.lossyScale.x) : 1f) / 100f;
        float side = sr != null && sr.flipX ? -1f : 1f;   // 그림이 뒤집혀 있으면 덩어리 자리도 반대
        Vector3 pivotWorld = art != null ? art.position : rootPos;
        float bodyOffX = box.center.x - rootPos.x;   // 보스 기준점에서 몸 가운데까지
        float feetOffY = box.min.y - rootPos.y;      // 보스 기준점에서 발까지 (음수)
        Vector3[] spawn = new Vector3[2];
        for (int i = 0; i < 2; i++)
        {
            float blobX = pivotWorld.x + side * BlobOffsetPx[i] * unit;
            spawn[i] = new Vector3(blobX - bodyOffX * miniStartScale, box.min.y - feetOffY * miniStartScale + 0.05f, rootPos.z);
        }
        splitting.Remove(b);
        if (root != null) { root.SetActive(false); Destroy(root); }
        if (step != Step.Splitting) yield break;

        step = Step.Phase2;
        int hp = Mathf.Max(1, Mathf.RoundToInt(baseHp * miniRatio));
        for (int i = 0; i < 2; i++) SpawnMini(i, spawn[i], hp);
        Debug.Log("[보스 분열] 작은 보스 자리 " + spawn[0].ToString("0.##") + " / " + spawn[1].ToString("0.##") + " (바닥 " + box.min.y.ToString("0.##") + ")");
        IgnoreEachOther();
        GameFx.BloodDrops(box.center, 16, 6f);

        // 4) 1초 동안 가만히: 0.85배 → 0.65배로 줄어듦 (발은 땅에 붙인 채)
        Vector3[] baseScale = new Vector3[2];
        for (int i = 0; i < 2; i++) baseScale[i] = miniRoots[i] != null ? miniRoots[i].transform.localScale / miniStartScale : Vector3.one;
        for (float t = 0f; t < miniIdleTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / miniIdleTime);
            for (int i = 0; i < 2; i++) ScaleKeepingFeet(i, baseScale[i] * Mathf.Lerp(miniStartScale, miniScale, k));
            yield return null;
        }
        for (int i = 0; i < 2; i++) ScaleKeepingFeet(i, baseScale[i] * miniScale);

        // 5) [12-10 사용자] 두 마리가 같이 포효하고 시작 (보스 등장 포효와 같은 방식: 웅크림 → 부풀며 떨림 + 붉은 고리 + 화면 흔들림)
        yield return RoarTogether();

        // 6) 전투 시작
        for (int i = 0; i < minis.Count; i++)
            if (minis[i] != null && minis[i].CurrentState == BossController.BossState.Waiting && ChangeStateMethod != null)
                ChangeStateMethod.Invoke(minis[i], new object[] { BossController.BossState.Walk });
        running = null;
    }

    void SpawnMini(int i, Vector3 pos, int hp)
    {
        if (template == null) return;
        GameObject m = Instantiate(template, pos, template.transform.rotation, template.transform.parent);   // 복사본이 꺼져 있어서 꺼진 채로 나옴
        m.name = template.name.Replace(" (리셋용)", "") + (i == 0 ? " (분열 A)" : " (분열 B)");
        m.transform.localScale = template.transform.localScale * miniStartScale;
        BossController mb = m.GetComponentInChildren<BossController>(true);
        if (mb == null) { Destroy(m); return; }
        // 보스 파일은 '체력이 최대의 절반 이하'일 때만 벽 튕기기를 섞음 → 작은 보스는 최대 체력을 2배로 적어 처음부터 섞이게 함
        // (실제 체력은 hp. 작은 체력바는 hp를 최대로 보고 그림)
        MaxField.SetValue(mb, hp * 2);
        HpField.SetValue(mb, hp);
        if (DeathSoundField != null)   // 작은 보스는 원래 죽는 소리 (1페이즈 보스용 기절 소리를 되돌림)
        {
            DeathSoundField.SetValue(mb, Resources.Load<AudioClip>("사운드/Boss/보스죽음"));
            DeathSound2Field.SetValue(mb, Resources.Load<AudioClip>("사운드/Boss/보스죽음2"));
        }
        mb.SetDeathRoot(m);
        SpriteRenderer sr = SpriteField != null ? SpriteField.GetValue(mb) as SpriteRenderer : null;
        if (sr == null) sr = mb.GetComponentInChildren<SpriteRenderer>(true);
        Color c = miniColors[Mathf.Clamp(i, 0, miniColors.Length - 1)];
        Shader hueShader = Resources.Load<Shader>("보스분열/BossHue");
        if (sr != null && hueShader != null)
        {
            Material mat = new Material(hueShader);
            mat.SetFloat("_Hue", miniHue[Mathf.Clamp(i, 0, miniHue.Length - 1)]);
            mat.SetFloat("_Sat", miniSat[Mathf.Clamp(i, 0, miniSat.Length - 1)]);
            sr.sharedMaterial = mat;
            sr.color = Color.white;
            c = Color.white;
        }
        else if (sr != null) sr.color = c;
        miniSet.Add(mb);
        mb.Defeated += OnMiniDefeated;
        minis.Add(mb);
        miniRoots.Add(m);
        m.SetActive(true);
        // 플레이어 쪽을 보게
        PlayerController p = FindFirstObjectByType<PlayerController>();
        if (p != null && SetFacingMethod != null)
            SetFacingMethod.Invoke(mb, new object[] { p.transform.position.x >= pos.x ? 1 : -1 });
        BossHpBar bar = BossHpBar.CreateMini(mb, i, c, hp);
        if (bar != null && hueShader != null) { bar.hue = miniHue[Mathf.Clamp(i, 0, miniHue.Length - 1)]; bar.sat = miniSat[Mathf.Clamp(i, 0, miniSat.Length - 1)]; }
        if (bar != null) bars.Add(bar);
    }

    // [12-10] 플레이 중 한 마리가 다른 한 마리 위에 올라타는 일이 있었음 (충돌체가 꺼졌다 켜지면 '서로 무시'가 풀림)
    //   → 2페이즈 동안 0.25초마다 다시 걸어 줌
    float nextIgnore;
    // 1페이즈 보스의 발 높이를 매 프레임 적어 둠 (높이 점프 중에 죽으면 보스 파일이 그 순간 몸을 바닥으로 옮겨서, 죽은 뒤엔 원래 높이를 알 수 없음)
    float lastFeetY = float.MinValue;
    Collider2D phase1Body;
    void LateUpdate()
    {
        if (step != Step.Phase1 || room == null || room.bossRoot == null) return;
        if (phase1Body == null || !phase1Body.transform.IsChildOf(room.bossRoot.transform))
        {
            BossController bc = room.bossRoot.GetComponentInChildren<BossController>();
            phase1Body = bc != null && BodyField != null ? BodyField.GetValue(bc) as Collider2D : null;
        }
        if (phase1Body != null) lastFeetY = phase1Body.bounds.min.y;
    }

    void Update()
    {
        if (step != Step.Phase2) return;
        HideAboveCeiling();
        if (Time.time < nextIgnore) return;
        nextIgnore = Time.time + 0.25f;
        IgnoreEachOther();
    }

    // [12-10 사용자] 벽 튕기기 중엔 카메라가 멀어져 방 전체가 보이는데, 그때 다른 한 마리가 높이 점프하면
    //   천장을 뚫고 방 밖으로 나가는 게 보였음 → 높이 점프 중 천장보다 위로 올라간 동안만 그림을 숨김 (떨어질 자리는 바닥 그림자로 보임)
    float ceilingY = float.MaxValue;
    readonly HashSet<SpriteRenderer> hidden = new HashSet<SpriteRenderer>();
    void HideAboveCeiling()
    {
        if (ceilingY == float.MaxValue) return;
        foreach (BossController m in minis)
        {
            SpriteRenderer sr = m != null && SpriteField != null ? SpriteField.GetValue(m) as SpriteRenderer : null;
            if (sr == null) continue;
            bool hide = m.CurrentState == BossController.BossState.Pattern1 && sr.bounds.min.y > ceilingY;
            if (hide && sr.enabled) { sr.enabled = false; hidden.Add(sr); }
            else if (!hide && hidden.Contains(sr)) { sr.enabled = true; hidden.Remove(sr); }
        }
    }

    // 보스방 천장 높이 (분열한 자리에서 위로 쏴서 처음 닿는 벽). 못 찾으면 숨기지 않음
    void FindCeiling(Bounds box)
    {
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(box.center, Vector2.up, 40f))
        {
            Collider2D c = hit.collider;
            if (c == null || c.isTrigger) continue;
            if (c.GetComponentInParent<PlayerController>() != null || c.GetComponentInParent<BossController>() != null) continue;
            ceilingY = hit.point.y;
            Debug.Log("[보스 분열] 천장 높이 " + ceilingY.ToString("0.#") + " (" + c.name + ")");
            return;
        }
    }

    // 몸 아래 바닥까지 거리 (트리거·자기 몸·플레이어·적은 무시). 못 찾으면 0 (그 자리)
    float DropToFloor(BossController b, Bounds box)
    {
        Rigidbody2D rb = b.GetComponentInParent<Rigidbody2D>();
        float best = 0f; bool found = false;
        foreach (float dx in new[] { -0.3f, 0f, 0.3f })
            foreach (RaycastHit2D hit in Physics2D.RaycastAll(new Vector2(box.center.x + box.extents.x * dx, box.min.y + 0.05f), Vector2.down, 30f))
            {
                Collider2D c = hit.collider;
                if (c == null || c.isTrigger || (rb != null && c.attachedRigidbody == rb)) continue;
                if (c.GetComponentInParent<PlayerController>() != null || c.GetComponentInParent<BossController>() != null) continue;
                float d = hit.distance - 0.05f;
                if (!found || d < best) { best = d; found = true; }
                break;   // RaycastAll은 가까운 순서
            }
        return found ? Mathf.Max(0f, best) : 0f;
    }

    IEnumerator RoarTogether()
    {
        List<Transform> arts = new List<Transform>();
        List<Vector3> scales = new List<Vector3>(), poses = new List<Vector3>();
        foreach (BossController m in minis)
        {
            SpriteRenderer sr = m != null && SpriteField != null ? SpriteField.GetValue(m) as SpriteRenderer : null;
            Transform t = sr != null && sr.transform != m.transform ? sr.transform : null;
            arts.Add(t); scales.Add(t != null ? t.localScale : Vector3.one); poses.Add(t != null ? t.localPosition : Vector3.zero);
        }
        AudioClip clip = Resources.Load<AudioClip>("사운드/Boss/보스돌진음");
        if (clip != null && SoundManager.Instance != null) SoundManager.Instance.PlaySE(clip);
        try
        {
            // 웅크림
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.4f)
            {
                for (int i = 0; i < arts.Count; i++)
                    if (arts[i] != null) arts[i].localScale = Vector3.Scale(scales[i], new Vector3(Mathf.Lerp(1f, 1.1f, k), Mathf.Lerp(1f, 0.85f, k), 1f));
                yield return null;
            }
            // 포효
            float roar = 1.2f, ringTimer = 0f;
            for (float time = 0f; time < roar; time += Time.deltaTime)
            {
                float k = time / roar;
                float swell = 1f + 0.14f * Mathf.Sin(Mathf.Min(1f, k * 4f) * Mathf.PI * 0.5f) * (1f - k * 0.4f);
                for (int i = 0; i < arts.Count; i++)
                    if (arts[i] != null)
                    {
                        arts[i].localScale = Vector3.Scale(scales[i], new Vector3(swell + 0.03f * Mathf.Sin(time * 60f), swell, 1f));
                        arts[i].localPosition = poses[i] + (Vector3)(Random.insideUnitCircle * 0.05f);
                    }
                ringTimer -= Time.deltaTime;
                if (ringTimer <= 0f)
                {
                    ringTimer = 0.16f;
                    foreach (BossController m in minis)
                    {
                        Collider2D col = m != null && BodyField != null ? BodyField.GetValue(m) as Collider2D : null;
                        if (col == null) continue;
                        Bounds bb = col.bounds;
                        Vector2 mouth = new Vector2(bb.center.x + Mathf.Sign(m.FacingDirection) * bb.extents.x * 0.4f, bb.center.y + bb.extents.y * 0.2f);
                        GameFx.RingWave(mouth, 0.6f, 5.5f, 0.45f, new Color(1f, 0.35f, 0.4f, 0.75f));
                        GameFx.Wind(mouth, new Vector2(Mathf.Sign(m.FacingDirection), Random.Range(-0.4f, 0.4f)), 2, 1f, 12f, new Color(1f, 0.8f, 0.85f), 1.4f);
                        GameFx.Dust(new Vector2(bb.center.x, bb.min.y), 2, 0f, 3f, 0.5f);
                    }
                    ScreenShake.Shake(0.25f, 0.2f);
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.15f);
        }
        finally
        {
            for (int i = 0; i < arts.Count; i++)
                if (arts[i] != null) { arts[i].localScale = scales[i]; arts[i].localPosition = poses[i]; }
        }
    }

    // 작은 보스끼리는 부딪히지 않게 (구르기·벽 튕기기가 서로에 걸려 멈추지 않게)
    void IgnoreEachOther()
    {
        if (miniRoots.Count < 2 || miniRoots[0] == null || miniRoots[1] == null) return;
        Collider2D[] a = miniRoots[0].GetComponentsInChildren<Collider2D>(true);
        Collider2D[] c = miniRoots[1].GetComponentsInChildren<Collider2D>(true);
        foreach (Collider2D x in a) foreach (Collider2D y in c) Physics2D.IgnoreCollision(x, y, true);
    }

    void ScaleKeepingFeet(int i, Vector3 scale)
    {
        if (i >= miniRoots.Count || miniRoots[i] == null || i >= minis.Count || minis[i] == null) return;
        if (minis[i].CurrentState != BossController.BossState.Waiting) return;
        Transform t = miniRoots[i].transform;
        Collider2D col = BodyField != null ? BodyField.GetValue(minis[i]) as Collider2D : null;
        float feet = col != null ? col.bounds.min.y : t.position.y;
        float before = t.localScale.y;
        t.localScale = scale;
        if (col != null && before > 0f)
        {
            float feetOff = feet - t.position.y;
            t.position += new Vector3(0f, feetOff - feetOff * (scale.y / before), 0f);
        }
    }

    void OnMiniDefeated()
    {
        if (step != Step.Phase2) return;
        foreach (BossController m in minis)
            if (m != null && m.CurrentState != BossController.BossState.Death) return;   // 아직 남은 보스가 있음
        step = Step.Done;
        Debug.Log("[보스 분열] 작은 보스 2마리를 다 잡음 → 원래 처치 처리 (문 열림)");
        if (room != null) room.DefeatAfterSplit();
        StartCoroutine(HideBarsLater(2.5f));
    }

    IEnumerator HideBarsLater(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        ClearBars();
    }

    void ClearBars()
    {
        foreach (BossHpBar b in bars) if (b != null) Destroy(b.gameObject);
        bars.Clear();
    }

    // BossRoomController.OnPlayerRespawn에서, 1페이즈 보스를 새로 만들기 직전에 부름
    public void ResetSplit()
    {
        if (step == Step.Done) return;
        StopAllCoroutines();
        running = null;
        if (splittingBoss != null) splitting.Remove(splittingBoss);
        splittingBoss = null;
        foreach (BossController m in minis) if (m != null) { m.Defeated -= OnMiniDefeated; miniSet.Remove(m); }
        foreach (GameObject r in miniRoots) if (r != null) { r.SetActive(false); Destroy(r); }
        minis.Clear();
        miniRoots.Clear();
        ClearBars();
        hidden.Clear();
        lastFeetY = float.MinValue;
        step = Step.Phase1;
    }

    void OnDestroy()
    {
        foreach (BossController m in minis) if (m != null) miniSet.Remove(m);
        if (splittingBoss != null) splitting.Remove(splittingBoss);
    }

    static Sprite[] DivideFrames()
    {
        if (divideFrames != null) return divideFrames;
        divideFrames = new Sprite[8];
        for (int i = 0; i < 8; i++) divideFrames[i] = Resources.Load<Sprite>("보스분열/boss_divide" + i);
        return divideFrames;
    }
}
