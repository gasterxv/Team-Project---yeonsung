using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// [12-10] 새 UI 그림 확인용 시험 메뉴 (Play 중에만). 게임 진행·저장에는 영향 없음
public static class NewMapUiTest
{
    // GAME OVER 화면 확인: 플레이어를 바로 쓰러뜨림
    [MenuItem("Tools/새맵/테스트 이동/플레이어 쓰러뜨리기 - GAME OVER (시험)")]
    static void KillPlayer()
    {
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        if (p != null) p.KillInstantly();
        Debug.Log("[새맵 테스트] 플레이어 쓰러뜨림 " + (p != null));
    }

    // 상태창 백신 아이콘 확인: 이번 판에 보스를 잡은 것으로 침 (아이콘 하얀색)
    [MenuItem("Tools/새맵/테스트 이동/보스 잡은 것으로 치기 - 백신 하얀색 (시험)")]
    static void MarkBossDefeated()
    {
        FieldInfo f = typeof(BossRoomController).GetField("DefeatedBossKeys", BindingFlags.Static | BindingFlags.NonPublic);
        if (f != null) ((HashSet<string>)f.GetValue(null)).Add("시험|백신 아이콘");
        Debug.Log("[새맵 테스트] 보스 잡음 = " + BossRoomController.AnyBossDefeated);
    }

    // 보스 분열 체력바 확인: 플레이어를 보스방 가운데로 옮김 (들어가면 보스전 시작)
    [MenuItem("Tools/새맵/테스트 이동/보스방 안으로 (시험)")]
    static void ToBossRoom()
    {
        BossRoomController room = Object.FindFirstObjectByType<BossRoomController>();
        PlayerController p = Object.FindFirstObjectByType<PlayerController>();
        Collider2D col = room != null ? room.GetComponent<Collider2D>() : null;
        if (col == null || p == null) { Debug.LogWarning("[새맵 테스트] 보스방이나 플레이어를 못 찾음"); return; }
        Vector2 pos = new Vector2(col.bounds.center.x - col.bounds.extents.x * 0.6f, col.bounds.center.y);
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        p.transform.position = pos;
        if (rb != null) { rb.position = pos; rb.linearVelocity = Vector2.zero; }
        Physics2D.SyncTransforms();
        CameraFollow follow = Object.FindFirstObjectByType<CameraFollow>();
        if (follow != null) follow.SnapToTarget();
        Debug.Log("[새맵 테스트] 보스방으로 이동: " + pos + " (방 " + col.bounds + ")");
    }

    [MenuItem("Tools/새맵/테스트 이동/보스방 안으로 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/플레이어 쓰러뜨리기 - GAME OVER (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/보스 잡은 것으로 치기 - 백신 하얀색 (시험)", true)]
    static bool OnlyInPlay() { return EditorApplication.isPlaying; }
}
