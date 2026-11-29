using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 시험용: Play 중 게임 화면의 한 지점(Temp/screenpick.txt 에 "가로비율 세로비율", 왼쪽 아래 0 0 ~ 오른쪽 위 1 1)에
// 그려지는 그림(월드 그림 + 화면 UI)을 모두 기록. 정체 모를 그림을 찾을 때 씀.
public static class NewMapScreenPick
{
    [MenuItem("Tools/새맵/테스트 이동/화면 지점 그림 적기 (Temp-screenpick.txt)")]
    static void Pick()
    {
        string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Temp", "screenpick.txt");
        Vector2 v = new Vector2(0.5f, 0.5f);
        if (System.IO.File.Exists(file))
        {
            string[] p = System.IO.File.ReadAllText(file).Trim().Split(' ');
            v = new Vector2(float.Parse(p[0]), float.Parse(p[1]));
        }
        Camera cam = Camera.main;
        if (cam == null) { Debug.Log("[화면 지점] 카메라 없음"); return; }
        Vector3 world = cam.ViewportToWorldPoint(new Vector3(v.x, v.y, 10f));
        Vector2 screen = new Vector2(v.x * cam.pixelWidth, v.y * cam.pixelHeight);
        string s = "[화면 지점] 비율 " + v + " 월드 " + ((Vector2)world).ToString("0.##") + "\n";
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || r.sprite == null) continue;
            Bounds b = r.bounds; b.extents = new Vector3(b.extents.x, b.extents.y, 1000f);
            if (!b.Contains(new Vector3(world.x, world.y, 0f))) continue;
            s += "  그림 " + Path(r.transform) + " 층 " + r.sortingLayerName + " 순서 " + r.sortingOrder + " 색 " + r.color + " 그림파일 " + r.sprite.name + "\n";
        }
        foreach (Graphic g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
        {
            if (!g.enabled || !g.gameObject.activeInHierarchy) continue;
            Canvas c = g.canvas;
            Camera uc = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, screen, uc)) continue;
            s += "  UI " + Path(g.transform) + " 색 " + g.color + " 캔버스 " + (c != null ? c.name + "/" + c.renderMode + "/" + c.sortingOrder : "-") + "\n";
        }
        Debug.Log(s);
    }

    static string Path(Transform t)
    {
        string p = t.name;
        for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
