using System.Collections;
using UnityEngine;

// 시험용: 점프 키(↑)를 누를 때마다 '땅 판정 / 밟은 발판이 오르는 중인지 / 실제로 떴는지'를 Console에 적음.
// 메뉴 "Tools/새맵/테스트 이동/점프 기록 켜기·끄기 (시험)"로 Play 중에만 붙음. 게임에는 영향 없음
public class JumpProbe : MonoBehaviour
{
    PlayerController player;
    Rigidbody2D rb;

    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player != null) rb = player.GetComponent<Rigidbody2D>(); }
        if (player == null || !Input.GetKeyDown(KeyCode.UpArrow)) return;
        StartCoroutine(Check());
    }

    IEnumerator Check()
    {
        bool grounded = PlayerStateReader.IsGrounded(player);
        string under = "없음";
        RaycastHit2D hit = Physics2D.Raycast((Vector2)player.transform.position + Vector2.down * 0.3f, Vector2.down, 1.2f, LayerMask.GetMask("Ground"));
        MovingPlatform mp = hit.collider != null ? hit.collider.GetComponentInParent<MovingPlatform>() : null;
        if (hit.collider != null) under = hit.collider.name;
        float py0 = mp != null ? mp.transform.position.y : 0f;
        float vyMax = -99f;
        for (float t = 0f; t < 0.15f; t += Time.deltaTime) { vyMax = Mathf.Max(vyMax, rb.linearVelocity.y); yield return null; }
        string moving = mp != null ? (mp.transform.position.y > py0 + 0.001f ? "오르는 중" : mp.transform.position.y < py0 - 0.001f ? "내리는 중" : "멈춤") : "-";
        Debug.Log("[점프 기록] 땅 판정 " + (grounded ? "O" : "X") + " / 아래 " + under + " (" + moving + ") / 점프 " + (vyMax > 8f ? "됨" : "안 됨") + " (최고 속도 " + vyMax.ToString("0.0") + ")");
    }
}
