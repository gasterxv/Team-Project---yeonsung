using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 보스방 출구 연출 (11-29). 보스를 잡아 출구(안 보이는 벽)가 열린 뒤 플레이어가 이 영역에 들어서면:
// 조작이 멈추고 캐릭터가 저절로 오른쪽 출구 통로(메뉴 23이 만든 바닥·천장)를 따라 쭉 걸어 나감 (카메라도 따라감)
// → 그동안 화면이 점점 하얗게 밝아짐 → 다 밝아지면 팀원 GameClearTrigger.Clear()로 결과 화면(ResultScene)
// 결과 화면은 하얀 화면에서 서서히 나타남 (ResultBackdrop).
[RequireComponent(typeof(Collider2D))]
public class ExitWalkOut : MonoBehaviour
{
    [Tooltip("보스방 출구 문 (안 보이는 벽). 열려 있을 때만 동작 = 보스를 잡았을 때만")]
    public BossRoomDoor exitDoor;
    public float walkSpeed = 4.5f;
    [Tooltip("걷기 시작하고 하얗게 밝아지기 시작할 때까지 (초)")]
    public float fadeDelay = 1.6f;   // 통로를 몇 칸 걸어 들어간 뒤부터 밝아짐 (쭉 걸어 나가는 느낌)
    [Tooltip("하얗게 다 밝아질 때까지 (초)")]
    public float fadeTime = 2.4f;

    [Tooltip("출구가 열리고 이만큼(초) 지난 뒤부터 동작 (보스 터지는 중에 바로 걸어 나가지 않게)")]
    public float openDelay = 1.5f;

    bool started;
    float openSince = -1f;

    void Update()
    {
        bool open = exitDoor == null || !exitDoor.IsClosed;
        if (!open) openSince = -1f;
        else if (openSince < 0f) openSince = Time.time;
    }

    void OnTriggerEnter2D(Collider2D other) { TryStart(other); }
    void OnTriggerStay2D(Collider2D other) { TryStart(other); }

    void TryStart(Collider2D other)
    {
        if (started) return;
        if (openSince < 0f || Time.time - openSince < openDelay) return;
        PlayerController p = other.GetComponentInParent<PlayerController>();
        if (p == null || !p.isActiveAndEnabled) return;
        started = true;
        StartCoroutine(WalkOut(p));
    }

    IEnumerator WalkOut(PlayerController p)
    {
        p.enabled = false;   // 조작 멈춤 (보스 등장 연출과 같은 방식)
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        Animator anim = p.GetComponentInChildren<Animator>();
        SpriteRenderer sr = p.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.flipX = false;   // 오른쪽 보기
        if (anim != null)
        {
            int walk = Animator.StringToHash("Base Layer.Player_walk");
            if (anim.HasState(0, walk)) anim.Play(walk, 0, 0f);
            else anim.SetBool("IsMoving", true);
        }

        Image white = MakeWhite();
        float t = 0f, total = fadeDelay + fadeTime;
        while (t < total + 0.3f)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            if (rb != null) rb.linearVelocity = new Vector2(walkSpeed, rb.linearVelocity.y);
            float k = Mathf.Clamp01((t - fadeDelay) / fadeTime);
            white.color = new Color(1f, 1f, 1f, k * k * (3f - 2f * k));   // 천천히 시작해서 천천히 끝남
        }

        white.color = Color.white;
        GameClearTrigger clear = GetComponent<GameClearTrigger>();
        if (clear != null) clear.Clear();
        else GameStats.ClearGame();
    }

    static Image MakeWhite()
    {
        GameObject g = new GameObject("출구 하얀 빛");
        Canvas c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 1000;   // 상태창·아이콘까지 다 덮음
        GameObject i = new GameObject("하얀 화면", typeof(RectTransform));
        i.transform.SetParent(g.transform, false);
        RectTransform rt = (RectTransform)i.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Image img = i.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = false;
        return img;
    }
}
