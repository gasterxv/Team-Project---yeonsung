using System.Reflection;
using UnityEditor;
using UnityEngine;

// [12-09] 보스 분열(2페이즈) 시험용 메뉴 (Play 중에만). 게임에는 영향 없음.
// 기존 메뉴와 같이 씀: '보스 바로 처치'(살아 있는 보스 전부), '보스 벽 튕기기 바로 + 화면 찍기'(전부 동시에), '플레이어 즉사'
public static class NewMapBossSplitTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("Tools/새맵/테스트 이동/보스 분열: 작은 보스 하나만 처치 (시험)")]
    static void KillOneMini()
    {
        foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
            if (BossSplitPhase.IsMini(b) && b.CurrentState != BossController.BossState.Death)
            {
                b.TakeDamage(99999);
                Debug.Log("[보스 분열 시험] " + b.transform.root.name + " 처치");
                return;
            }
        Debug.Log("[보스 분열 시험] 살아 있는 작은 보스가 없음");
    }

    [MenuItem("Tools/새맵/테스트 이동/보스 분열: 상태 적기 (시험)")]
    static void LogState()
    {
        FieldInfo max = typeof(BossController).GetField("maxHP", F);
        FieldInfo sprite = typeof(BossController).GetField("spriteRenderer", F);
        FieldInfo body = typeof(BossController).GetField("bossBodyCollider", F);
        string s = "[보스 분열 시험] 상태";
        foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SpriteRenderer sr = sprite != null ? sprite.GetValue(b) as SpriteRenderer : null;
            Collider2D col = body != null ? body.GetValue(b) as Collider2D : null;
            s += "\n  " + b.transform.root.name + (b.gameObject.activeInHierarchy ? "" : " (꺼짐)") + (BossSplitPhase.IsMini(b) ? " [작은 보스]" : "")
               + " 상태 " + b.CurrentState + " 체력 " + b.CurrentHP + "/" + (max != null ? max.GetValue(b) : "?")
               + " 크기 " + b.transform.root.localScale.x.ToString("0.###")
               + " 몸 " + (col != null ? "x " + col.bounds.min.x.ToString("0.#") + "~" + col.bounds.max.x.ToString("0.#") + " y " + col.bounds.min.y.ToString("0.#") + "~" + col.bounds.max.y.ToString("0.#") : "?")
               + " 색 " + (sr != null ? sr.color.ToString("0.##") + " 그림 " + (sr.sprite != null ? sr.sprite.name : "없음")
                   + " 보임 " + (sr.enabled && sr.gameObject.activeInHierarchy) + " 그림자리 " + sr.transform.position.ToString("0.#") + " 그림크기 " + sr.transform.lossyScale.ToString("0.##") : "?");
        }
        FieldInfo defeated = typeof(BossRoomController).GetField("bossDefeated", F);
        foreach (BossRoomController r in Object.FindObjectsByType<BossRoomController>(FindObjectsSortMode.None))
        {
            BossSplitPhase sp = r.GetComponent<BossSplitPhase>();
            s += "\n  보스방 " + r.name + " 처치됨 " + (defeated != null ? defeated.GetValue(r) : "?") + " 분열 끝 " + (sp != null ? sp.Finished.ToString() : "없음")
               + " 출구 문 " + (r.exitDoor != null ? (r.exitDoor.IsClosed ? "닫힘" : "열림") : "없음");
        }
        foreach (BossHpBar bar in Object.FindObjectsByType<BossHpBar>(FindObjectsSortMode.None))
            s += "\n  체력바 " + bar.name + " 칸 " + bar.slot + " 보스 " + (bar.slot >= 0 ? (bar.fixedBoss != null ? bar.fixedBoss.CurrentHP.ToString() : "지워짐") : "-");
        Debug.Log(s);
    }

    [MenuItem("Tools/새맵/테스트 이동/보스 분열: 작은 보스 하나만 처치 (시험)", true)]
    [MenuItem("Tools/새맵/테스트 이동/보스 분열: 상태 적기 (시험)", true)]
    static bool OnlyInPlay() { return EditorApplication.isPlaying; }
}
