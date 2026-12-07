using UnityEngine;

// Unity 6 기준. BossSensor / PlayerController는 기존 스크립트를 사용합니다.
public class BossController : MonoBehaviour
{
    // 기존 Inspector enum 값 보존: 제거한 Roar의 값 1은 사용하지 않습니다.
    public enum BossState { Waiting = 0, Walk = 2, Pattern1 = 3, Pattern2 = 4, Pattern3 = 5, Death = 6 }
    private enum PatternPhase { None, Ready, Active, Recovery }

    [Header("애니메이션: BossForm의 Animator")]
    [SerializeField] private Animator animator;
    [Header("테스트: Q 대기 / E 이동 / R 패턴1 / A 패턴2 / S 패턴3 / D 사망")]
    [SerializeField] private bool enableDebugKeys = true;
    [Header("몸과 방향")]
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Collider2D bossBodyCollider;
    [SerializeField] private Collider2D playerBodyCollider;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool spriteFacesRight = true;
    [Header("보스 사운드")]
    [SerializeField] private AudioClip movementLandingSound;
    [SerializeField] private AudioClip dashSound;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private AudioClip deathSound2;
    [SerializeField] private AudioClip stunSound;
    [SerializeField] private AudioClip slamAttackSound;
    [Header("센서")]
    [SerializeField] private BossSensor pattern1Sensor;
    [SerializeField] private BossSensor bodySensor;
    [Header("HP와 전투 시작")]
    [SerializeField, Min(1)] private int maxHP = 200;
    [SerializeField] private int currentHP = 200;
    [SerializeField, Min(1)] private int hitsRequiredToStart = 3;
    [SerializeField, Min(0)] private int contactDamage = 10;
    [SerializeField, Min(0f)] private float contactInset = 0.4f;      // [11-30] 이만큼 파고들어야 몸 닿음 피해 (가장자리 스침은 안 맞음)
    [SerializeField, Min(0f)] private float contactGraceTime = 0.5f;  // [11-30] 플레이어 무적이 끝난 뒤 몸 닿음 피해 없는 시간
    private float lastPlayerInvincibleTime = float.NegativeInfinity;
    [Header("패턴 종료 후 쿨타임")]
    [SerializeField, Min(0f)] private float pattern1Interval = 10f;
    [SerializeField, Min(0f)] private float pattern2Interval = 20f;
    [SerializeField, Min(0f)] private float pattern3Interval = 40f;
    // [11-30 사용자] 아무 패턴이나 4초마다: 패턴이 끝나고 이만큼 지나야 다음 패턴 (그때 쓸 수 있는 패턴 중 무작위)
    [SerializeField, Min(0f)] private float patternGap = 4f;
    private float patternGapRemaining;
    [SerializeField] private float pattern1Cooldown;
    [SerializeField] private float pattern2Cooldown;
    [SerializeField] private float pattern3Cooldown;
    [Header("일반 점프 이동")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.1f;
    [SerializeField, Min(0f)] private float jumpHorizontalSpeed = 3f;
    [SerializeField, Min(0.1f)] private float jumpVerticalSpeed = 7f;
    [SerializeField, Min(0f)] private float jumpWaitTime = 0.5f;
    [Header("패턴 2: 구르기")]
    [SerializeField, Min(0f)] private float pattern2DashSpeed = 5f;
    [SerializeField, Min(0.02f)] private float pattern2ReadyDuration = 0.5f;
    [SerializeField, Min(0.02f)] private float pattern2StopDuration = 0.4f;
    [SerializeField] private string pattern2StopTag = "BossRoomTacle";
    [Header("패턴 3: 반사 점프")]
    [SerializeField, Min(0.1f)] private float pattern3Impulse = 20f;
    [SerializeField, Range(15f, 75f)] private float pattern3LaunchAngle = 45f;
    [SerializeField, Min(1)] private int pattern3BounceLimit = 4;
    [SerializeField, Range(0.1f, 0.5f)] private float pattern3MinAxis = 0.35f;
    [SerializeField, Range(0f, 40f)] private float pattern3RandomAngle = 20f;   // [11-30] 튕길 때 무작위로 트는 최대 각도
    [Tooltip("물리 반사는 즉시 처리하고 충돌 스프라이트만 이 시간 동안 표시합니다.")]
    [SerializeField, Min(0.02f)] private float pattern3ImpactDuration = 0.12f;
    [Header("현재 상태 (확인용)")]
    [SerializeField] private BossState currentState = BossState.Waiting;
    [SerializeField] private PatternPhase phase;

    private const string Idle = "BossIdle";
    private const string WalkAnimation = "BossWalk";
    private const string Dead = "BossDead";
    private const string P1Ready = "BossPattern1_Ready";
    private const string P1Sky = "BossPattern1_Sky";
    private const string P1Drop = "BossPattern1_Drop";
    private const string P1Land = "BossPattern1_land";
    private const string P2Ready = "BossPattern2_Ready";
    private const string P2Roll = "BossPattern2_Rolling";
    private const string P2Stop = "BossPattern2_RollingStop";
    private const string P3Ready = "BossPattern3_Ready";
    private const string P3Floor = "BossPattern3_Collide_floor";
    private const string P3Ceiling = "BossPattern3_Collide_Ceiling";
    private const string P3Jump = "BossPattern3_Jump";
    private const string P3Up = "BossPattern3_diagonal_UP";
    private const string P3Down = "BossPattern3_diagonal_Down";

    private PlayerController damageTarget;
    private bool hasStartedCombat;
    private bool destructionRequested;
    private GameObject deathRoot;
    public event System.Action Defeated;
    private bool wasTouchingPlayer;
    private bool isWalkJumping;
    private bool hasLeftGround;
    private int waitingHitCount;
    private int facingDirection = 1;
    private int pattern2Direction = 1;
    private int pattern3BounceCount;
    private float jumpWaitRemaining;
    private float phaseRemaining;
    private float impactUntil;
    private float pattern3LastBounceTime = float.NegativeInfinity;
    private Vector2 pattern3IncomingVelocity;
    private float pattern3StallTime;   // 패턴 3 중 땅에서 멈춰 있는 시간 (버그 수정용)

    [Header("돌진(패턴 2) 연출: 제자리 예열 후 한 번에 빠르게")]
    [SerializeField, Min(0f)] private float pattern2SpinUpDuration = 0.9f;
    private bool pattern2SpinningUp;
    private float pattern2SpinUpLeft;
    private Vector3 spriteBaseLocal;
    private bool spriteBaseSaved;
    [Header("패턴 1 연출: 화면 밖까지 솟구쳤다가 플레이어 자리로 내려찍기")]
    [SerializeField, Min(1f)] private float pattern1RiseSpeed = 30f;
    [SerializeField, Min(1f)] private float pattern1DropSpeed = 34f;
    [SerializeField, Min(1f)] private float pattern1SlamWidth = 1.5f;   // [12-01] 착지 순간 맞는 범위 = 보스 몸 가로 × 이 값
    [SerializeField, Min(1)] private int pattern1SlamHearts = 2;        // [12-01] 내려찍기에 맞으면 깎이는 체력 칸
    [SerializeField, Min(0f)] private float pattern1HangTime = 0.8f;      // 화면 밖에서 기다리는 시간 (바닥 그림자가 플레이어를 따라감)
    [SerializeField, Min(0f)] private float pattern1LockTime = 0.25f;     // 떨어지기 직전 이 시간 동안은 그림자 위치 고정 (피할 틈)
    private enum P1Step { Rise, Hang, Drop }
    private P1Step p1Step;
    private float p1FloorY, p1TargetX, p1HangLeft;
    private bool p1Kinematic;
    private GameObject p1Shadow;
    private static Sprite shadowSprite;
    private string playingAnimation;
    private int animationStartedFrame;

    public BossState CurrentState => currentState;
    public int CurrentHP => currentHP;
    public int FacingDirection => facingDirection;
    // 기존 외부 코드와의 호환용. 사망 이미지는 이제 BossDead가 담당합니다.
    public bool IsSpriteChange => currentState == BossState.Death;

    private void Awake()
    {
        if (movementLandingSound == null) movementLandingSound = Resources.Load<AudioClip>("사운드/Boss/보스이동(착지음)");
        if (hitSound == null) hitSound = Resources.Load<AudioClip>("사운드/Boss/보스히트");
        if (dashSound == null) dashSound = Resources.Load<AudioClip>("사운드/Boss/보스돌진음");
        if (deathSound == null) deathSound = Resources.Load<AudioClip>("사운드/Boss/보스죽음");
        if (deathSound2 == null) deathSound2 = Resources.Load<AudioClip>("사운드/Boss/보스죽음2");
        if (stunSound == null) stunSound = Resources.Load<AudioClip>("사운드/Boss/보스스턴");
        if (slamAttackSound == null) slamAttackSound = Resources.Load<AudioClip>("사운드/Boss/보스내려찍기공격");
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null && spriteRenderer != null)
            animator = spriteRenderer.GetComponent<Animator>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (body == null || bossBodyCollider == null || groundCheck == null ||
            animator == null || animator.runtimeAnimatorController == null ||
            spriteRenderer == null || pattern1Sensor == null || bodySensor == null)
        {
            //Debug.LogError("보스의 Body, Boss Body Collider, Ground Check, Sprite Renderer, Animator 및 두 Sensor를 연결하세요.", this);
            enabled = false;
            return;
        }
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        body.angularVelocity = 0f;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Base Layer 바로 아래에 같은 이름의 상태가 있어야 합니다.
        string[] states = { Idle, WalkAnimation, Dead, P1Ready, P1Sky, P1Drop, P1Land,
            P2Ready, P2Roll, P2Stop, P3Ready, P3Floor, P3Ceiling, P3Jump, P3Up, P3Down };
        foreach (string state in states)
        {
            if (!animator.HasState(0, Animator.StringToHash("Base Layer." + state)))
            {
                //Debug.LogError("Animator Base Layer에서 상태를 찾지 못했습니다: " + state, this);
                enabled = false;
            }
        }
    }

    private void PlayBossSound(AudioClip clip)
    {
        if (clip == null) return;

        SoundManager soundManager = SoundManager.Instance;
        if (soundManager == null)
        {
            GameObject soundManagerObject = new GameObject("SoundManager");
            soundManager = soundManagerObject.AddComponent<SoundManager>();
        }

        soundManager.PlaySE(clip);
    }

    public AudioClip LastDeathSound { get; private set; }

    private void PlayRandomDeathSound()
    {
        AudioClip selected = Random.Range(0, 2) == 0 ? deathSound : deathSound2;
        if (selected == null) selected = deathSound != null ? deathSound : deathSound2;
        PlayBossSound(selected);
        LastDeathSound = selected;   // [11-29] 보스 이펙트(BossFx)가 이 소리의 크게 터지는 순간에 맞춰 터지게
    }

    private void Start()
    {
        if (!enabled) return;
        currentHP = Mathf.Clamp(currentHP, 0, maxHP);
        currentState = BossState.Waiting;
        SetFacing(1);
        PlayAnimation(Idle);
        if (currentHP <= 0) ChangeState(BossState.Death);
    }

    public void SetDeathRoot(GameObject root)
    {
        // 보스 자신 또는 보스를 포함하는 루트만 삭제 대상으로 허용합니다.
        if (root != null && (root == gameObject || transform.IsChildOf(root.transform)))
            deathRoot = root;
    }

    private void Update()
    {
        if (currentState == BossState.Death)
        {
            if (!destructionRequested && AnimationFinished(Dead))
            {
                destructionRequested = true;
                GameObject target = deathRoot != null ? deathRoot : gameObject;
                target.SetActive(false);
                Destroy(target);
            }
            return;
        }
        if (currentHP <= 0) { ChangeState(BossState.Death); return; }
        if (enableDebugKeys && HandleDebugKeys()) return;
        pattern1Cooldown = Mathf.Max(0f, pattern1Cooldown - Time.deltaTime);
        pattern2Cooldown = Mathf.Max(0f, pattern2Cooldown - Time.deltaTime);
        pattern3Cooldown = Mathf.Max(0f, pattern3Cooldown - Time.deltaTime);
        patternGapRemaining = Mathf.Max(0f, patternGapRemaining - Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (currentState == BossState.Death || currentHP <= 0) return;
        RefreshPlayerTarget();
        if (playerBodyCollider != null && playerBodyCollider.isActiveAndEnabled &&
            bossBodyCollider.isActiveAndEnabled)
            Physics2D.IgnoreCollision(bossBodyCollider, playerBodyCollider, true);

        UpdateFacing();
        switch (currentState)
        {
            case BossState.Waiting: StopHorizontal(); break;
            case BossState.Walk: UpdateWalkJump(); break;
            case BossState.Pattern1: UpdatePattern1(); break;
            case BossState.Pattern2: UpdatePattern2(); break;
            case BossState.Pattern3: UpdatePattern3(); break;
        }
        LookAtPlayerWhileWalking();
        UpdateContactDamage();
    }

    // [11-29 연출] 걷기(점프로 이동)·내려찍기(패턴 1) 중에는 그림이 항상 플레이어를 봄. 원래는 땅에 서 있을 때만 방향을 바꿔서
    // 점프하는 동안 플레이어가 뒤로 가면 등을 보인 채 뛰었음. 뛰는 방향(facingDirection)은 그대로 두고 그림만 뒤집음
    // (구르기·튕기기는 움직이는 방향을 봐야 자연스러워서 제외)
    private void LookAtPlayerWhileWalking()
    {
        // [11-30 사용자] 보스가 늘 나를 보고 싸우게: 굴러가기·튕겨 날아가는 중(움직이는 방향을 봐야 함)과 죽음만 빼고 모든 상태에서
        if (currentState == BossState.Death || playerBodyCollider == null || spriteRenderer == null) return;
        if ((currentState == BossState.Pattern2 || currentState == BossState.Pattern3) && phase == PatternPhase.Active) return;
        float difference = playerBodyCollider.bounds.center.x - bossBodyCollider.bounds.center.x;
        if (Mathf.Abs(difference) < 0.05f) return;
        int look = difference > 0f ? 1 : -1;
        spriteRenderer.flipX = spriteFacesRight ? look < 0 : look > 0;
    }

    private void PlayAnimation(string state, bool restart = false)
    {
        // 매 프레임 처음부터 재생하는 것을 방지합니다.
        if (!restart && playingAnimation == state) return;
        playingAnimation = state;
        animationStartedFrame = Time.frameCount;
        animator.Play(Animator.StringToHash("Base Layer." + state), 0, 0f);
    }

    private bool AnimationFinished(string state)
    {
        // Play 직후에는 Animator가 이전 상태를 보고할 수 있으므로 다음 프레임부터 검사합니다.
        if (playingAnimation != state || Time.frameCount <= animationStartedFrame) return false;
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        return info.fullPathHash == Animator.StringToHash("Base Layer." + state) &&
               info.normalizedTime >= 1f;
    }

    private bool IsGrounded()
    {
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;
    }

    private void StopHorizontal()
    {
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    private void SetFacing(int direction)
    {
        facingDirection = direction < 0 ? -1 : 1;
        spriteRenderer.flipX = spriteFacesRight ? facingDirection < 0 : facingDirection > 0;
    }

    private void UpdateFacing()
    {
        if (IsPattern(currentState) || isWalkJumping || playerBodyCollider == null ||
            !IsGrounded() || Mathf.Abs(body.linearVelocity.y) > 0.1f) return;
        float difference = playerBodyCollider.bounds.center.x - bossBodyCollider.bounds.center.x;
        if (Mathf.Abs(difference) > 0.001f) SetFacing(difference > 0f ? 1 : -1);
    }

    private int PlayerDirection()
    {
        if (playerBodyCollider == null) return facingDirection;
        float difference = playerBodyCollider.bounds.center.x - bossBodyCollider.bounds.center.x;
        return Mathf.Abs(difference) < 0.001f ? facingDirection : difference > 0f ? 1 : -1;
    }

    private bool IsPattern(BossState state)
    {
        return state == BossState.Pattern1 || state == BossState.Pattern2 || state == BossState.Pattern3;
    }

    private void ChangeState(BossState nextState)
    {
        if (currentState == BossState.Death) return;
        if (currentHP <= 0) nextState = BossState.Death;
        if (hasStartedCombat && nextState == BossState.Waiting) return;
        if (currentState == nextState) return;
        if (IsPattern(currentState) && nextState != BossState.Death) return;
        currentState = nextState;
        EnterState();
        Debug.Log(
    $"[보스 상태 변경] {currentState} → {nextState}\n{System.Environment.StackTrace}",
    this);
    }

    private void EnterState()
    {
        // 돌진 예열 연출 정리 (애니메이션 빠르기·떨림 되돌림)
        pattern2SpinningUp = false;
        if (animator != null) animator.speed = 1f;
        RestoreSprite();
        EndPattern1Flight();
        phase = PatternPhase.None;
        phaseRemaining = 0f;
        impactUntil = 0f;
        isWalkJumping = false;
        hasLeftGround = false;
        StopHorizontal();
        if (currentState != BossState.Waiting) hasStartedCombat = true;
        switch (currentState)
        {
            case BossState.Waiting: PlayAnimation(Idle); break;
            case BossState.Walk:
                jumpWaitRemaining = jumpWaitTime;
                PlayAnimation(Idle);
                break;
            case BossState.Pattern1:
                SetFacing(PlayerDirection());
                phase = PatternPhase.Ready;
                PlayAnimation(P1Ready, true);
                break;
            case BossState.Pattern2:
                pattern2Direction = PlayerDirection();
                SetFacing(pattern2Direction);
                phase = PatternPhase.Ready;
                phaseRemaining = pattern2ReadyDuration;
                PlayAnimation(P2Ready, true);
                break;
            case BossState.Pattern3:
                SetFacing(PlayerDirection());
                phase = PatternPhase.Ready;
                pattern3BounceCount = 0;
                pattern3LastBounceTime = float.NegativeInfinity;
                pattern3IncomingVelocity = Vector2.zero;
                PlayAnimation(P3Ready, true);
                break;
            case BossState.Death: EnterDeath(); break;
        }
    }

    private void UpdateWalkJump()
    {
        bool grounded = IsGrounded();
        if (isWalkJumping)
        {
            if (!grounded) hasLeftGround = true;
            if (!hasLeftGround || body.linearVelocity.y > 0f || !grounded) return;
            isWalkJumping = false;
            StopHorizontal();
            PlayBossSound(movementLandingSound);
            jumpWaitRemaining = jumpWaitTime;
            UpdateFacing();
            PlayAnimation(Idle);
            SelectNextAction();
            return;
        }
        if (!grounded || Mathf.Abs(body.linearVelocity.y) > 0.1f) return;
        StopHorizontal();
        jumpWaitRemaining -= Time.fixedDeltaTime;
        if (jumpWaitRemaining > 0f || playerBodyCollider == null) return;
        UpdateFacing();
        body.linearVelocity = new Vector2(facingDirection * jumpHorizontalSpeed, jumpVerticalSpeed);
        isWalkJumping = true;
        hasLeftGround = false;
        PlayAnimation(WalkAnimation, true);
    }

    private void SelectNextAction()
    {
        if (currentState != BossState.Walk || playerBodyCollider == null) return;
        if (patternGapRemaining > 0f) return;
        // [11-30 사용자] 구르기만 너무 많이 나와서 '한 바퀴' 방식으로 바꿈:
        //   한 바퀴 = 구르기(패턴 2) 2번 + 높이 점프(패턴 1) 1번, 체력 절반 이하(2페이즈)부터 벽 튕기기(패턴 3) 1번 추가
        //   바퀴 안 순서는 섞고, 새 바퀴 첫 패턴이 바로 전 패턴과 같으면 바꿔서 같은 게 3번 연속 안 나오게 함
        //   (예전: 보스가 돌진 바닥 위면 구르기, 아니면 점프 → 방이 넓어진 뒤 거의 구르기만 나왔음)
        bool phase2 = currentHP <= maxHP * 0.5f;
        if (patternBag.Count == 0)
        {
            patternBag.Add(BossState.Pattern2);
            patternBag.Add(BossState.Pattern2);
            patternBag.Add(BossState.Pattern1);
            bagHasPattern3 = phase2;
            if (phase2) patternBag.Add(BossState.Pattern3);
            for (int i = patternBag.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                BossState t = patternBag[i]; patternBag[i] = patternBag[j]; patternBag[j] = t;
            }
            if (patternBag[0] == lastPattern)
                for (int i = 1; i < patternBag.Count; i++)
                    if (patternBag[i] != lastPattern) { BossState t = patternBag[0]; patternBag[0] = patternBag[i]; patternBag[i] = t; break; }
        }
        else if (phase2 && !bagHasPattern3)   // 바퀴 도중에 2페이즈가 되면 이번 바퀴에 벽 튕기기를 끼워 넣음
        {
            bagHasPattern3 = true;
            patternBag.Insert(Random.Range(0, patternBag.Count + 1), BossState.Pattern3);
        }
        BossState next = patternBag[0];
        patternBag.RemoveAt(0);
        lastPattern = next;
        ChangeState(next);
    }

    private readonly System.Collections.Generic.List<BossState> patternBag = new System.Collections.Generic.List<BossState>();
    private bool bagHasPattern3;
    private BossState lastPattern = BossState.Walk;

    private void UpdatePattern1()
    {
        if (phase == PatternPhase.Ready)
        {
            StopHorizontal();
            if (!AnimationFinished(P1Ready) || !IsGrounded()) return;
            // [11-29 연출] 천장을 뚫고 화면 밖까지 곧장 솟구침 (그동안은 벽·천장에 안 걸리게 물리를 잠시 끔)
            phase = PatternPhase.Active;
            p1Step = P1Step.Rise;
            p1FloorY = body.position.y;
            p1Kinematic = true;
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = new Vector2(0f, pattern1RiseSpeed);
            PlayAnimation(P1Sky);
            return;
        }
        if (phase == PatternPhase.Recovery)
        {
            StopHorizontal();
            if (AnimationFinished(P1Land)) OnPattern1End();
            return;
        }
        if (phase != PatternPhase.Active) return;

        if (p1Step == P1Step.Rise)
        {
            body.linearVelocity = new Vector2(0f, pattern1RiseSpeed);
            if (body.position.y < OffScreenY()) return;
            // 화면 밖: 그 자리에 멈추고 바닥에 경고 빛을 띄움
            body.linearVelocity = Vector2.zero;
            p1Step = P1Step.Hang;
            p1HangLeft = pattern1HangTime;
            p1TargetX = PlayerLandingX();
            ShowShadow(true);
            return;
        }
        if (p1Step == P1Step.Hang)
        {
            body.linearVelocity = Vector2.zero;
            p1HangLeft -= Time.fixedDeltaTime;
            if (p1HangLeft > pattern1LockTime) p1TargetX = PlayerLandingX();   // 마지막 순간 전까지 플레이어를 따라감
            UpdateShadow(1f - Mathf.Clamp01(p1HangLeft / Mathf.Max(0.01f, pattern1HangTime)));
            if (p1HangLeft > 0f) return;
            body.position = new Vector2(p1TargetX, Mathf.Max(body.position.y, OffScreenY()));
            p1Step = P1Step.Drop;
            PlayAnimation(P1Drop);
            return;
        }
        // 내려찍기: 아주 빠르게 곧장 떨어짐
        UpdateShadow(1f);
        float nextY = body.position.y - pattern1DropSpeed * Time.fixedDeltaTime;
        if (nextY > p1FloorY)
        {
            body.linearVelocity = new Vector2(0f, -pattern1DropSpeed);
            return;
        }
        body.position = new Vector2(p1TargetX, p1FloorY);
        EndPattern1Flight();
        body.linearVelocity = Vector2.zero;
        SlamHit();
        ScreenShake.Shake(0.45f, 0.4f);   // 쾅!
        PlayBossSound(slamAttackSound);
        phase = PatternPhase.Recovery;
        PlayAnimation(P1Land, true);
    }

    // [12-01 팀원 요청] 내려찍기 착지 순간: 보스 몸보다 넓은 범위(가로 pattern1SlamWidth배, 바닥~몸 위)에 있으면 체력 pattern1SlamHearts칸
    private void SlamHit()
    {
        if (damageTarget == null || damageTarget.IsDead || playerBodyCollider == null || !playerBodyCollider.isActiveAndEnabled) return;
        Vector2 offset = (Vector2)bossBodyCollider.bounds.center - body.position;   // 몸 충돌 칸의 위치 차이 (방금 옮긴 자리에 맞춤)
        Vector2 size = bossBodyCollider.bounds.size;
        Vector2 center = new Vector2(p1TargetX, p1FloorY) + offset;
        Bounds slam = new Bounds(center, new Vector3(size.x * pattern1SlamWidth, size.y + 0.6f, 10f));
        if (slam.Intersects(playerBodyCollider.bounds))
            damageTarget.TakeHeartsFrom(pattern1SlamHearts, center);
    }

    // 카메라 위쪽 끝보다 보스 몸 높이만큼 더 위 (완전히 안 보이게)
    private float OffScreenY()
    {
        Camera cam = Camera.main;
        float extra = bossBodyCollider.bounds.size.y + 2f;
        if (spriteRenderer != null) extra = Mathf.Max(extra, spriteRenderer.bounds.size.y + 1f);
        if (cam == null || !cam.orthographic) return p1FloorY + 20f;
        return Mathf.Max(p1FloorY + 6f, cam.transform.position.y + cam.orthographicSize + extra);
    }

    // 플레이어 x 자리. 벽에 너무 붙어 있으면 보스 몸이 벽에 박히지 않게 안쪽으로 당김
    private float PlayerLandingX()
    {
        float x = playerBodyCollider != null ? playerBodyCollider.bounds.center.x : body.position.x;
        float half = bossBodyCollider.bounds.extents.x;
        float offset = bossBodyCollider.bounds.center.x - body.position.x;   // 몸 중심과 Rigidbody 위치 차이
        float probeY = p1FloorY + (bossBodyCollider.bounds.center.y - body.position.y);
        Vector2 from = new Vector2(x, probeY);
        float left = WallDistance(from, Vector2.left), right = WallDistance(from, Vector2.right);
        if (left < half) x += half - left;
        else if (right < half) x -= half - right;
        return x - offset;
    }

    private float WallDistance(Vector2 from, Vector2 dir)
    {
        float best = 50f;
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(from, dir, best))
        {
            Collider2D c = hit.collider;
            if (c == null || c.isTrigger || c.attachedRigidbody == body) continue;
            if (c.GetComponentInParent<PlayerController>() != null) continue;
            if (c.GetComponentInParent<EnemyBase>() != null) continue;
            best = Mathf.Min(best, hit.distance);
        }
        return best;
    }

    // 물리 다시 켜기 + 그림자 치우기 (내려찍기 끝 / 상태가 바뀔 때)
    private void EndPattern1Flight()
    {
        ShowShadow(false);
        if (!p1Kinematic || body == null) return;
        p1Kinematic = false;
        if (body.position.y > p1FloorY + 0.01f && currentState != BossState.Pattern1)
            body.position = new Vector2(body.position.x, p1FloorY);   // 하늘에 있다가 끊기면 바닥으로 돌려놓음
        body.bodyType = RigidbodyType2D.Dynamic;
        body.linearVelocity = Vector2.zero;
    }

    // 떨어질 자리 표시 (바닥의 붉은 경고 빛, 떨어질 때가 가까울수록 커지고 진해짐)
    private void ShowShadow(bool show)
    {
        if (!show) { if (p1Shadow != null) p1Shadow.SetActive(false); return; }
        if (p1Shadow == null)
        {
            p1Shadow = new GameObject("보스 내려찍기 그림자");
            SpriteRenderer sr = p1Shadow.AddComponent<SpriteRenderer>();
            sr.sprite = ShadowSprite();
            if (spriteRenderer != null)
            {
                sr.sharedMaterial = spriteRenderer.sharedMaterial;   // 보스 그림과 같은 재질 (같은 방식으로 그려지게)
                sr.sortingLayerID = spriteRenderer.sortingLayerID;
                sr.sortingOrder = spriteRenderer.sortingOrder - 1;
            }
        }
        p1Shadow.SetActive(true);
        UpdateShadow(0f);
    }

    private void UpdateShadow(float k)
    {
        if (p1Shadow == null || !p1Shadow.activeSelf) return;
        float width = bossBodyCollider.bounds.size.x * Mathf.Lerp(0.8f, 1.5f, k);
        float bottom = p1FloorY + (bossBodyCollider.bounds.min.y - body.position.y);
        float centerX = p1TargetX + (bossBodyCollider.bounds.center.x - body.position.x);
        float z = spriteRenderer != null ? spriteRenderer.transform.position.z : 0f;
        p1Shadow.transform.position = new Vector3(centerX, bottom + 0.12f, z);
        p1Shadow.transform.localScale = new Vector3(width, width * 0.3f, 1f);
        // 밝은 빨강 + 깜박임 (떨어질 때가 가까울수록 빨리). 어두운 색은 붉은 바닥에서 안 보였음
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(10f, 28f, k));
        SpriteRenderer shadowRenderer = p1Shadow.GetComponent<SpriteRenderer>();
        shadowRenderer.color = new Color(1f, Mathf.Lerp(0.35f, 0.15f, k), 0.2f, Mathf.Lerp(0.45f, 0.9f, k) * Mathf.Lerp(0.6f, 1f, pulse));
    }

    private static Sprite ShadowSprite()
    {
        if (shadowSprite != null) return shadowSprite;
        const int w = 64, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, a * 1.6f)));
            }
        tex.Apply();
        shadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
        return shadowSprite;
    }

    private void UpdatePattern2()
    {
        if (phase == PatternPhase.Active)
        {
            body.linearVelocity = new Vector2(pattern2Direction * pattern2DashSpeed, body.linearVelocity.y);
            return;
        }
        // [11-29 연출] 제자리에서 굴러가며 예열: 처음엔 천천히 돌다 점점 빨라지고 몸이 떨림 → 끝나면 한 번에 빠르게 벽까지 날아감
        if (pattern2SpinningUp)
        {
            StopHorizontal();
            pattern2SpinUpLeft -= Time.fixedDeltaTime;
            float k = 1f - Mathf.Clamp01(pattern2SpinUpLeft / Mathf.Max(0.01f, pattern2SpinUpDuration));
            animator.speed = Mathf.Lerp(0.4f, 2.2f, k);
            ShakeSprite(0.03f + 0.07f * k);
            if (pattern2SpinUpLeft > 0f) return;
            pattern2SpinningUp = false;
            RestoreSprite();
            animator.speed = 2.2f;   // 날아가는 동안 빠르게 구름
            phase = PatternPhase.Active;
            body.linearVelocity = new Vector2(pattern2Direction * pattern2DashSpeed, body.linearVelocity.y);
            return;
        }
        StopHorizontal();
        phaseRemaining -= Time.fixedDeltaTime;
        if (phaseRemaining > 0f) return;
        if (phase == PatternPhase.Ready)
        {
            if (!IsGrounded()) return;
            pattern2SpinningUp = true;
            PlayBossSound(dashSound);   // [11-29] 예열 시작에 틀어야 소리가 가장 커지는 순간(약 1.2초)과 날아가는 순간이 맞음
            pattern2SpinUpLeft = pattern2SpinUpDuration;
            PlayAnimation(P2Roll, true);
        }
        else if (phase == PatternPhase.Recovery) OnPattern2End();
    }

    // 예열 중 몸 떨림 (그림만 흔듦, 충돌·위치는 그대로)
    private void ShakeSprite(float amount)
    {
        if (spriteRenderer == null || spriteRenderer.transform == transform) return;
        if (!spriteBaseSaved) { spriteBaseLocal = spriteRenderer.transform.localPosition; spriteBaseSaved = true; }
        spriteRenderer.transform.localPosition = spriteBaseLocal + (Vector3)(Random.insideUnitCircle * amount);
    }

    private void RestoreSprite()
    {
        if (!spriteBaseSaved || spriteRenderer == null) return;
        spriteRenderer.transform.localPosition = spriteBaseLocal;
    }

    public void NotifyPattern2Contact(Collider2D other)
    {
        if (!enabled || currentHP <= 0 || currentState != BossState.Pattern2 ||
            phase != PatternPhase.Active || other == null || other.tag != pattern2StopTag) return;
        // 자식의 넓은 센서가 먼저 벽에 닿아도 몸이 닿기 전에는 멈추지 않습니다.
        ColliderDistance2D distance = bossBodyCollider.Distance(other);
        if (!distance.isValid || distance.distance > 0.01f) return;
        StopHorizontal();
        phase = PatternPhase.Recovery;
        phaseRemaining = pattern2StopDuration;
        animator.speed = 1f;
        PlayBossSound(stunSound);
        PlayAnimation(P2Stop, true);
        SetFacing(-pattern2Direction);
    }

    private void UpdatePattern3()
    {
        if (phase == PatternPhase.Ready)
        {
            StopHorizontal();
            if (!AnimationFinished(P3Ready) || !IsGrounded()) return;
            phase = PatternPhase.Active;
            // [11-30 사용자] 튕기는 길이 매번 같지 않게: 처음 뛰는 각도를 ±15도 무작위 (45도면 30~60도)
            float angle = (pattern3LaunchAngle + Random.Range(-pattern3RandomAngle * 0.75f, pattern3RandomAngle * 0.75f)) * Mathf.Deg2Rad;
            ApplyPattern3Impulse(new Vector2(facingDirection * Mathf.Cos(angle), Mathf.Sin(angle)));
            PlayAnimation(P3Jump);
            return;
        }
        if (phase == PatternPhase.Recovery)
        {
            StopHorizontal();
            phaseRemaining -= Time.fixedDeltaTime;
            if (phaseRemaining <= 0f) OnPattern3End();
            return;
        }
        if (phase != PatternPhase.Active) return;
        // [버그 수정 11-29] 바닥에서 거의 멈추면(튕길 속도가 없어) 충돌로 인정되지 않아 패턴 3이 영원히 안 끝나던 것
        // → 땅 위에서 0.4초 넘게 거의 멈춰 있으면 착지한 것으로 보고 끝냄
        if (IsGrounded() && body.linearVelocity.sqrMagnitude < 0.25f)
        {
            pattern3StallTime += Time.fixedDeltaTime;
            if (pattern3StallTime > 0.4f)
            {
                pattern3StallTime = 0f;
                body.linearVelocity = Vector2.zero;
                phase = PatternPhase.Recovery;
                phaseRemaining = pattern3ImpactDuration;
                PlayAnimation(P3Floor, true);
                return;
            }
        }
        else pattern3StallTime = 0f;
        pattern3IncomingVelocity = body.linearVelocity;
        // 충돌 포즈가 이동 애니메이션에 즉시 덮이지 않게 합니다.
        if (Time.time < impactUntil) return;
        if (body.linearVelocity.y < -0.01f) PlayAnimation(P3Down);
        else if (body.linearVelocity.y > 0.01f)
            PlayAnimation(pattern3BounceCount == 0 ? P3Jump : P3Up);
    }

    private bool IsPattern3Surface(Collider2D other)
    {
        if (other == null || other.isTrigger) return false;
        string tagName = other.tag;
        return tagName == "Ground" || tagName == pattern2StopTag ||
               tagName == "BoosRoomDashFloor" || tagName == "BoseRoomDashFloor";
    }

    public void NotifyPattern3Collision(Collision2D collision)
    {
        if (!enabled || currentHP <= 0 || currentState != BossState.Pattern3 ||
            phase != PatternPhase.Active || !IsPattern3Surface(collision.collider) ||
            pattern3LastBounceTime == Time.fixedTime) return;
        Vector2 incoming = pattern3IncomingVelocity;
        if (incoming.sqrMagnitude < 0.001f) return;
        Vector2 normal = Vector2.zero;
        float strongestApproach = -0.01f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 candidate = collision.GetContact(i).normal;
            float approach = Vector2.Dot(incoming, candidate);
            if (approach < strongestApproach)
            {
                strongestApproach = approach;
                normal = candidate;
            }
        }
        if (normal.sqrMagnitude < 0.5f) return;
        PlayBossSound(movementLandingSound);
        bool floor = normal.y > 0.5f && incoming.y < 0f;
        bool ceiling = normal.y < -0.5f && incoming.y > 0f;

        if (pattern3BounceCount >= pattern3BounceLimit)
        {
            if (floor)
            {
                body.linearVelocity = Vector2.zero;
                phase = PatternPhase.Recovery;
                phaseRemaining = pattern3ImpactDuration;
                PlayAnimation(P3Floor, true);
                ScreenShake.Shake(0.4f, 0.3f);
            }
            return;
        }
        Vector2 reflected = Vector2.Reflect(incoming.normalized, normal).normalized;
        // [11-30 사용자] 튕길 때마다 방향을 ±pattern3RandomAngle도 무작위로 틀어서 길이 정해져 있지 않게
        reflected = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-pattern3RandomAngle, pattern3RandomAngle)) * reflected);
        float xSign = reflected.x < 0f ? -1f : reflected.x > 0f ? 1f : facingDirection;
        float ySign = reflected.y < 0f ? -1f : 1f;
        reflected = new Vector2(xSign * Mathf.Max(Mathf.Abs(reflected.x), pattern3MinAxis),
            ySign * Mathf.Max(Mathf.Abs(reflected.y), pattern3MinAxis)).normalized;
        if (Vector2.Dot(reflected, normal) <= 0f)
            reflected = Vector2.Reflect(incoming.normalized, normal).normalized;
        pattern3LastBounceTime = Time.fixedTime;
        pattern3BounceCount++;
        ApplyPattern3Impulse(reflected);
        ScreenShake.Shake(0.3f, 0.22f);   // [11-29 연출] 벽·천장·바닥에 부딪힐 때마다 쾅
        if (floor || ceiling)
        {
            impactUntil = Time.time + pattern3ImpactDuration;
            PlayAnimation(floor ? P3Floor : P3Ceiling, true);
        }
        else if (Time.time >= impactUntil)
            PlayAnimation(reflected.y > 0f ? P3Up : P3Down);
    }

    private void ApplyPattern3Impulse(Vector2 direction)
    {
        body.linearVelocity = Vector2.zero;
        body.AddForce(direction.normalized * pattern3Impulse, ForceMode2D.Impulse);
        pattern3IncomingVelocity = direction.normalized * (pattern3Impulse / body.mass);
        if (Mathf.Abs(direction.x) > 0.001f) SetFacing(direction.x > 0f ? 1 : -1);
    }

    private void OnCollisionEnter2D(Collision2D collision) { ReportCollision(collision); }
    private void OnCollisionStay2D(Collision2D collision) { ReportCollision(collision); }
    private void ReportCollision(Collision2D collision)
    {
        NotifyPattern2Contact(collision.collider);
        NotifyPattern3Collision(collision);
    }
    private void OnTriggerEnter2D(Collider2D other) { NotifyPattern2Contact(other); }
    private void OnTriggerStay2D(Collider2D other) { NotifyPattern2Contact(other); }

    private void SetPatternCooldown(BossState state)
    {
        if (state == BossState.Pattern1) pattern1Cooldown = pattern1Interval;
        else if (state == BossState.Pattern2) pattern2Cooldown = pattern2Interval;
        else if (state == BossState.Pattern3) pattern3Cooldown = pattern3Interval;
    }

    // 기존 센서와의 호환용 공개 메서드. 조기 애니메이션 이벤트로 종료되지 않게 검사합니다.
    public void OnPattern1End()
    {
        if (phase == PatternPhase.Recovery && AnimationFinished(P1Land)) FinishPattern(BossState.Pattern1);
    }
    public void OnPattern2End()
    {
        if (phase == PatternPhase.Recovery && phaseRemaining <= 0f) FinishPattern(BossState.Pattern2);
    }
    public void OnPattern3End()
    {
        if (phase == PatternPhase.Recovery && phaseRemaining <= 0f) FinishPattern(BossState.Pattern3);
    }
    private void FinishPattern(BossState expected)
    {
        if (currentState != expected) return;
        if (currentHP <= 0) { ChangeState(BossState.Death); return; }
        SetPatternCooldown(expected);
        patternGapRemaining = patternGap;
        currentState = BossState.Walk;
        EnterState();
    }

    public void NotifyPlayerAttack(int damageValue) { Damaged(damageValue); }
    public void TakeDamage(int damageValue) { Damaged(damageValue); }
    public void Damaged(int damageValue)
    {
        if (!enabled || currentState == BossState.Death || damageValue <= 0) return;
        if (currentHP <= 0) { ChangeState(BossState.Death); return; }
        PlayBossSound(hitSound);
        if (currentState == BossState.Waiting)
        {
            waitingHitCount++;
            if (waitingHitCount >= hitsRequiredToStart) ChangeState(BossState.Walk);
            return;
        }
        currentHP = Mathf.Max(0, currentHP - damageValue);
        if (currentHP <= 0) ChangeState(BossState.Death);
        Debug.Log(
    $"[보스 피격 호출] 상태={currentState}, 피해={damageValue}, " +$"누적={waitingHitCount}, 시작기준={hitsRequiredToStart}\n{System.Environment.StackTrace}",
    this);
    }

    private void EnterDeath()
    {
        wasTouchingPlayer = false;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeAll;
        foreach (Collider2D collider in body.GetComponentsInChildren<Collider2D>(true))
            if (collider.attachedRigidbody == body) collider.isTrigger = true;
        PlayRandomDeathSound();
        PlayAnimation(Dead, true);
        // 삭제되기 전에 보스방에 처치를 알립니다.
        Defeated?.Invoke();
    }

    private void RefreshPlayerTarget()
    {
        if (damageTarget != null && playerBodyCollider != null &&
            playerBodyCollider.isActiveAndEnabled &&
            playerBodyCollider.GetComponentInParent<PlayerController>() == damageTarget) return;
        damageTarget = FindFirstObjectByType<PlayerController>();
        wasTouchingPlayer = false;
        if (damageTarget == null) { playerBodyCollider = null; return; }
        if (playerBodyCollider != null && playerBodyCollider.isActiveAndEnabled &&
            playerBodyCollider.GetComponentInParent<PlayerController>() == damageTarget) return;
        playerBodyCollider = null;
        foreach (Collider2D candidate in damageTarget.GetComponentsInChildren<Collider2D>())
        {
            if (candidate.isActiveAndEnabled && !candidate.isTrigger)
            {
                playerBodyCollider = candidate;
                break;
            }
        }
    }

    private void UpdateContactDamage()
    {
        if (currentState == BossState.Waiting || currentState == BossState.Death ||
            playerBodyCollider == null || !playerBodyCollider.isActiveAndEnabled ||
            !bossBodyCollider.isActiveAndEnabled)
        {
            wasTouchingPlayer = false;
            return;
        }
        ColliderDistance2D distance = bossBodyCollider.Distance(playerBodyCollider);
        // [11-30 사용자] 몸 닿음 피해 범위가 그림보다 넓어서 C로 내려찍은 뒤 맞던 것:
        //   ① 가장자리를 스치는 건 안 맞고 contactInset만큼 파고들어야 맞음
        //   ② 무적(C 공격 중·맞은 직후)이 끝난 뒤 contactGraceTime 동안은 몸 닿음 피해 없음 (빠져나갈 시간)
        // 내려찍기(패턴 1) 중에는 스치기만 해도 맞고 체력 pattern1SlamHearts칸 [12-01 팀원 요청]
        bool slamming = currentState == BossState.Pattern1;
        bool touching = distance.isValid && distance.distance <= (slamming ? 0f : -contactInset);
        if (damageTarget != null && damageTarget.IsInvincible) lastPlayerInvincibleTime = Time.time;
        bool grace = Time.time - lastPlayerInvincibleTime < contactGraceTime;
        if (touching && !wasTouchingPlayer && !grace && damageTarget != null && !damageTarget.IsDead)
        {
            if (slamming) damageTarget.TakeHeartsFrom(pattern1SlamHearts, bossBodyCollider.bounds.center);
            else if (contactDamage > 0) damageTarget.TakeDamageFrom(contactDamage, bossBodyCollider.bounds.center);
        }
        wasTouchingPlayer = touching;
    }

    private void OnDestroy()
    {
        if (p1Shadow != null) Destroy(p1Shadow);
    }

    private void OnDisable()
    {
        if (p1Shadow != null) p1Shadow.SetActive(false);
        wasTouchingPlayer = false;
        if (body != null) body.linearVelocity = Vector2.zero;
    }

    private bool HandleDebugKeys()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null) return false;
        if (keyboard.qKey.wasPressedThisFrame) DebugChangeState(BossState.Waiting);
        else if (keyboard.eKey.wasPressedThisFrame) DebugChangeState(BossState.Walk);
        else if (keyboard.rKey.wasPressedThisFrame) DebugChangeState(BossState.Pattern1);
        else if (keyboard.aKey.wasPressedThisFrame) DebugChangeState(BossState.Pattern2);
        else if (keyboard.sKey.wasPressedThisFrame) DebugChangeState(BossState.Pattern3);
        else if (keyboard.dKey.wasPressedThisFrame) DebugChangeState(BossState.Death);
        else return false;
        return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Q)) DebugChangeState(BossState.Waiting);
        else if (Input.GetKeyDown(KeyCode.E)) DebugChangeState(BossState.Walk);
        else if (Input.GetKeyDown(KeyCode.R)) DebugChangeState(BossState.Pattern1);
        else if (Input.GetKeyDown(KeyCode.A)) DebugChangeState(BossState.Pattern2);
        else if (Input.GetKeyDown(KeyCode.S)) DebugChangeState(BossState.Pattern3);
        else if (Input.GetKeyDown(KeyCode.D)) DebugChangeState(BossState.Death);
        else return false;
        return true;
#else
        return false;
#endif
    }

    private void DebugChangeState(BossState nextState)
    {
        if (currentState == BossState.Death || currentState == nextState) return;
        if (hasStartedCombat && nextState == BossState.Waiting) return;
        if (currentHP <= 0) nextState = BossState.Death;
        if (IsPattern(currentState)) SetPatternCooldown(currentState);
        body.linearVelocity = Vector2.zero;
        if (nextState == BossState.Waiting) waitingHitCount = 0;
        currentState = nextState;
        EnterState();
    }
}
