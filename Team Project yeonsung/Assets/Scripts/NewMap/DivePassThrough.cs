using System.Collections.Generic;
using UnityEngine;

// C(낙하공격)로 내려찍는 동안에는 얇은 발판을 뚫고 지나가서 가장 아래 바닥에 바로 박힘.
// - 통과: 고정 발판, 부서지는 발판 (이름에 '발판'이 들어가고 두께 1 미만, 새맵_회색상자 안)
// - 통과 안 함: 움직이는 혈소판(밑이 혈류라 위험), C 튕김 항체, C 백혈구 바닥, 두꺼운 땅
// PlayerController는 고치지 않음: 내려찍는 동안만 플레이어와 발판 사이 충돌을 꺼 두고, 끝나면 다시 켬.
public class DivePassThrough : MonoBehaviour
{
    [Tooltip("이 두께(세로) 미만인 블록만 통과")]
    public float maxThickness = 1f;

    readonly List<Collider2D> platforms = new List<Collider2D>();
    PlayerController player;
    Collider2D[] playerBodies = new Collider2D[0];
    bool ignoring;

    void Start()
    {
        CollectPlatforms();
    }

    void CollectPlatforms()
    {
        platforms.Clear();
        GameObject root = GameObject.Find("새맵_회색상자");
        if (root == null) return;
        foreach (Collider2D c in root.GetComponentsInChildren<Collider2D>(true))
        {
            if (c.isTrigger || c.bounds.size.y >= maxThickness) continue;
            if (c.GetComponent<MovingPlatform>() != null) continue;
            if (c.GetComponent<BounceAntibody>() != null || c.GetComponent<WhiteCellFloor>() != null) continue;
            if (!c.CompareTag("Ground")) continue;
            // 이름이 '발판'인 것만 (얇은 땅 턱·복도 끝 땅 등은 통과하면 안 되므로 제외)
            bool isPlatform = c.name.Contains("발판") || (c.transform.parent != null && c.transform.parent.name == "발판");
            if (!isPlatform) continue;
            platforms.Add(c);
        }
    }

    // ---- 백혈구 바닥을 깬 뒤 계속 내려찍기 ----
    // C로 백혈구 바닥을 깨면 낙하공격이 '착지'로 끝나서 1초 멈춰 버림 → 멈춤을 끝내고 가장 아래 바닥까지 빠르게 떨어뜨림
    static DivePassThrough instance;
    [Tooltip("백혈구 바닥을 깬 뒤 떨어지는 속도 (C 낙하 속도와 같게)")]
    public float slamSpeed = 25f;
    bool slamming;
    float slamTime;

    void Awake() { instance = this; }

    public static void Slam(PlayerController p)
    {
        if (instance == null || p == null) return;
        instance.slamming = true;
        instance.slamTime = 0f;
    }

    // 깬 구멍(hole) 안으로 몸을 맞춘 뒤 내려찍기를 이어감.
    // 구멍 가장자리에서 깨면 몸이 옆 땅 모서리에 걸쳐 잠깐 멈추던 문제 해결.
    public static void Slam(PlayerController p, Bounds hole)
    {
        if (p == null) return;
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        Collider2D body = null;
        foreach (Collider2D c in p.GetComponents<Collider2D>()) if (!c.isTrigger) { body = c; break; }
        if (rb != null && body != null)
        {
            float half = body.bounds.extents.x + 0.03f;
            float offset = body.bounds.center.x - rb.position.x;   // 몸 중심과 위치 차이
            float minX = hole.min.x + half, maxX = hole.max.x - half;
            float center = body.bounds.center.x;
            float target = minX <= maxX ? Mathf.Clamp(center, minX, maxX) : hole.center.x;
            if (!Mathf.Approximately(target, center))
            {
                Vector2 pos = new Vector2(target - offset, rb.position.y);
                rb.position = pos;
                p.transform.position = new Vector3(pos.x, pos.y, p.transform.position.z);
            }
        }
        Slam(p);
    }

    void FixedUpdate()
    {
        if (player == null || !player.gameObject.activeInHierarchy)
        {
            SetIgnore(false);
            slamming = false;
            player = FindFirstObjectByType<PlayerController>();
            playerBodies = player != null ? player.GetComponentsInChildren<Collider2D>(true) : new Collider2D[0];
        }
        if (player == null) return;

        if (slamming)
        {
            slamTime += Time.fixedDeltaTime;
            PlayerStateReader.EndSpecialLandingNow(player);   // 착지 멈춤 바로 끝냄
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            // 먼저 착지했는지 봄 (지난 물리 단계에서 바닥에 막혀 속도가 0이 됐으면 착지)
            bool landed = slamTime > 0.1f && PlayerStateReader.IsGrounded(player) && rb != null && rb.linearVelocity.y > -0.5f;
            if (landed || slamTime > 3f || player.IsDead) slamming = false;
            else if (rb != null && !PlayerStateReader.IsSpecialAttacking(player))
                rb.linearVelocity = new Vector2(0f, -slamSpeed);
        }

        SetIgnore(slamming || PlayerStateReader.IsDiving(player));
        FollowPlatformDuringDive();
    }

    // ---- 움직이는 발판 위에서 C를 쓰면 발판과 같이 움직임 ----
    // C는 0.25초 공중에 멈췄다가 떨어지는데, 그동안 혈소판이 옆으로 움직여서 발 밑에서 빠져나가
    // 발판을 뚫은 것처럼 혈류에 떨어졌음 (11-29 위쪽 혈류 복도). → C를 누른 순간 발 밑(아래 8칸 안)에 움직이는 발판이 있으면
    // 착지할 때까지 그 발판이 움직인 만큼 플레이어도 옆으로 옮김
    MovingPlatform followPlatform;
    Vector2 followLast;
    bool wasSpecial;

    void FollowPlatformDuringDive()
    {
        bool special = PlayerStateReader.IsSpecialAttacking(player);
        bool landing = PlayerStateReader.IsSpecialLanding(player);
        if (special && !wasSpecial) followPlatform = PlatformBelow();
        wasSpecial = special;
        if (!special || landing || followPlatform == null) { if (!special) followPlatform = null; return; }

        Vector2 now = followPlatform.transform.position;
        Vector2 delta = now - followLast;
        followLast = now;
        if (Mathf.Abs(delta.x) < 0.0001f) return;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position += new Vector2(delta.x, 0f);
    }

    MovingPlatform PlatformBelow()
    {
        Collider2D body = null;
        foreach (Collider2D c in playerBodies) if (c != null && !c.isTrigger) { body = c; break; }
        if (body == null) return null;
        Vector2 from = new Vector2(body.bounds.center.x, body.bounds.min.y - 0.05f);
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(from, Vector2.down, 8f))
        {
            if (hit.collider == null || hit.collider.isTrigger || hit.collider.GetComponentInParent<PlayerController>() != null) continue;
            MovingPlatform m = hit.collider.GetComponent<MovingPlatform>();
            if (m != null) { followLast = m.transform.position; return m; }
            return null;   // 처음 만난 게 움직이는 발판이 아니면 안 따라감
        }
        return null;
    }

    void SetIgnore(bool on)
    {
        if (on == ignoring) return;
        ignoring = on;
        foreach (Collider2D body in playerBodies)
        {
            if (body == null || body.isTrigger) continue;
            foreach (Collider2D p in platforms)
                if (p != null) Physics2D.IgnoreCollision(body, p, on);
        }
    }

    void OnDisable()
    {
        SetIgnore(false);
    }
}
