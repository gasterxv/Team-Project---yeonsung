using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 작업 도우미용: 프로젝트 Temp/newmap_cmd.txt 에 명령을 적으면 에디터가 읽고 실행한 뒤 파일을 지움.
// (메뉴 순서가 컴파일마다 바뀌어 클릭이 어긋나는 문제를 피하려고 만듦. 게임에는 영향 없음)
// 명령 (한 줄에 하나):
//   frame xMin yMin xMax yMax   → Scene 화면을 그 영역으로 (적은 크기 그대로 보이게 맞춤)
//   menu Tools/새맵/9. ...       → 메뉴 실행
//   save                         → 열린 씬 저장
[InitializeOnLoad]
public static class NewMapCommandWatcher
{
    static double next;

    static NewMapCommandWatcher() { EditorApplication.update += Tick; }

    static string FilePath { get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "newmap_cmd.txt"); } }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 0.5;
        string f = FilePath;
        if (!File.Exists(f)) return;
        string[] lines;
        try { lines = File.ReadAllLines(f); File.Delete(f); } catch { return; }
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line == "") continue;
            try
            {
                if (line.StartsWith("frame "))
                {
                    string[] p = line.Substring(6).Split(' ');
                    float x0 = float.Parse(p[0]), y0 = float.Parse(p[1]), x1 = float.Parse(p[2]), y1 = float.Parse(p[3]);
                    SceneView sv = SceneView.lastActiveSceneView;
                    if (sv == null) continue;
                    sv.in2DMode = true;
                    sv.orthographic = true;
                    Vector3 c = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
                    float aspect = sv.position.width / Mathf.Max(1f, sv.position.height);
                    float half = Mathf.Max((y1 - y0) * 0.5f, (x1 - x0) * 0.5f / aspect);
                    sv.LookAt(c, Quaternion.identity, half * Mathf.Sqrt(aspect * aspect + 1f), true, true);
                    sv.Repaint();
                }
                else if (line == "menu Assets/Refresh" && EditorApplication.isPlaying)
                    Debug.LogWarning("[새맵 명령] Play 중이라 코드 다시 불러오기를 안 했어요. (Play 중에 하면 오류가 남)");
                else if (line.StartsWith("menu ")) EditorApplication.ExecuteMenuItem(line.Substring(5));
                else if (line == "save") EditorSceneManager.SaveOpenScenes();
                else if (line == "reload")
                {
                    // 지금 씬을 마지막 저장 상태로 다시 불러옴 (저장 안 한 변경은 버림 — 시험 중 실수로 바뀐 것 되돌리기용)
                    if (EditorApplication.isPlaying) { Debug.LogWarning("[새맵 명령] Play 중이라 안 했어요."); continue; }
                    string path = EditorSceneManager.GetActiveScene().path;
                    EditorSceneManager.OpenScene(path);
                }
                else if (line.StartsWith("open "))
                {
                    // 씬 열기 (지금 씬에 저장 안 된 변경이 있으면 열지 않음 → 사용자가 고친 것을 잃지 않게)
                    if (EditorApplication.isPlaying) { Debug.LogWarning("[새맵 명령] Play 중이라 씬을 안 열었어요."); continue; }
                    if (EditorSceneManager.GetActiveScene().isDirty) { Debug.LogWarning("[새맵 명령] 지금 씬(" + EditorSceneManager.GetActiveScene().name + ")에 저장 안 된 변경이 있어서 안 열었어요."); continue; }
                    EditorSceneManager.OpenScene(line.Substring(5));
                }
                else if (line.StartsWith("area "))
                {
                    // area x0 y0 x1 y1 → 그 네모 안의 충돌(트리거 아닌 것)·팻말 목록 (읽기만)
                    string[] p = line.Substring(5).Split(' ');
                    Rect r = Rect.MinMaxRect(float.Parse(p[0]), float.Parse(p[1]), float.Parse(p[2]), float.Parse(p[3]));
                    string s = "[새맵 명령] area " + r + ":";
                    foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
                    {
                        Bounds b = c.bounds;
                        if (c.isTrigger || b.max.x < r.xMin || b.min.x > r.xMax || b.max.y < r.yMin || b.min.y > r.yMax) continue;
                        Transform t = c.transform;
                        s += "\n  " + (t.parent != null ? t.parent.name + "/" : "") + t.name + " x " + b.min.x.ToString("0.##") + "~" + b.max.x.ToString("0.##") + " y " + b.min.y.ToString("0.##") + "~" + b.max.y.ToString("0.##");
                    }
                    foreach (GuideSign g in Object.FindObjectsByType<GuideSign>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (r.Contains(g.transform.position)) s += "\n  팻말 " + g.name + " 위치 " + g.transform.position.ToString("0.##") + " 켜짐=" + g.gameObject.activeInHierarchy;
                    Debug.Log(s);
                    continue;
                }
                else if (line.StartsWith("enable "))
                {
                    // enable 이름 → Play 중에만, 꺼져 있는 그 오브젝트를 켬 (시험용: 설정창 열기 등)
                    if (!EditorApplication.isPlaying) { Debug.LogWarning("[새맵 명령] enable은 Play 중에만 해요."); continue; }
                    string key = line.Substring(7).Trim();
                    foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (t.name == key) { t.gameObject.SetActive(true); Debug.Log("[새맵 명령] enable " + key); break; }
                    continue;
                }
                else if (line.StartsWith("dump "))
                {
                    // dump 이름 → 그 오브젝트와 자식들의 그림(Renderer) 상태 (읽기만)
                    string key = line.Substring(5).Trim();
                    string s = "[새맵 명령] dump " + key + ":";
                    foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (t.name != key) continue;
                        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                        {
                            string c = r is SpriteRenderer sr ? " 색 " + sr.color + " 그림 " + (sr.sprite != null ? sr.sprite.name : "없음")
                                     : r.GetComponent<TextMesh>() != null ? " 글자색 " + r.GetComponent<TextMesh>().color + " 크기 " + r.GetComponent<TextMesh>().fontSize : "";
                            s += "\n  " + r.name + " 켜짐=" + (r.enabled && r.gameObject.activeInHierarchy) + " 층 " + r.sortingLayerName + " 순서 " + r.sortingOrder
                                 + " 범위 " + r.bounds.min.ToString("0.##") + "~" + r.bounds.max.ToString("0.##") + c
                                 + (r.sharedMaterial != null ? " 재질 " + r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : " 재질 없음");
                        }
                    }
                    Debug.Log(s);
                    continue;
                }
                else if (line == "bossstate")
                {
                    // 보스전 시험용 (읽기만): 플레이어 위치, 입구·출구 문 닫힘, 지금 BGM, 보스 상태
                    string s = "[새맵 명령] bossstate t=" + Time.time.ToString("0.0");
                    PlayerController pl = Object.FindFirstObjectByType<PlayerController>();
                    s += " | 플레이어 " + (pl != null ? pl.transform.position.ToString("0.#") + (pl.IsDead ? " 죽음" : "") + (pl.enabled ? "" : " 멈춤") : "없음");
                    foreach (BossRoomDoor d in Object.FindObjectsByType<BossRoomDoor>(FindObjectsSortMode.None))
                    {
                        Collider2D c = d.GetComponent<Collider2D>();
                        s += " | " + d.name + " 닫힘=" + (c != null && c.enabled);
                    }
                    SoundManager sm = SoundManager.Instance;
                    if (sm != null)
                    {
                        var bgmField = typeof(SoundManager).GetField("bgmSource", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        AudioSource src = bgmField != null ? bgmField.GetValue(sm) as AudioSource : null;
                        s += " | BGM " + (src != null && src.clip != null ? src.clip.name + (src.isPlaying ? "(재생)" : "(멈춤)") : "-");
                    }
                    foreach (BossController b in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
                        s += " | 보스 " + b.CurrentState + " " + b.transform.position.ToString("0.##");
                    Camera cam = Camera.main;
                    if (cam != null) s += " | 카메라 x " + (cam.transform.position.x - cam.orthographicSize * cam.aspect).ToString("0.#") + "~" + (cam.transform.position.x + cam.orthographicSize * cam.aspect).ToString("0.#");
                    Debug.Log(s);
                    continue;
                }
                else if (line.StartsWith("sety "))
                {
                    // sety 부모이름/이름 y → 그 오브젝트의 높이(y)만 바꿈 (x는 그대로, 되돌리기 가능)
                    if (EditorApplication.isPlaying) { Debug.LogWarning("[새맵 명령] Play 중이라 안 했어요."); continue; }
                    string rest = line.Substring(5).Trim();
                    int sp = rest.LastIndexOf(' ');
                    string key = rest.Substring(0, sp);
                    float y = float.Parse(rest.Substring(sp + 1));
                    int n = 0;
                    foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if ((t.parent != null ? t.parent.name + "/" : "") + t.name != key) continue;
                        Undo.RecordObject(t, "높이 맞추기");
                        Vector3 before = t.position;
                        t.position = new Vector3(before.x, y, before.z);
                        EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
                        Debug.Log("[새맵 명령] sety " + key + ": " + before.ToString("0.###") + " → " + t.position.ToString("0.###"));
                        n++;
                    }
                    if (n == 0) Debug.LogWarning("[새맵 명령] sety: '" + key + "' 못 찾음");
                    continue;
                }
                else if (line.StartsWith("info "))
                {
                    // 이름에 글자가 들어간 오브젝트의 위치·충돌 범위·그림 범위, 충돌 아래 끝 바로 밑 바닥 높이 (읽기만)
                    string key = line.Substring(5).Trim();
                    string s = "[새맵 명령] info " + key + ":";
                    foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (!t.name.Contains(key)) continue;
                        s += "\n  " + (t.parent != null ? t.parent.name + "/" : "") + t.name + " 켜짐=" + t.gameObject.activeInHierarchy
                             + " 위치 " + t.position.ToString("0.###") + " 크기 " + t.lossyScale.ToString("0.###");
                        foreach (Collider2D c in t.GetComponents<Collider2D>())
                        {
                            Bounds b = c.bounds;
                            s += "\n    충돌 " + c.GetType().Name + (c.isTrigger ? "(트리거)" : "") + " 켜짐=" + c.enabled + " x " + b.min.x.ToString("0.###") + "~" + b.max.x.ToString("0.###") + " y " + b.min.y.ToString("0.###") + "~" + b.max.y.ToString("0.###");
                            if (!c.isTrigger)
                            {
                                RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(b.center.x, b.min.y - 0.01f), Vector2.down, 30f);
                                foreach (RaycastHit2D h in hits)
                                {
                                    if (h.collider == null || h.collider.isTrigger || h.collider.attachedRigidbody == c.attachedRigidbody && c.attachedRigidbody != null) continue;
                                    s += "\n    바로 아래 바닥: " + h.collider.name + " 윗면 y " + h.point.y.ToString("0.###") + " (사이 " + (b.min.y - h.point.y).ToString("0.###") + ")";
                                    break;
                                }
                            }
                        }
                        foreach (SpriteRenderer r in t.GetComponents<SpriteRenderer>())
                            s += "\n    그림 " + (r.sprite != null ? r.sprite.name : "-") + " x " + r.bounds.min.x.ToString("0.###") + "~" + r.bounds.max.x.ToString("0.###") + " y " + r.bounds.min.y.ToString("0.###") + "~" + r.bounds.max.y.ToString("0.###");
                    }
                    Debug.Log(s);
                    continue;
                }
                else if (line.StartsWith("pick "))
                {
                    // 그 점을 덮는 그림 조각들 (그리는 순서와 함께)
                    string[] p = line.Substring(5).Split(' ');
                    Vector3 pt = new Vector3(float.Parse(p[0]), float.Parse(p[1]), 0f);
                    string s = "[새맵 명령] pick " + pt + ":";
                    foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                    {
                        Bounds b = r.bounds; b.extents = new Vector3(b.extents.x, b.extents.y, 1000f);
                        if (!r.enabled || !b.Contains(pt)) continue;
                        Transform t = r.transform;
                        s += "\n  " + (t.parent != null ? t.parent.name + "/" : "") + t.name + " 층 " + r.sortingLayerName + " 순서 " + r.sortingOrder + " 색 " + r.color + " 위치 " + b.min.ToString("0.##") + "~" + b.max.ToString("0.##") + " 마스크 " + r.maskInteraction + " 크기 " + b.size.ToString("0.##");
                    }
                    Debug.Log(s);
                    continue;
                }
                Debug.Log("[새맵 명령] " + line);
            }
            catch (System.Exception e) { Debug.LogWarning("[새맵 명령] 실패: " + line + " / " + e.Message); }
        }
    }
}
