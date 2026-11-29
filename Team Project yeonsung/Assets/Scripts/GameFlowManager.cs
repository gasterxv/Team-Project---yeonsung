using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }
    public static event System.Action OnPlayerRespawn;

[Header("Player Respawn")]
    public GameObject playerPrefab;
    [SerializeField] private string checkPointTag = "CheckPoint";
    [SerializeField] private Vector2 spawnOffset = new Vector2(0f, 0.5f);

    [Header("ë¶€??ë°©ì‹")]
    // ì¼œë©´ ë¶€?œí•  ???¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?µë‹ˆ??
    // ëª¬ìŠ¤?? ë³´ìŠ¤, ë¬? ê°ì—¼ ?¬ì¥, ë¶€?œì§„ ë°”ë‹¥ ??ëª¨ë“  ê¸°ë???ì²˜ìŒ ?íƒœë¡??Œì•„ê°‘ë‹ˆ??
    // (Build Profiles??Scene List???†ëŠ” ?¬ì—?œëŠ” ?ë™?¼ë¡œ ?ˆì „ ë°©ì‹?¼ë¡œ ë¶€?œí•©?ˆë‹¤.)
    [SerializeField] private bool reloadSceneOnRespawn = true;

[Header("Respawn UI Prefab")]
    [SerializeField] private Canvas defeatCanvasPrefab;

    [Header("?¨ë°° Canvas ?ˆì˜ ë²„íŠ¼ ?´ë¦„")]
    [SerializeField] private string restartButtonName = "RetryButton";
    [SerializeField] private string titleButtonName = "ExitButton";

    [Header("?¬ë§ ?°ì¶œ ?€ê¸??œê°„")]
    [SerializeField] private float deathAnimTime = 1f;

    [Header("?€?´í? ???´ë¦„")]
    [SerializeField] private string titleSceneName = "Title";

[Header("Pause Settings Canvas")]
    [SerializeField] private Canvas settingCanvasPrefab;

    private Canvas defeatCanvasInstance;
    private Canvas settingCanvasInstance;
    private Button restartButton;
    private Button titleButton;

    private PlayerController deadPlayer;
    private PlayerController pausedPlayer;
    private bool playerWasEnabled;
    private bool settingsOpen;
    private float timeScaleBeforeSettings = 1f;

    private Vector3 initialSpawnPosition;

    // ?¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?€???¨ì•„ ?ˆì–´???˜ëŠ” ê°’ë“¤ (static)
    private static bool reloadingForRespawn;            // ë¶€???Œë¬¸???¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?¤ëŠ” ì¤‘ì¸ì§€
    private static bool hasSavedCheckPoint;             // ì²´í¬?¬ì¸?¸ë? ë°Ÿì? ?ì´ ?ˆëŠ”ì§€
    private static Vector3 savedCheckPointPosition;     // ë§ˆì?ë§‰ìœ¼ë¡?ë°Ÿì? ì²´í¬?¬ì¸???„ì¹˜
    private static string savedCheckPointScenePath;     // ê·?ì²´í¬?¬ì¸?¸ê? ?ˆëŠ” ??
    private bool isProcessing;
    private bool isChoosing;
    private bool isChanging;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // ë¶€???Œë¬¸???„ë‹ˆ???ˆë¡œ ?¬ì— ?¤ì–´??ê²½ìš°: ì²´í¬?¬ì¸??ê¸°ë¡??ì§€?°ê³  ë°±ì‹  ?íƒœë¥??€?¥í•´ ?¡ë‹ˆ??
        if (!reloadingForRespawn)
        {
            BossRoomController.ResetDefeatedBossesForNewRun();
            hasSavedCheckPoint = false;
            VaccineController.SaveSnapshot();
        }
    }

    // CheckPointê°€ ?¸ì¶œ?©ë‹ˆ?? ?¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?€???„ì¹˜ë¥?ê¸°ì–µ?˜ê¸° ?„í•´ static???€?¥í•©?ˆë‹¤.
    public static void RememberCheckPoint(Vector3 position)
    {
        hasSavedCheckPoint = true;
        savedCheckPointPosition = position;
        savedCheckPointScenePath = SceneManager.GetActiveScene().path;
    }

    private void Start()
    {
        AudioClip inGameBGM = Resources.Load<AudioClip>("?¬ìš´???¸ê²Œ?„BGM");
        if (inGameBGM != null)
        {
            SoundManager soundManager = SoundManager.Instance;
            if (soundManager == null)
            {
                GameObject soundManagerObject = new GameObject("SoundManager");
                soundManager = soundManagerObject.AddComponent<SoundManager>();
            }
            soundManager.PlayBGM(inGameBGM);
        }

        PlayerController player =
            FindFirstObjectByType<PlayerController>();

        if (player != null)
        {
            initialSpawnPosition = player.transform.position;
        }

        // ë¶€???Œë¬¸???¤ì‹œ ë¶ˆëŸ¬???¬ì´ë©??Œë ˆ?´ì–´ë¥?ì²´í¬?¬ì¸?¸ë¡œ ??¹?ˆë‹¤.
        if (reloadingForRespawn)
        {
            reloadingForRespawn = false;

            if (player != null)
            {
                PlaceAtRespawn(player);
            }
        }
    }

    private void PlaceAtRespawn(PlayerController player)
    {
        Vector3 spawnPosition = GetRespawnPosition();

        player.transform.position = spawnPosition;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = spawnPosition;
            body.linearVelocity = Vector2.zero;
        }

        Physics2D.SyncTransforms();
        player.RestoreFull();

        // ì¹´ë©”?¼ê? ?œì‘ ?„ì¹˜?ì„œ ? ì•„?¤ì? ?Šê³  ë°”ë¡œ ?Œë ˆ?´ì–´ ?†ì—???œì‘?˜ê²Œ ?©ë‹ˆ??
        CameraFollow follow = FindFirstObjectByType<CameraFollow>();
        if (follow != null)
        {
            follow.SnapToTarget();
        }
    }

    // ?¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?€??ë¶€?œí•©?ˆë‹¤. ?±ê³µ?˜ë©´ true
    private bool TryReloadSceneForRespawn()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (scene.buildIndex < 0)
        {
            Debug.LogWarning(
                "???¬ì´ Build Profiles??Scene List???†ì–´???¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?????†ì–´?? " +
                "?ˆì „ ë°©ì‹(ê·??ë¦¬?ì„œ ë¶€???¼ë¡œ ì§„í–‰?©ë‹ˆ??", this);
            return false;
        }

        isChanging = true;
        SetButtonsInteractable(false);

        // ë¬¸ì„ ?????¼ë˜ ë°±ì‹ ?????¬ì— ?¤ì–´?????íƒœë¡??˜ëŒë¦½ë‹ˆ?? (ë¬¸ë„ ê°™ì´ ?«íˆ?ˆê¹Œ??
        VaccineController.RestoreSnapshot();

        reloadingForRespawn = true;

        RemoveDefeatUI();
        isChoosing = false;
        isProcessing = false;
        Time.timeScale = 1f;

        SceneManager.LoadScene(scene.buildIndex);
        return true;
    }

    private void Update()
    {
        if (Instance != this) return;
        if (isProcessing || isChoosing || isChanging) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsOpen)
                CloseSettings();
            else
                OpenSettings();
        }
    }

    public void OpenSettings()
    {
        if (settingsOpen || isProcessing || isChoosing || isChanging)
            return;

        if (settingCanvasPrefab == null)
        {
            Debug.LogError("Setting Canvas Prefab???°ê²°?´ì£¼?¸ìš”.", this);
            return;
        }

        settingCanvasInstance = Instantiate(settingCanvasPrefab);
        PrepareCanvas(settingCanvasInstance, 900);

        // ?¤ì •ì°½ì´ ?´ë ¤ ?ˆëŠ” ?™ì•ˆ ?Œë ˆ?´ì–´???…ë ¥ ì²˜ë¦¬ë¥?ì¤‘ë‹¨?©ë‹ˆ??
        pausedPlayer = FindFirstObjectByType<PlayerController>();

        if (pausedPlayer != null)
        {
            playerWasEnabled = pausedPlayer.enabled;
            pausedPlayer.enabled = false;
        }

        timeScaleBeforeSettings = Time.timeScale;
        settingsOpen = true;
        Time.timeScale = 0f;
    }

    public void CloseSettings()
    {
        if (!settingsOpen) return;

        if (settingCanvasInstance != null)
        {
            settingCanvasInstance.gameObject.SetActive(false);
            Destroy(settingCanvasInstance.gameObject);
            settingCanvasInstance = null;
        }

        if (pausedPlayer != null)
        {
            pausedPlayer.enabled = playerWasEnabled;
        }

        pausedPlayer = null;
        settingsOpen = false;
        Time.timeScale = timeScaleBeforeSettings;
    }

    // ê¸°ì¡´ PlayerController.PlayerDeath()?ì„œ ?¸ì¶œ?©ë‹ˆ??
    public void BeginDeathSequence(PlayerController player)
    {
        if (isProcessing || player == null) return;

        CloseSettings();

        isProcessing = true;
        deadPlayer = player;

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, deathAnimTime));

        if (!CreateDefeatUI())
        {
            isProcessing = false;
            yield break;
        }

        isChoosing = true;
        Time.timeScale = 0f;
    }

    private bool CreateDefeatUI()
    {
        if (defeatCanvasPrefab == null)
        {
            Debug.LogError("Defeat Canvas Prefab???°ê²°?´ì£¼?¸ìš”.", this);
            return false;
        }

        defeatCanvasInstance = Instantiate(defeatCanvasPrefab);
        PrepareCanvas(defeatCanvasInstance, 1000);

        restartButton = FindButton(restartButtonName);
        titleButton = FindButton(titleButtonName);

        if (restartButton == null ||
            titleButton == null ||
            restartButton == titleButton)
        {
            Debug.LogError(
                $"?¨ë°° UI ë²„íŠ¼ ?´ë¦„???•ì¸?´ì£¼?¸ìš”: " +
                $"{restartButtonName}, {titleButtonName}", this);

            RemoveDefeatUI();
            return false;
        }


        titleButton.onClick.AddListener(GoToTitle);

        SetButtonsInteractable(true);
        return true;
    }

    private void PrepareCanvas(Canvas canvas, int order)
    {
        canvas.gameObject.SetActive(true);
        canvas.enabled = true;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        canvas.transform.localScale = Vector3.one;

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private Button FindButton(string buttonName)
    {
        Button[] buttons =
            defeatCanvasInstance.GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            if (button.gameObject.name == buttonName)
                return button;
        }

        return null;
    }

    public void RestartFromCheckPoint()
    {
        if (!isChoosing || isChanging) return;

        // ê¸°ë³¸: ?¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?€??ëª¨ë“  ê¸°ë???ì²˜ìŒ ?íƒœë¡??˜ëŒë¦½ë‹ˆ??
        if (reloadSceneOnRespawn && TryReloadSceneForRespawn())
        {
            return;
        }

        if (playerPrefab == null ||
            !playerPrefab.activeSelf ||
            !playerPrefab.TryGetComponent<PlayerController>(
                out var prefabController) ||
            !prefabController.enabled)
        {
            Debug.LogError(
                "ë£¨íŠ¸???œì„± PlayerControllerê°€ ?ˆëŠ” ?œì„± ?Œë ˆ?´ì–´ " +
                "?„ë¦¬?¹ì„ Player Prefab???°ê²°?´ì£¼?¸ìš”.", this);
            return;
        }

        isChanging = true;
        SetButtonsInteractable(false);

        Vector3 spawnPosition = GetRespawnPosition();

        if (deadPlayer != null)
        {
            deadPlayer.gameObject.SetActive(false);
            Destroy(deadPlayer.gameObject);
            deadPlayer = null;
        }

        GameObject newPlayer = Instantiate(
            playerPrefab, spawnPosition, Quaternion.identity);

        PlayerController controller =
            newPlayer.GetComponent<PlayerController>();

        controller.RestoreFull();

        RemoveDefeatUI();

        isChoosing = false;
        isProcessing = false;
        Time.timeScale = 1f;

        try
        {
            OnPlayerRespawn?.Invoke();
        }
        finally
        {
            isChanging = false;
        }
    }

    // ?¨ë°° UI ?ëŠ” ?¤ì •ì°½ì´ ?´ë¦° ?íƒœ?ì„œ ?¬ìš©?????ˆìŠµ?ˆë‹¤.
    public void GoToTitle()
    {
        if (isChanging || (!isChoosing && !settingsOpen)) return;

        if (string.IsNullOrWhiteSpace(titleSceneName) ||
            !Application.CanStreamedLevelBeLoaded(titleSceneName))
        {
            Debug.LogError(
                "?€?´í? ???´ë¦„ê³?Build Profiles??Scene Listë¥??•ì¸?´ì£¼?¸ìš”.",
                this);
            return;
        }

        isChanging = true;
        SetButtonsInteractable(false);
        CloseSettings();

        Time.timeScale = 1f;
        SceneManager.LoadScene(titleSceneName);
    }

    private Vector3 GetRespawnPosition()
    {
        // ì²´í¬?¬ì¸?¸ë? ë°Ÿì? ?ì´ ?ˆìœ¼ë©?ê·??„ì¹˜ (?¬ì„ ?¤ì‹œ ë¶ˆëŸ¬?€??ê¸°ì–µ?©ë‹ˆ??
        if (hasSavedCheckPoint &&
            savedCheckPointScenePath == SceneManager.GetActiveScene().path)
        {
            return savedCheckPointPosition + (Vector3)spawnOffset;
        }

        try
        {
            GameObject[] spots =
                GameObject.FindGameObjectsWithTag(checkPointTag);

            foreach (GameObject spot in spots)
            {
                CheckPoint checkPoint = spot.GetComponent<CheckPoint>();

                if (checkPoint != null && checkPoint.checkPointSpot)
                {
                    return spot.transform.position + (Vector3)spawnOffset;
                }
            }
        }
        catch (UnityException)
        {
            Debug.LogWarning(
                "ì²´í¬?¬ì¸???œê·¸ê°€ ?†ì–´ ìµœì´ˆ ?„ì¹˜?ì„œ ë¶€?œí•©?ˆë‹¤.", this);
        }

        return initialSpawnPosition;
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (restartButton != null)
            restartButton.interactable = interactable;

        if (titleButton != null)
            titleButton.interactable = interactable;
    }

    private void RemoveDefeatUI()
    {
        if (restartButton != null)
            restartButton.onClick.RemoveListener(RestartFromCheckPoint);

        if (titleButton != null)
            titleButton.onClick.RemoveListener(GoToTitle);

        if (defeatCanvasInstance != null)
        {
            defeatCanvasInstance.gameObject.SetActive(false);
            Destroy(defeatCanvasInstance.gameObject);
        }

        restartButton = null;
        titleButton = null;
        defeatCanvasInstance = null;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        CloseSettings();
        RemoveDefeatUI();

        if (isChoosing)
            Time.timeScale = 1f;

        Instance = null;
    }
}
