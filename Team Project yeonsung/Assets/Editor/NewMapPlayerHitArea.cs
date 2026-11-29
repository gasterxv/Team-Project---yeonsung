using UnityEditor;
using UnityEngine;

// [11-29] 플레이어 피격 판정을 몸통에 맞게: 지름 0.8칸 동그라미 → 가로 0.95 × 세로 1.26칸 캡슐 (머리 끝까지).
// 바닥(발 위치)은 원래 동그라미 바닥과 같게 둬서 걷기·착지 감각은 그대로.
// 적 공격은 모두 플레이어의 '통과 못 하는 몸 판정'을 보므로 이 판정 하나를 바꾸면 모든 적에 적용됨.
// 보스 프리팹의 playerBodyCollider 연결도 새 캡슐로 바꿈. 메뉴: Tools > 새맵 > 22. 플레이어 판정 몸통에 맞게 (여러 번 눌러도 같은 결과)
public static class NewMapPlayerHitArea
{
    const string PlayerPath = "Assets/Prefabs/Player/Player.prefab";
    const string BossPath = "Assets/Prefabs/Enemy/Boss/ThrombusBoss.prefab";
    // 플레이어 크기 4배 기준 안쪽 단위 (세상 단위 = 4배)
    static readonly Vector2 Size = new Vector2(0.24f, 0.315f);
    static readonly Vector2 Offset = new Vector2(0f, 0.0575f);

    [MenuItem("Tools/새맵/22. 플레이어 판정 몸통에 맞게")]
    static void Apply()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
        string log = "";
        CircleCollider2D circle = root.GetComponent<CircleCollider2D>();
        CapsuleCollider2D cap = root.GetComponent<CapsuleCollider2D>();
        if (cap == null)
        {
            cap = root.AddComponent<CapsuleCollider2D>();
            if (circle != null)
            {
                cap.sharedMaterial = circle.sharedMaterial;
                cap.isTrigger = circle.isTrigger;
                Object.DestroyImmediate(circle, true);
                log += "동그라미 판정을 지우고 캡슐 판정을 붙임\n";
            }
        }
        cap.direction = CapsuleDirection2D.Vertical;
        cap.size = Size;
        cap.offset = Offset;
        Vector3 s = root.transform.localScale;
        log += "캡슐 크기 (세상 단위) " + (Size.x * s.x).ToString("0.00") + " × " + (Size.y * s.y).ToString("0.00") + "\n";
        PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
        PrefabUtility.UnloadPrefabContents(root);

        // 보스가 처음에 쓰는 플레이어 몸 판정 연결 (게임 중엔 보스가 스스로 다시 찾지만, 빈 연결이 남지 않게)
        GameObject playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
        CapsuleCollider2D capAsset = playerAsset != null ? playerAsset.GetComponent<CapsuleCollider2D>() : null;
        GameObject boss = PrefabUtility.LoadPrefabContents(BossPath);
        foreach (BossController bc in boss.GetComponentsInChildren<BossController>(true))
        {
            SerializedObject so = new SerializedObject(bc);
            SerializedProperty p = so.FindProperty("playerBodyCollider");
            if (p != null && p.objectReferenceValue != capAsset) { p.objectReferenceValue = capAsset; so.ApplyModifiedPropertiesWithoutUndo(); log += "보스의 플레이어 판정 연결을 새 캡슐로\n"; }
        }
        PrefabUtility.SaveAsPrefabAsset(boss, BossPath);
        PrefabUtility.UnloadPrefabContents(boss);
        Debug.Log("[새맵] 플레이어 판정:\n" + log);
    }
}
