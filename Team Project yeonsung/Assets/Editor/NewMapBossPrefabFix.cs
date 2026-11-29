using UnityEditor;
using UnityEngine;

// [버그 수정] 보스(ThrombusBoss 프리팹)의 BossController 참조 3개가 프리팹 안의 부품이 아니라 '다른 프리팹 파일 원본'을 가리키고 있었음
//   bossBodyCollider → ThrombusBoosHitBox.prefab 원본의 충돌, bodySensor → 같은 파일의 BossSensor, pattern1Sensor → ThrombusBoosPattern1Range.prefab 원본
// 그래서 게임에서 보스 몸 위치가 원점 근처로 계산돼 항상 오른쪽을 보고 벽에 대고 점프만 했고, 돌진 바닥·패턴1 범위를 못 느껴 패턴 1·2가 안 나왔음.
// → 프리팹 안에 들어 있는 같은 부품(중첩 프리팹 인스턴스)을 가리키게 바꿈. 메뉴: Tools > 새맵 > 19. 보스 프리팹 연결 고치기 (여러 번 눌러도 같은 결과)
public static class NewMapBossPrefabFix
{
    const string BossPath = "Assets/Prefabs/Enemy/Boss/ThrombusBoss.prefab";

    [MenuItem("Tools/새맵/19. 보스 프리팹 연결 고치기")]
    static void Fix()
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(BossPath);
        string log = "";
        bool changed = false;
        foreach (BossController bc in contents.GetComponentsInChildren<BossController>(true))
        {
            SerializedObject so = new SerializedObject(bc);
            foreach (string field in new[] { "bossBodyCollider", "bodySensor", "pattern1Sensor" })
            {
                SerializedProperty p = so.FindProperty(field);
                Object cur = p.objectReferenceValue;
                if (cur == null) { log += field + ": 비어 있음\n"; continue; }
                // 이미 프리팹 안 부품이면 그대로
                Component cc = cur as Component;
                if (cc != null && cc.transform.root == contents.transform) { log += field + ": 이미 안쪽 부품\n"; continue; }
                Component inside = FindInside(contents, cur);
                if (inside == null) { log += field + ": 안쪽에서 같은 부품을 못 찾음!\n"; continue; }
                p.objectReferenceValue = inside;
                changed = true;
                log += field + ": " + inside.name + "(" + inside.GetType().Name + ")로 연결\n";
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        if (changed) PrefabUtility.SaveAsPrefabAsset(contents, BossPath);
        PrefabUtility.UnloadPrefabContents(contents);
        Debug.Log("[새맵] 보스 프리팹 연결:\n" + log + (changed ? "저장했어요." : "바꿀 것 없음"));
    }

    // 원본 파일의 부품(asset)과 같은 원본에서 온, 프리팹 안쪽의 부품 찾기
    static Component FindInside(GameObject contents, Object asset)
    {
        foreach (Component c in contents.GetComponentsInChildren(asset.GetType(), true))
        {
            Object src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(c);
            if (src == asset) return c;
        }
        return null;
    }
}
