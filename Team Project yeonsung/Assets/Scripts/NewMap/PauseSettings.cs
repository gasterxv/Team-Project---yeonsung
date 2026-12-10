using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [12-07] 게임 중 ESC(일시정지) 창 가운데에 '설정' 버튼. 누르면 타이틀과 같은 설정창(SettingsWindow)이 일시정지 창 위에 열림.
// 팀원 GameFlowManager·SettingUI 프리팹은 고치지 않고, 일시정지 창이 뜨면 이 스크립트가 버튼을 끼워 넣음:
//   나가기(왼쪽) / 설정(가운데) / 재개(오른쪽, 나가기와 좌우 대칭 자리로 옮김)
// 설정창이 열려 있을 때 ESC = 설정창만 닫고 일시정지 창으로 돌아감 (게임이 바로 재개되지 않음)
// 프리팹: Assets/Resources/게임중설정.prefab (그림 연결). 게임이 시작될 때 저절로 만들어져서 씬에 넣을 필요 없음
public class PauseSettings : MonoBehaviour
{
    const string PrefabName = "게임중설정";

    [Header("버튼 그림 (평소 = -1 그림)")]
    public Sprite exitSprite;
    public Sprite settingSprite;
    public Sprite resumeSprite;
    [Header("마우스를 올리거나 누를 때 그림 (-2 그림)")]
    public Sprite exitHoverSprite;
    public Sprite settingHoverSprite;
    public Sprite resumeHoverSprite;
    [Tooltip("일시정지 배경을 더 어둡게 (0 = 원래대로, 1 = 완전히 검정)")]
    [Range(0f, 1f)] public float extraDim = 0.45f;
    public SettingsWindow window;     // 자식 '설정창' (처음엔 꺼짐)

    // [12-10] 새 버튼 그림 406×92 (둘레 빛 여백 약 7). 테두리 폭이 전처럼 약 480이 되게
    const float ButtonWidth = 497f;   // 여백까지 합친 폭 (1920 기준)
    const float ArtWidth = 406f, ArtMargin = 7f;   // 그림 폭과 둘레 여백의 비율

    static readonly FieldInfo PauseCanvasField = typeof(GameFlowManager).GetField("settingCanvasInstance", BindingFlags.Instance | BindingFlags.NonPublic);

    Canvas pauseCanvas;               // 버튼을 이미 넣은 일시정지 창
    GameFlowManager heldManager;      // 설정창이 열린 동안 ESC를 못 받게 잠시 꺼 둔 것

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        PauseSettings prefab = Resources.Load<PauseSettings>(PrefabName);
        if (prefab == null || PauseCanvasField == null)
        {
            Debug.LogWarning("[일시정지 설정] 프리팹(Resources/" + PrefabName + ")이나 GameFlowManager의 일시정지 창을 못 찾아서 설정 버튼을 못 넣어요.");
            return;
        }
        DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) { window.gameObject.SetActive(false); }

    // LateUpdate: GameFlowManager가 Update에서 창을 띄운 바로 그 프레임에 버튼을 넣어 깜빡임이 없음.
    // 설정창을 닫은 ESC도 이 프레임이 끝날 때까지는 GameFlowManager에 전달되지 않음
    void LateUpdate()
    {
        if (heldManager != null && !window.gameObject.activeSelf)
        {
            heldManager.enabled = true;
            heldManager = null;
        }

        GameFlowManager manager = GameFlowManager.Instance;
        Canvas current = manager != null ? PauseCanvasField.GetValue(manager) as Canvas : null;
        if (current == null || current == pauseCanvas) return;
        pauseCanvas = current;
        AddButton(current);
    }

    void AddButton(Canvas canvas)
    {
        Continue resume = canvas.GetComponentInChildren<Continue>(true);
        TitleSceneButton exit = canvas.GetComponentInChildren<TitleSceneButton>(true);
        if (resume == null || exit == null) { Debug.LogWarning("[일시정지 설정] 일시정지 창에서 나가기·재개 버튼을 못 찾았어요."); return; }

        // 배경 더 어둡게: 원래 일시정지 그림(검정 50% + 멈춤 표시) 뒤에 검은 막을 한 겹 더 (멈춤 표시·버튼은 그대로 밝음)
        GameObject dim = new GameObject("배경 더 어둡게", typeof(RectTransform), typeof(Image));
        dim.layer = exit.gameObject.layer;
        RectTransform dr = (RectTransform)dim.transform;
        dr.SetParent(canvas.transform, false);
        dr.SetAsFirstSibling();
        dr.anchorMin = Vector2.zero;
        dr.anchorMax = Vector2.one;
        dr.offsetMin = dr.offsetMax = Vector2.zero;
        Image dimImage = dim.GetComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, extraDim);
        dimImage.raycastTarget = false;

        GameObject g = new GameObject("설정 버튼", typeof(RectTransform), typeof(Image), typeof(Button));
        g.layer = exit.gameObject.layer;
        g.transform.SetParent(exit.transform.parent, false);
        Button button = g.GetComponent<Button>();
        button.targetGraphic = g.GetComponent<Image>();
        button.colors = exit.GetComponent<Button>().colors;   // 마우스를 올리거나 누를 때 색도 다른 버튼과 같게
        button.onClick.AddListener(Open);

        Vector2 exitPos = ((RectTransform)exit.transform).anchoredPosition;
        Style(exit.gameObject, exitSprite, exitHoverSprite, exitPos);
        Style(g, settingSprite, settingHoverSprite, new Vector2(0f, exitPos.y));
        Style(resume.gameObject, resumeSprite, resumeHoverSprite, new Vector2(-exitPos.x, exitPos.y));
    }

    // 세 버튼을 같은 크기·같은 높이로 + 마우스 올림·누름 = hover 그림 (Sprite Swap, 클릭 뒤 선택 상태는 평소 그림)
    static void Style(GameObject button, Sprite sprite, Sprite hover, Vector2 position)
    {
        Button b = button.GetComponent<Button>();
        if (b != null && hover != null)
        {
            b.targetGraphic = button.GetComponent<Image>();
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = hover, pressedSprite = hover, selectedSprite = sprite, disabledSprite = sprite };
        }
        RectTransform r = (RectTransform)button.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.localScale = Vector3.one;
        r.anchoredPosition = position;
        Image image = button.GetComponent<Image>();
        image.sprite = sprite;
        r.sizeDelta = new Vector2(ButtonWidth, ButtonWidth * sprite.rect.height / sprite.rect.width);
        image.raycastPadding = Vector4.one * (ButtonWidth * ArtMargin / ArtWidth);   // 빛 번지는 여백은 안 눌리게
    }

    void Open()
    {
        if (window.gameObject.activeSelf) return;
        SettingsWindow.PlayUi();
        // 방금 누른 버튼의 선택을 풂 (설정창이 열린 동안 Enter·Space로 뒤의 버튼이 눌리지 않게)
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        heldManager = GameFlowManager.Instance;
        if (heldManager != null) heldManager.enabled = false;
        window.gameObject.SetActive(true);
    }
}
