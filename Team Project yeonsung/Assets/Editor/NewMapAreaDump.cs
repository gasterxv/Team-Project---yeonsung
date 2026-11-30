using UnityEditor;
using UnityEngine;

// 시험용: Temp/area.txt 에 "x0 y0 x1 y1" — 그 네모 안의 충돌 상자(땅·발판·기믹)를 모두 기록. 맵을 고칠 때 자리 재기용
public static class NewMapAreaDump
{
    [MenuItem("Tools/새맵/테스트 이동/구역 충돌 적기 (Temp-area.txt)")]
    static void Dump()
    {
        string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Temp", "area.txt");
        string[] p = System.IO.File.ReadAllText(file).Trim().Split(' ');
        Rect area = Rect.MinMaxRect(float.Parse(p[0]), float.Parse(p[1]), float.Parse(p[2]), float.Parse(p[3]));
        Physics2D.SyncTransforms();
        Collider2D[] all = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        string s = "[구역 충돌] " + area + " (전체 " + all.Length + "개, 씬 " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + ")\n";
        foreach (Collider2D c in all)
        {
            Bounds b = c.bounds;
            if (b.max.x < area.xMin || b.min.x > area.xMax || b.max.y < area.yMin || b.min.y > area.yMax) continue;
            if (c.GetComponentInParent<PlayerController>() != null) continue;
            Transform t = c.transform;
            string path = (t.parent != null ? t.parent.name + "/" : "") + t.name;
            s += "  " + path + (c.gameObject.activeInHierarchy ? "" : " (꺼짐)") + (c.isTrigger ? " (트리거)" : "") +
                 " x " + b.min.x.ToString("0.##") + "~" + b.max.x.ToString("0.##") + " y " + b.min.y.ToString("0.##") + "~" + b.max.y.ToString("0.##") +
                 " 층 " + LayerMask.LayerToName(c.gameObject.layer) + "\n";
        }
        Debug.Log(s);
    }
}
