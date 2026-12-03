using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("체력 설정 (칸 방식)")]
    public int maxHearts = 4;                   // 최대 체력 칸 수 (기본 4칸)
    public float hitInvincibleTime = 1f;        // 맞은 뒤 무적 시간(초)
    public float blinkInterval = 0.1f;          // 무적 중 깜빡이는 간격(초)

    [Header("회복약 설정")]
    public int maxRemainingHealPotion = 3;      // 최대 회복약 개수 (부활하면 이 값으로 채워짐)

    [Header("이동 설정")]
    public KeyCode moveLeftKey = KeyCode.LeftArrow;   // 왼쪽 이동 키 (왼쪽 화살표)
    public KeyCode moveRightKey = KeyCode.RightArrow; // 오른쪽 이동 키 (오른쪽 화살표)
    public float moveSpeed = 5f;

    [Header("이동 사운드")]
    [SerializeField] private AudioClip movementSound;
    private float nextMovementSoundTime;

    [Header("공격 사운드")]
    [SerializeField] private AudioClip normalAttackSound;
    [SerializeField] private AudioClip specialAttackSound;

    [Header("플레이어 동작 사운드")]
    [SerializeField] private AudioClip dashSound;
    [SerializeField] private AudioClip damageSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip landingSound;
    [SerializeField] private AudioClip healSound;

    [Header("점프 설정")]
    public KeyCode jumpKey = KeyCode.UpArrow;   // 점프 키 (위 방향키)
    public float jumpForce = 7f;

    [Header("대쉬 설정")]
    public KeyCode dashKey = KeyCode.Space; // 대쉬 키
    public float dashDistance = 3f;         // 대쉬 거리 (클수록 멀리 감)
    public float dashDuration = 0.15f;      // 대쉬 지속 시간(초) (짧을수록 빠름)
    public float dashCooldown = 0.8f;       // 쿨타임(초), 대쉬를 쓴 시점부터 계산
    public bool dashIgnoreGravity = true;   // 체크하면 공중 대쉬 중 떨어지지 않고 수평으로 감

    [Header("공격 설정 (바라보는 방향 앞쪽)")]
    public KeyCode attackKey = KeyCode.X;   // 공격 키
    public int attackDamage = 20;            // 적에게 주는 대미지 (히트박스 프리팹을 쓰면 PlayerHitbox의 값이 쓰여서 무시됨)
    public float attackRange = 1f;          // 앞쪽 사거리 (예전 방식일 때 히트박스 가로 길이)
    public float attackHeight = 1f;         // 히트박스 세로 길이 (예전 방식일 때)
    public float attackOffsetX = 0.5f;      // 플레이어 몸에서 히트박스가 시작되는 거리 (예전 방식일 때)
    public float attackOffsetY = 0f;        // 히트박스 위아래 위치 보정 (예전 방식일 때)
    public float attackHitDelay = 0.1f;     // 공격 시작 후 히트박스가 켜지는 시점(초)
    public float attackHitboxTime = 0.15f;  // 히트박스가 켜져 있는 시간(초)
    public float attackDuration = 0.4f;     // 공격 전체 시간(초), 끝나야 재공격 가능
    public LayerMask enemyLayer;            // 적이 속한 레이어 (예전 방식일 때)

    [Header("공격 히트박스 프리팹 (비워두면 코드로 범위를 검사하는 예전 방식 사용)")]
    public GameObject commonHitboxPrefab;                       // X 공격 때 생성할 히트박스 프리팹 (Player Hitbox가 Common인 것)
    public Vector2 commonHitboxOffset = new Vector2(1f, 0f);    // 플레이어 기준 생성 위치 (X는 바라보는 방향 쪽으로 적용됨)
    public GameObject fallingHitboxPrefab;                      // C 낙하 중 생성할 히트박스 프리팹 (Player Hitbox가 Falling인 것)
    public Vector2 fallingHitboxOffset = new Vector2(0f, -0.3f);// 플레이어 발밑 중앙 기준 위치
    public float fallingHitboxLingerTime = 0.1f;                // 착지한 뒤 낙하 히트박스가 남아 있는 시간(초)

    [Header("공격 모션 / 이펙트 (예전 방식일 때만 사용)")]
    public bool showAttackEffect = true;    // 공격할 때 이펙트 표시
    public Sprite attackEffectSprite;       // 비워두면 임시 노란 박스
    public Color attackEffectColor = new Color(1f, 0.9f, 0.2f, 0.6f); // 임시 박스 색 (이미지가 있으면 무시)
    public bool scaleEffectToHitbox = true; // 체크하면 이미지를 히트박스 크기에 맞춰 늘림

    [Header("특수공격(낙하공격) 설정")]
    public KeyCode specialKey = KeyCode.C;  // 특수공격 키
    public float specialCooldown = 5f;      // 쿨타임(초), 사용 시점부터 계산
    public int specialDamage = 40;           // 특수공격 대미지 (히트박스 프리팹을 쓰면 PlayerHitbox의 값이 쓰여서 무시됨)
    public float specialDriftTime = 0.1f;   // C를 누른 직후, 누르고 있는 이동 방향으로 천천히 움직이는 시간(초)
    public float specialDriftSpeed = 2f;    // 그때의 이동 속도 (이동 속도보다 작게 하면 느리게 움직임)
    public float specialHoverTime = 0.25f;  // 낙하 전에 공중에서 멈춰 있는 전체 시간(초) (이동 시간 포함)
    public float specialFallSpeed = 25f;    // 낙하 속도 (클수록 빠름)
    public float specialHitWidth = 0.3f;    // 히트박스 가로 (예전 방식일 때, 좁을수록 정중앙만 맞음)
    public float specialHitHeight = 0.6f;   // 히트박스 세로 (예전 방식일 때)
    public float specialHitOffsetY = 0f;    // 히트박스 위아래 위치 보정 (예전 방식일 때)

    [Header("특수공격 관성 설정 (특수공격 딜레이 시간 동안만 적용)")]
    public bool useSpecialInertia = true;        // 체크하면 이동 후 바로 멈추지 않고 미끄러지다 멈춤, 해제하면 바로 멈춤
    public float specialSlideDeceleration = 12f; // 미끄러지는 속도가 줄어드는 정도 (작을수록 더 오래 미끄러짐)

    [Header("화면 표시 (확인용)")]
    public bool showCooldownUI = true;       // 화면 왼쪽 아래에 쿨타임 표시
    public bool showAttackBox = true;        // 공격 중 박스 표시 여부 (Gizmos, 예전 방식일 때)
    public bool showAttackBoxAlways = false; // 공격 안 할 때도 박스 표시 여부 (Gizmos)

    // 플레이어가 사망할 때 딱 한 번 실행되는 이벤트 (예: PlayerController.OnPlayerDeath += 내함수;)
    public static event System.Action OnPlayerDeath;

    [Header("애니메이션 (Animator 파라미터 이름)")]
    [SerializeField] private string isMovingParam = "IsMoving";   // Animator의 Bool 파라미터 이름 (Idle <-> Walk)

    [Header("피격 넉백")]
    [SerializeField, Min(0f)] private float knockbackHorizontalSpeed = 7f;
    [SerializeField, Min(0f)] private float knockbackUpSpeed = 4f;
    [SerializeField, Min(0.01f)] private float knockbackDuration = 0.25f;
    private bool isKnockedBack;
    private float knockbackEndTime;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private int isMovingHash;
    private Collider2D col;
    private float moveInput;
    // 입력은 Update에서 보관하고, FixedUpdate에서 한 번만 소비합니다.
    private bool jumpRequested, dashRequested, attackRequested, specialRequested;
    private float specialInputSnapshot;
    private bool resetPhysicsRequested, stopPhysicsRequested, knockbackRequested;
    private Vector2 pendingKnockbackVelocity;
    private float dashRemaining;
    private int dashDirection;
    private float actionGravity;
    private CollisionDetectionMode2D actionCollisionMode;
    private enum SpecialPhase { Hover, Dive, Landing }
    private SpecialPhase specialPhase;
    private float specialElapsed, specialSlideX, specialDriftDirection, landingRemaining;
    private bool isGrounded;
    private bool landingSoundPending;
    private bool isAttacking;
    private int facingDir = 1;              // 1 = 오른쪽, -1 = 왼쪽
    private float defaultGravity;           // 원래 중력 값 (사망 시 복구용)
    private CollisionDetectionMode2D defaultCollisionMode;

    // 공격 이펙트 / 히트박스 (예전 방식)
    private GameObject attackEffectObj;
    private SpriteRenderer attackEffectRenderer;
    private Sprite placeholderSprite;
    private HashSet<Collider2D> attackHitSet = new HashSet<Collider2D>();

    // 지금 떠 있는 히트박스 프리팹
    private GameObject activeCommonHitbox;
    private GameObject activeFallingHitbox;

    // 체력 상태
    private int currentHealth;              // 현재 남은 체력 칸 수
    private int remainingHealPotion;        // 남은 회복약 개수
    private bool isDead;                    // 사망 여부
    private bool isHitInvincible;           // 피격 후 무적 상태
    private Color originalColor = Color.white;

    // 대쉬 상태
    private bool isDashing;                 // 대쉬 중에만 true
    private bool airDashUsed;               // 공중 대쉬를 이미 썼는지 (땅에 닿으면 false로 초기화)
    private float nextDashTime;             // 다음에 대쉬를 쓸 수 있는 시각

    // 특수공격 상태
    private bool isSpecialAttacking;        // 특수공격 전체 동안 true (멈춤 + 낙하)
    private bool isDiving;                  // 낙하 중에만 true
    private bool diveLanded;                // 낙하 중 착지했는지
    private bool isSpecialInvincible;       // 특수공격 중 무적 상태
    private float nextSpecialTime;          // 다음에 특수공격을 쓸 수 있는 시각
    private HashSet<Collider2D> specialHitSet = new HashSet<Collider2D>();

    // 무적 여부 (피격 후 무적 또는 특수공격 중 무적)
    public bool IsInvincible
    {
        get { return isHitInvincible || isSpecialInvincible; }
    }

    // 현재 남은 체력 칸 수
    public int CurrentHealth
    {
        get { return currentHealth; }
    }

    // 최대 체력 칸 수
    public int MaxHealth
    {
        get { return maxHearts; }
    }

    public int RemainingHealPotion
    {
        get { return remainingHealPotion; }
    }

    public int MaxRemainingHealPotion
    {
        get { return maxRemainingHealPotion; }
    }

    public bool IsDead
    {
        get { return isDead; }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        isMovingHash = Animator.StringToHash(isMovingParam);
        col = GetComponent<Collider2D>();

        if (movementSound == null)
        {
            movementSound = Resources.Load<AudioClip>("사운드/Player/플레이어좌우이동");
        }
        if (normalAttackSound == null)
        {
            normalAttackSound = Resources.Load<AudioClip>("사운드/Player/플레이어일반공격");
        }
        if (specialAttackSound == null)
        {
            specialAttackSound = Resources.Load<AudioClip>("사운드/Player/플레이어특수공격");
        }
        if (dashSound == null)
        {
            dashSound = Resources.Load<AudioClip>("사운드/Player/플레이어대쉬");
        }
        if (damageSound == null)
        {
            damageSound = Resources.Load<AudioClip>("사운드/Player/플레이어피격");
        }
        if (deathSound == null)
        {
            deathSound = Resources.Load<AudioClip>("사운드/Player/플레이어죽음");
        }
        if (jumpSound == null)
        {
            jumpSound = Resources.Load<AudioClip>("사운드/Player/플레이어점프");
        }
        if (landingSound == null)
        {
            landingSound = Resources.Load<AudioClip>("사운드/Player/플레이어착지");
        }
        if (healSound == null)
        {
            healSound = Resources.Load<AudioClip>("사운드/Player/플레이어회복");
        }

        defaultGravity = rb.gravityScale;
        defaultCollisionMode = rb.collisionDetectionMode;
        currentHealth = maxHearts;
        remainingHealPotion = maxRemainingHealPotion;

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        CreateAttackEffect();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        ClearInputRequests();
        moveInput = 0f;
        isDashing = isAttacking = isSpecialAttacking = isDiving = false;
        isKnockedBack = knockbackRequested = false;
        isHitInvincible = isSpecialInvincible = false;
        resetPhysicsRequested = stopPhysicsRequested = true;
        SetAttackEffectVisible(false);
        SetSpriteAlpha(1f);
        DestroyActiveHitboxes();
    }

    void OnDestroy()
    {
        if (attackEffectObj != null)
        {
            Destroy(attackEffectObj);
        }

        DestroyActiveHitboxes();
    }

    void Update()
    {
        if (Time.timeScale == 0f || isDead || isKnockedBack ||
            isDashing || isSpecialAttacking || isAttacking)
        {
            moveInput = 0f;
            ClearInputRequests();
            return;
        }
        moveInput = 0f;
        if (Input.GetKey(moveLeftKey)) moveInput -= 1f;
        if (Input.GetKey(moveRightKey)) moveInput += 1f;
        jumpRequested |= Input.GetKeyDown(jumpKey);
        dashRequested |= Input.GetKeyDown(dashKey);
        attackRequested |= Input.GetKeyDown(attackKey);
        if (Input.GetKeyDown(specialKey))
        {
            specialRequested = true;
            specialInputSnapshot = moveInput;
        }
    }

    void ClearInputRequests()
    {
        jumpRequested = dashRequested = attackRequested = specialRequested = false;
    }

    void SetFacingFromInput(float input)
    {
        if (Mathf.Abs(input) <= 0.01f) return;
        facingDir = input > 0f ? 1 : -1;
        if (spriteRenderer != null) spriteRenderer.flipX = facingDir < 0;
    }

    void FixedUpdate()
    {
        // 외부에서 요청한 물리 변경은 이곳에서 반영합니다.
        if (resetPhysicsRequested)
        {
            resetPhysicsRequested = false;
            rb.gravityScale = defaultGravity;
            rb.collisionDetectionMode = defaultCollisionMode;
        }
        if (stopPhysicsRequested)
        {
            stopPhysicsRequested = false;
            rb.linearVelocity = Vector2.zero;
        }
        if (isDead)
        {
            ClearInputRequests();
            knockbackRequested = false;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }
        if (knockbackRequested)
        {
            knockbackRequested = false;
            rb.linearVelocity = pendingKnockbackVelocity;
            knockbackEndTime = Time.fixedTime + Mathf.Max(0.01f, knockbackDuration);
        }
        if (isKnockedBack)
        {
            ClearInputRequests();
            if (Time.fixedTime >= knockbackEndTime)
            {
                isKnockedBack = false;
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
            return;
        }

        if (!isDashing && !isSpecialAttacking && !isAttacking)
        {
            SetFacingFromInput(moveInput);
            if (jumpRequested && isGrounded)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                isGrounded = false;
                lastJumpTime = Time.time;
                landingSoundPending = true;
                PlaySoundEffect(jumpSound);
            }
            // 동시에 누르면 대시 > 일반공격 > 낙하공격 순서로 하나만 실행합니다.
            if (dashRequested) TryStartDash();
            if (!isDashing && attackRequested) StartCoroutine(AttackRoutine());
            if (!isDashing && !isAttacking && specialRequested) TryStartSpecialAttack();
        }
        ClearInputRequests();

        if (isDashing) { UpdateDashPhysics(); return; }
        if (isSpecialAttacking) { UpdateSpecialPhysics(); return; }
        if (isAttacking)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
    }

    // 매 프레임 마지막에 애니메이션 상태를 갱신합니다. (Idle <-> Walk)
    void LateUpdate()
    {
        UpdateAnimation();
        UpdateMovementSound();
    }

    void UpdateMovementSound()
    {
        bool isWalking = Time.timeScale > 0f
                         && !isDead
                         && !isKnockedBack
                         && !isDashing
                         && !isSpecialAttacking
                         && !isAttacking
                         && isGrounded
                         && Mathf.Abs(moveInput) > 0.01f;

        if (!isWalking || movementSound == null || Time.time < nextMovementSoundTime)
        {
            return;
        }

        PlaySoundEffect(movementSound);
        // 한 발소리가 끝난 뒤 다음 소리를 재생해 겹치지 않게 합니다.
        nextMovementSoundTime = Time.time + Mathf.Max(movementSound.length, 0.1f);
    }

    void PlaySoundEffect(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        SoundManager soundManager = SoundManager.Instance;
        if (soundManager == null)
        {
            GameObject soundManagerObject = new GameObject("SoundManager");
            soundManager = soundManagerObject.AddComponent<SoundManager>();
        }

        soundManager.PlaySE(clip);
    }

    void UpdateAnimation()
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        // 땅 위에서 좌우로 걷는 중일 때만 걷기 애니메이션
        bool isMoving = !isDead
                        && !isKnockedBack
                        && !isDashing
                        && !isSpecialAttacking
                        && !isAttacking
                        && isGrounded
                        && Mathf.Abs(moveInput) > 0.01f;

        animator.SetBool(isMovingHash, isMoving);

        // [11-29 애니메이션] 행동별 그림: 특수공격 > 대쉬 > 공격 > 공중(올라감/떨어짐) > 걷기 > 가만히
        // Animator에 그 상태가 없으면 아무것도 안 하고 예전처럼 IsMoving(Idle <-> Walk)만 씀
        if (isDead) return;
        if (isGrounded) airTime = 0f; else airTime += Time.deltaTime;
        float vy = rb != null ? rb.linearVelocity.y : 0f;
        string next;
        if (isSpecialAttacking) next = "Player_Special";
        else if (isDashing) next = "Player_Dash";
        else if (isAttacking) next = "Player_Attack";
        else if (!isGrounded && (airTime > 0.08f || vy > 0.5f)) next = vy > 0.1f ? "Player_Jump" : "Player_Fall";   // 땅 가장자리에서 잠깐 떨어진 건 무시
        else next = isMoving ? "Player_walk" : "Player_Idle";
        bool restart = isAttacking && !wasAttackingAnim;   // 공격할 때마다 처음 장부터
        wasAttackingAnim = isAttacking;
        PlayAnimState(next, restart);
    }

    private string currentAnimState;
    private bool wasAttackingAnim;
    private float airTime;

    void PlayAnimState(string stateName, bool restart)
    {
        if (!restart && stateName == currentAnimState) return;
        int hash = Animator.StringToHash("Base Layer." + stateName);
        if (!animator.HasState(0, hash)) return;
        animator.Play(hash, 0, 0f);
        currentAnimState = stateName;
    }

    // ---------------- 체력 (칸 방식) ----------------

    // 함정, 몬스터의 공격이 이 함수를 호출합니다. (예: player.TakeDamage();)
    // 대미지 숫자는 쓰지 않아요. 어떤 숫자가 와도 한 번 맞으면 체력 한 칸이 사라집니다.
    // 보스 등 공격자의 위치를 알고 있을 때 사용합니다.
    // 기존 TakeDamage(int)는 다른 함정/몬스터와의 호환을 위해 유지합니다.
    public void TakeDamageFrom(int damage, Vector2 attackerPosition)
    {
        if (damage <= 0 || isDead || IsInvincible ||
            isKnockedBack || Time.timeScale == 0f)
            return;

        // 진행 중인 공격/대쉬가 넉백 속도를 다시 덮어쓰지 않도록 정리합니다.
        StopAllCoroutines();
        isDashing = false;
        isAttacking = false;
        isSpecialAttacking = false;
        isDiving = false;
        diveLanded = false;
        isSpecialInvincible = false;
        isHitInvincible = false;
        moveInput = 0f;
        resetPhysicsRequested = true;
        ClearInputRequests();
        SetSpriteAlpha(1f);
        SetAttackEffectVisible(false);
        DestroyActiveHitboxes();

        // 한 칸 피해, 피격 무적, 사망 및 패배 UI는 기존 처리를 사용합니다.
        TakeDamage(damage);
        if (isDead) return;

        float playerX = col != null ? col.bounds.center.x : transform.position.x;
        float differenceX = playerX - attackerPosition.x;
        float direction = Mathf.Abs(differenceX) > 0.01f
            ? Mathf.Sign(differenceX)
            : -facingDir;

        isKnockedBack = true;
        knockbackRequested = true;
        pendingKnockbackVelocity = new Vector2(
            direction * knockbackHorizontalSpeed, knockbackUpSpeed);
    }

    // [12-01 팀원 요청] 보스 내려찍기처럼 한 번에 체력 여러 칸을 깎는 공격.
    // 남는 칸을 먼저 빼고(최소 1칸 남김) 마지막 한 칸은 TakeDamageFrom으로 → 넉백·피격 무적·사망 처리는 원래대로
    public void TakeHeartsFrom(int hearts, Vector2 attackerPosition)
    {
        if (hearts <= 0 || isDead || IsInvincible || isKnockedBack || Time.timeScale == 0f)
            return;
        if (hearts > 1) currentHealth = Mathf.Max(1, currentHealth - (hearts - 1));
        TakeDamageFrom(1, attackerPosition);
    }

    public void TakeDamage(int damage = 1)
    {
        if (isDead)
        {
            return;
        }

        // 무적 중에는 대미지를 받지 않습니다. (특수공격 중, 피격 직후)
        if (IsInvincible)
        {
            Debug.Log("무적 상태라 대미지를 받지 않았어요.");
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - 1);
        Debug.Log("플레이어 피격! 체력 한 칸 사라짐 / 남은 칸: " + currentHealth + " / " + maxHearts);

        // 마지막 체력 칸을 잃으면 피격음 대신 사망음만 재생합니다.
        if (currentHealth > 0)
        {
            PlaySoundEffect(damageSound);
        }

        // TODO: 애니메이션 작업 후 여기에 animator.SetTrigger("Hurt"); 추가 예정

        if (currentHealth <= 0)
        {
            PlayerDeath();
        }
        else
        {
            StartCoroutine(HitInvincibleRoutine());
        }
    }

    // 체력 칸을 회복합니다. (숫자는 회복되는 칸 수, 기본 한 칸)
    public void Heal(int amount = 1)
    {
        if (isDead)
        {
            return;
        }

        int healthBefore = currentHealth;
        currentHealth = Mathf.Min(maxHearts, currentHealth + Mathf.Max(0, amount));
        if (currentHealth > healthBefore)
        {
            PlaySoundEffect(healSound);
        }
        Debug.Log("체력 회복! 남은 칸: " + currentHealth + " / " + maxHearts);
    }

    // 부활할 때 GameFlowManager가 호출합니다. (체력과 회복약을 최대로 되돌림)
    public void RestoreFull()
    {
        isKnockedBack = false;
        knockbackEndTime = 0f;
        knockbackRequested = false;
        resetPhysicsRequested = true;
        stopPhysicsRequested = true;
        ClearInputRequests();
        moveInput = 0f;
        currentHealth = maxHearts;
        remainingHealPotion = maxRemainingHealPotion;
        isDead = false;
        landingSoundPending = false;
        Debug.Log("부활! 체력 칸: " + currentHealth + " / " + maxHearts + ", 회복약: " + remainingHealPotion + " / " + maxRemainingHealPotion);
    }

    // 피격 후 잠깐 무적이 되고 깜빡입니다.
    IEnumerator HitInvincibleRoutine()
    {
        isHitInvincible = true;

        float endTime = Time.time + hitInvincibleTime;
        bool faded = false;

        while (Time.time < endTime)
        {
            faded = !faded;
            SetSpriteAlpha(faded ? 0.3f : 1f);
            yield return new WaitForSeconds(Mathf.Max(0.02f, blinkInterval));
        }

        SetSpriteAlpha(1f);
        isHitInvincible = false;
    }

    void SetSpriteAlpha(float alpha)
    {
        if (spriteRenderer == null)
        {
            return;
        }

        Color c = originalColor;
        c.a = alpha;
        spriteRenderer.color = c;
    }

    // 혈류처럼 닿으면 바로 죽는 곳에서 호출합니다. 무적이어도 체력과 상관없이 즉사합니다.
    public void KillInstantly()
    {
        if (isDead)
        {
            return;
        }

        currentHealth = 0;
        PlayerDeath();
    }

    // 체력이 0이 되면 실행됩니다.
    // 조작 비활성화 -> 죽음 애니메이션 -> 이벤트 1회 -> GameFlowManager가 게임오버 UI, 암전, 부활을 진행합니다.
    public void PlayerDeath()
    {
        if (isDead)
        {
            return; // 한 번만 실행
        }

        isDead = true;
        isKnockedBack = false;
        landingSoundPending = false;
        PlaySoundEffect(deathSound);
        Debug.Log("플레이어 사망!");

        // 1) 모든 조작 비활성화: 진행 중이던 대쉬, 공격, 특수공격, 깜빡임을 멈추고 상태를 정리
        StopAllCoroutines();
        isDashing = false;
        isAttacking = false;
        isSpecialAttacking = false;
        isDiving = false;
        isSpecialInvincible = false;
        isHitInvincible = false;
        resetPhysicsRequested = true;
        ClearInputRequests();
        stopPhysicsRequested = true;
        knockbackRequested = false;
        SetSpriteAlpha(1f);
        SetAttackEffectVisible(false);
        DestroyActiveHitboxes();

        // 2) 죽음 애니메이션
        // TODO: 애니메이션 작업 후 여기에 animator.SetTrigger("Die"); 추가 예정

        // 3) 사망 이벤트 (한 번만 실행)
        OnPlayerDeath?.Invoke();

        // 4) 게임오버 UI -> 플레이어 제거 -> 암전 -> 체크포인트 부활
        GameFlowManager manager = GameFlowManager.Instance;
        if (manager != null)
        {
            manager.BeginDeathSequence(this);
        }
        else
        {
            Debug.LogError("씬에 GameFlowManager가 없어요! 빈 오브젝트를 만들어 GameFlowManager 스크립트를 붙여주세요.");
        }
    }

    // ---------------- 대쉬 ----------------

    void TryStartDash()
    {
        if (Time.time < nextDashTime)
        {
            Debug.Log("대쉬 쿨타임 중! 남은 시간: " + (nextDashTime - Time.time).ToString("F1") + "초");
            return;
        }

        // 공중에서는 1회만 가능, 땅에 닿을 때까지 다시 못 씁니다.
        if (!isGrounded && airDashUsed)
        {
            Debug.Log("공중 대쉬는 땅에 닿을 때까지 다시 쓸 수 없어요.");
            return;
        }

        StartDashPhysics();
    }

    // FixedUpdate에서만 호출합니다.
    void StartDashPhysics()
    {
        isDashing = true;
        PlaySoundEffect(dashSound);
        nextDashTime = Time.fixedTime + Mathf.Max(0f, dashCooldown);
        if (!isGrounded) airDashUsed = true;
        dashDirection = facingDir;
        dashRemaining = Mathf.Max(0.01f, dashDuration);
        actionGravity = rb.gravityScale;
        actionCollisionMode = rb.collisionDetectionMode;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (dashIgnoreGravity) rb.gravityScale = 0f;
    }

    void UpdateDashPhysics()
    {
        if (dashRemaining <= 0f)
        {
            isDashing = false;
            rb.gravityScale = actionGravity;
            rb.collisionDetectionMode = actionCollisionMode;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }
        // 마지막 물리 프레임을 보정하여 설정한 거리를 초과하지 않습니다.
        float portion = Mathf.Min(1f, dashRemaining / Time.fixedDeltaTime);
        float speed = dashDistance / Mathf.Max(0.01f, dashDuration);
        rb.linearVelocity = new Vector2(dashDirection * speed * portion,
            dashIgnoreGravity ? 0f : rb.linearVelocity.y);
        dashRemaining = Mathf.Max(0f, dashRemaining - Time.fixedDeltaTime);
    }

    // ---------------- 일반 공격 (앞쪽) ----------------

    // 공격 흐름: 공격 시작 -> (Attack Hit Delay) -> 히트박스 켜짐 -> (Attack Hitbox Time) -> 꺼짐 -> 남은 시간 대기 -> 재공격 가능
    // Common Hitbox Prefab이 있으면 그 프리팹을 생성해서 쓰고, 없으면 코드로 범위를 검사하는 예전 방식을 씁니다.
    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        attackHitSet.Clear();
        PlaySoundEffect(normalAttackSound);
        Debug.Log("공격 시작!");

        // TODO: 애니메이션 작업 후 여기에 animator.SetTrigger("Attack"); 추가 예정

        yield return new WaitForSeconds(attackHitDelay);

        int dir = facingDir;

        if (commonHitboxPrefab != null)
        {
            // [히트박스 프리팹 방식] 대미지는 프리팹의 PlayerHitbox가 알려주고, 보스 등이 그 값을 읽어서 받습니다.
            Vector3 spawnPos = transform.position + new Vector3(dir * commonHitboxOffset.x, commonHitboxOffset.y, 0f);
            activeCommonHitbox = SpawnHitbox(commonHitboxPrefab, spawnPos, dir);
            Debug.Log("일반 공격 히트박스 프리팹 생성!");

            yield return new WaitForSeconds(Mathf.Max(attackHitboxTime, Time.fixedDeltaTime));

            if (activeCommonHitbox != null)
            {
                Destroy(activeCommonHitbox);
            }
            activeCommonHitbox = null;
        }
        else
        {
            // [예전 방식] 코드로 범위를 검사해서 TakeDamage(숫자)를 부릅니다.
            SetAttackEffectVisible(true);

            float endTime = Time.time + Mathf.Max(attackHitboxTime, Time.fixedDeltaTime);
            while (Time.time < endTime)
            {
                UpdateAttackEffect(dir);
                AttackHitCheck(dir);
                yield return new WaitForFixedUpdate();
            }

            SetAttackEffectVisible(false);
            Debug.Log("공격 범위 안에 감지된 적 수: " + attackHitSet.Count);
        }

        float remain = attackDuration - attackHitDelay - attackHitboxTime;
        yield return new WaitForSeconds(Mathf.Max(0f, remain));

        isAttacking = false;
        Debug.Log("공격 끝! 다시 공격 가능");
    }

    // [예전 방식] 히트박스 안의 적에게 대미지를 줍니다. (한 번 공격에 적 하나당 1회만)
    void AttackHitCheck(int dir)
    {
        Vector2 center = GetAttackCenter(dir);
        Vector2 size = new Vector2(attackRange, attackHeight);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, enemyLayer);
        foreach (Collider2D hit in hits)
        {
            if (attackHitSet.Add(hit))
            {
                Debug.Log("공격 적중: " + hit.name);
                // 적 스크립트에 TakeDamage(int) 함수가 있으면 호출됩니다.
                hit.SendMessageUpwards("TakeDamage", attackDamage, SendMessageOptions.DontRequireReceiver);
            }
        }
    }

    Vector2 GetAttackCenter(int dir)
    {
        return new Vector2(
            transform.position.x + dir * (attackOffsetX + attackRange * 0.5f),
            transform.position.y + attackOffsetY
        );
    }

    // ---------------- 히트박스 프리팹 ----------------

    // 히트박스 프리팹을 월드에 생성합니다. (플레이어의 자식으로 만들지 않아서 함정, 체크포인트 등이 플레이어로 착각하지 않아요)
    GameObject SpawnHitbox(GameObject prefab, Vector3 position, int dir)
    {
        GameObject obj = Instantiate(prefab, position, Quaternion.identity);

        // 바라보는 방향이 왼쪽이면 이미지와 히트박스를 좌우로 뒤집습니다.
        Vector3 scale = obj.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (dir < 0 ? -1f : 1f);
        obj.transform.localScale = scale;

        // 닿았다는 신호(Trigger)가 가려면 Rigidbody2D가 하나 필요해서, 없으면 움직이지 않는 Kinematic으로 붙입니다.
        if (obj.GetComponent<Rigidbody2D>() == null)
        {
            Rigidbody2D body = obj.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }

        return obj;
    }

    // 낙하 히트박스 위치: 캐릭터 콜라이더의 발밑 중앙 + Falling Hitbox Offset
    Vector2 GetFallingHitboxPosition()
    {
        Collider2D c = (col != null) ? col : GetComponent<Collider2D>();
        float bottomY = (c != null) ? c.bounds.min.y : transform.position.y;
        float centerX = (c != null) ? c.bounds.center.x : transform.position.x;

        return new Vector2(centerX + fallingHitboxOffset.x, bottomY + fallingHitboxOffset.y);
    }

    void MoveFallingHitbox()
    {
        if (activeFallingHitbox == null)
        {
            return;
        }

        Vector2 pos = GetFallingHitboxPosition();
        activeFallingHitbox.transform.position = new Vector3(pos.x, pos.y, transform.position.z);
    }

    void DestroyActiveHitboxes()
    {
        if (activeCommonHitbox != null)
        {
            Destroy(activeCommonHitbox);
        }

        if (activeFallingHitbox != null)
        {
            Destroy(activeFallingHitbox);
        }

        activeCommonHitbox = null;
        activeFallingHitbox = null;
    }

    // ---------------- 공격 이펙트 (예전 방식) ----------------

    void CreateAttackEffect()
    {
        attackEffectObj = new GameObject("AttackEffect");
        attackEffectRenderer = attackEffectObj.AddComponent<SpriteRenderer>();
        attackEffectRenderer.enabled = false;

        if (spriteRenderer != null)
        {
            attackEffectRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            attackEffectRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
        }
    }

    // 이미지가 없을 때 쓰는 1x1 크기의 흰 네모
    Sprite GetPlaceholderSprite()
    {
        if (placeholderSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            placeholderSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                tex.width
            );
        }

        return placeholderSprite;
    }

    void SetAttackEffectVisible(bool visible)
    {
        if (attackEffectRenderer == null)
        {
            return;
        }

        attackEffectRenderer.enabled = visible && showAttackEffect;
    }

    // 이펙트를 히트박스 위치와 크기에 맞춥니다.
    void UpdateAttackEffect(int dir)
    {
        if (attackEffectRenderer == null)
        {
            return;
        }

        bool hasImage = (attackEffectSprite != null);
        Sprite s = hasImage ? attackEffectSprite : GetPlaceholderSprite();

        attackEffectRenderer.sprite = s;
        attackEffectRenderer.color = hasImage ? Color.white : attackEffectColor;
        attackEffectRenderer.flipX = (dir < 0);

        Vector2 center = GetAttackCenter(dir);
        attackEffectObj.transform.position = new Vector3(center.x, center.y, transform.position.z);

        if (scaleEffectToHitbox)
        {
            Vector2 spriteSize = s.bounds.size;
            float scaleX = attackRange / Mathf.Max(0.0001f, spriteSize.x);
            float scaleY = attackHeight / Mathf.Max(0.0001f, spriteSize.y);
            attackEffectObj.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        }
        else
        {
            attackEffectObj.transform.localScale = Vector3.one;
        }
    }

    // ---------------- 특수공격 (낙하공격) ----------------

    void TryStartSpecialAttack()
    {
        if (isGrounded)
        {
            Debug.Log("특수공격은 공중에서만 사용할 수 있어요.");
            return;
        }

        if (Time.time < nextSpecialTime)
        {
            Debug.Log("특수공격 쿨타임 중! 남은 시간: " + (nextSpecialTime - Time.time).ToString("F1") + "초");
            return;
        }

        // C를 누른 순간 누르고 있던 이동 방향(왼쪽 -1, 오른쪽 1, 없으면 0)을 넘겨줍니다.
        StartSpecialPhysics(specialInputSnapshot);
    }

    // 특수공격 흐름: 공중에서 멈춤(처음 잠깐은 이동 방향으로 천천히 이동, 이후 관성으로 미끄러지며 멈춤) -> 최대 속도로 수직 낙하 -> 착지
    // 준비 → 낙하 → 착지 대기를 모두 FixedUpdate에서 진행합니다.
    void StartSpecialPhysics(float driftInput)
    {
        isSpecialAttacking = true;
        PlaySoundEffect(specialAttackSound);
        isSpecialInvincible = true;
        isDiving = false;
        diveLanded = false;
        specialHitSet.Clear();
        nextSpecialTime = Time.fixedTime + Mathf.Max(0f, specialCooldown);
        actionGravity = rb.gravityScale;
        actionCollisionMode = rb.collisionDetectionMode;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        specialPhase = SpecialPhase.Hover;
        specialElapsed = 0f;
        specialDriftDirection = Mathf.Abs(driftInput) > 0.01f ? Mathf.Sign(driftInput) : 0f;
        specialSlideX = specialDriftDirection * specialDriftSpeed;
        SetFacingFromInput(specialDriftDirection);
    }

    void UpdateSpecialPhysics()
    {
        if (specialPhase == SpecialPhase.Hover)
        {
            if (specialElapsed < Mathf.Max(0f, specialHoverTime))
            {
                float driftTime = Mathf.Clamp(specialDriftTime, 0f, specialHoverTime);
                if (specialElapsed < driftTime)
                    specialSlideX = specialDriftDirection * specialDriftSpeed;
                else
                    specialSlideX = useSpecialInertia
                        ? Mathf.MoveTowards(specialSlideX, 0f,
                            Mathf.Max(0f, specialSlideDeceleration) * Time.fixedDeltaTime) : 0f;
                rb.linearVelocity = new Vector2(specialSlideX, 0f);
                specialElapsed += Time.fixedDeltaTime;
                return;
            }
            specialPhase = SpecialPhase.Dive;
            isDiving = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (fallingHitboxPrefab != null)
            {
                Vector2 startPos = GetFallingHitboxPosition();
                activeFallingHitbox = SpawnHitbox(fallingHitboxPrefab,
                    new Vector3(startPos.x, startPos.y, transform.position.z), facingDir);
            }
        }

        if (specialPhase == SpecialPhase.Dive)
        {
            if (fallingHitboxPrefab != null) MoveFallingHitbox();
            else SpecialHitCheck();

            if (!diveLanded && !isGrounded)
            {
                rb.linearVelocity = new Vector2(0f, -specialFallSpeed);
                return;
            }
            rb.linearVelocity = Vector2.zero;
            isDiving = false;
            specialPhase = SpecialPhase.Landing;
            landingRemaining = fallingHitboxPrefab != null
                ? Mathf.Max(fallingHitboxLingerTime, Time.fixedDeltaTime) : 0f;
            if (landingRemaining > 0f) return;
        }

        rb.linearVelocity = Vector2.zero;
        MoveFallingHitbox();
        landingRemaining -= Time.fixedDeltaTime;
        if (landingRemaining > 0f) return;
        if (activeFallingHitbox != null) Destroy(activeFallingHitbox);
        activeFallingHitbox = null;
        rb.gravityScale = actionGravity;
        rb.collisionDetectionMode = actionCollisionMode;
        isDiving = false;
        isSpecialAttacking = false;
        isSpecialInvincible = false;
    }

    // [예전 방식] 낙하 중 캐릭터 아래 중앙의 히트박스로 적을 찾습니다. (낙하 한 번에 적 하나당 1회만 대미지)
    void SpecialHitCheck()
    {
        Vector2 center = GetSpecialHitCenter();
        Vector2 size = new Vector2(specialHitWidth, specialHitHeight);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, enemyLayer);
        foreach (Collider2D hit in hits)
        {
            if (specialHitSet.Add(hit))
            {
                Debug.Log("특수공격 적중: " + hit.name);
                hit.SendMessageUpwards("TakeDamage", specialDamage, SendMessageOptions.DontRequireReceiver);
            }
        }
    }

    // [예전 방식] 히트박스 위치: 캐릭터 콜라이더의 발밑 중앙
    Vector2 GetSpecialHitCenter()
    {
        Collider2D c = (col != null) ? col : GetComponent<Collider2D>();
        float bottomY = (c != null) ? c.bounds.min.y : transform.position.y;
        float centerX = (c != null) ? c.bounds.center.x : transform.position.x;

        return new Vector2(centerX, bottomY - specialHitHeight * 0.5f + specialHitOffsetY);
    }

    // ---------------- 화면 표시 ----------------

    // 예전 방식의 공격 범위를 화면(Gizmos)에 그려줍니다. (Game 화면에서는 Gizmos 버튼을 켜야 보입니다.)
    void OnDrawGizmos()
    {
        // 특수공격 히트박스: 낙하 중에는 하늘색 박스, 평소에는 (옵션을 켰을 때만) 주황 테두리
        bool diving = Application.isPlaying && isDiving && showAttackBox && fallingHitboxPrefab == null;
        if (diving || showAttackBoxAlways)
        {
            Gizmos.color = diving ? Color.cyan : new Color(1f, 0.5f, 0f);
            Vector3 specialSize = new Vector3(specialHitWidth, specialHitHeight, 0f);
            Vector3 specialCenter = GetSpecialHitCenter();

            if (diving)
            {
                Gizmos.DrawCube(specialCenter, specialSize);
            }
            Gizmos.DrawWireCube(specialCenter, specialSize);
        }

        // 일반 공격 박스: 공격 중에는 노란 박스, 평소에는 (옵션을 켰을 때만) 빨간 테두리
        Vector3 size = new Vector3(attackRange, attackHeight, 0f);
        bool attackingNow = Application.isPlaying && isAttacking && showAttackBox && commonHitboxPrefab == null;

        if (!attackingNow && !showAttackBoxAlways)
        {
            return;
        }

        Gizmos.color = attackingNow ? Color.yellow : Color.red;

        int dir = Application.isPlaying ? facingDir : 1;
        if (attackingNow)
        {
            Gizmos.DrawCube(GetAttackCenter(dir), size);
        }
        Gizmos.DrawWireCube(GetAttackCenter(dir), size);
    }

    // 화면 왼쪽 아래에 대쉬/특수공격 쿨타임을 표시합니다. (글자가 깨지지 않게 영어로 표시)
    // 체력 칸과 회복약은 HealthUI 스크립트가 따로 표시합니다.
    void OnGUI()
    {
        if (!showCooldownUI)
        {
            return;
        }

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 20;
        style.normal.textColor = Color.white;

        // 대쉬 표시
        float dashRemain = nextDashTime - Time.time;
        string dashText;

        if (isDashing)
        {
            dashText = "Dash : ACTIVE";
        }
        else if (dashRemain > 0f)
        {
            dashText = "Dash CD : " + dashRemain.ToString("F1") + "s";
        }
        else if (!isGrounded && airDashUsed)
        {
            dashText = "Dash : USED (land to reset)";
        }
        else
        {
            dashText = "Dash : READY";
        }

        GUI.Label(new Rect(10f, Screen.height - 70f, 400f, 30f), dashText, style);

        // 특수공격 표시
        float remain = nextSpecialTime - Time.time;
        string text;

        if (isSpecialAttacking)
        {
            text = "Special : ACTIVE";
        }
        else if (remain > 0f)
        {
            text = "Special CD : " + remain.ToString("F1") + "s";
        }
        else
        {
            text = "Special : READY";
        }

        GUI.Label(new Rect(10f, Screen.height - 40f, 400f, 30f), text, style);
    }

    // ---------------- 충돌 처리 ----------------

    // 땅(Ground 태그)에 닿으면 isGrounded를 true로, 공중 대쉬 제한도 풉니다.
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            bool touchedTopSurface = false;
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y > 0.5f)
                {
                    touchedTopSurface = true;
                    break;
                }
            }

            if (landingSoundPending && touchedTopSurface)
            {
                landingSoundPending = false;
                PlaySoundEffect(landingSound);
            }

            // 11-30 버그 수정: 예전엔 벽·천장 옆면에 닿아도 땅으로 봐서, 공중에서 벽에 붙어 있으면 C(공중 전용)가 안 됐음 → 윗면을 밟았을 때만
            if (touchedTopSurface)
            {
                isGrounded = true;
                airDashUsed = false;
            }
        }

        // 특수공격 낙하 중에 무언가의 윗면에 닿으면 착지로 처리합니다.
        if (isDiving)
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y > 0.5f)
                {
                    diveLanded = true;
                    break;
                }
            }
        }
    }

    // 땅에서 떨어지면 isGrounded를 false로
    // (버그 수정) 땅 블록 두 개에 걸쳐 서 있다가 한쪽에서만 떨어져도 '공중'이 되어 점프가 안 되던 문제
    // → 아직 다른 땅에 닿아 있으면 그대로 땅 위로 둡니다.
    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = IsStillTouchingGround(collision.collider);
        }
    }

    // (버그 수정) 땅 판정이 어긋나 땅 위에 서 있는데도 '공중'으로 남아 있으면, 땅을 밟고 있는 동안 바로잡습니다.
    void OnCollisionStay2D(Collision2D collision)
    {
        if (isGrounded || isDiving || !collision.gameObject.CompareTag("Ground")) return;
        // 막 점프한 순간은 제외 (11-30 버그 수정: 예전엔 '위로 움직이는 중'이면 제외해서, 올라가는 발판 위에서는 땅 판정이 안 돌아와 점프가 안 됐음)
        if (Time.time - lastJumpTime < 0.15f) return;
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isGrounded = true;
                airDashUsed = false;
                return;
            }
        }
    }

    private float lastJumpTime = -10f;   // 마지막으로 점프한 시각 (OnCollisionStay에서 막 점프한 순간을 가리려고)
    private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[16];

    bool IsStillTouchingGround(Collider2D leaving)
    {
        if (rb == null) return false;
        int count = rb.GetContacts(groundContacts);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = groundContacts[i].collider;
            if (other != null && other.attachedRigidbody == rb) other = groundContacts[i].otherCollider;
            if (other == null || other == leaving || other.isTrigger) continue;
            // 발밑에 닿아 있는 땅만 (옆 벽에 닿은 것은 제외)
            float feetY = col != null ? col.bounds.min.y : transform.position.y;
            if (other.CompareTag("Ground") && groundContacts[i].point.y <= feetY + 0.1f) return true;
        }
        return false;
    }
}
