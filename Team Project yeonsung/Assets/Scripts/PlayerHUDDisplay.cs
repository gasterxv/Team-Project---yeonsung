using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class PlayerHUDDisplay : MonoBehaviour
{
    private const int HealthSlotCount = 3;

    [Header("화면 왼쪽 위 HUD")]
    [SerializeField] private Vector2 topLeftOffset = new Vector2(28f, 24f);

    private Canvas hudCanvas;
    private Image capsuleIcon;
    private Text capsuleCountText;
    private readonly Image[] healthSlots = new Image[HealthSlotCount];
    private Image vaccineIcon;
    private PlayerController player;
    private NanoCapsuleUse capsuleInventory;
    private Sprite hpSprite;
    private Sprite hpBarSprite;
    private Sprite recoverySprite;
    private Sprite vaccineMissingSprite;
    private Sprite vaccineAcquiredSprite;

    private void OnEnable()
    {
        LoadSprites();
        EnsureHudObjects();
        RefreshDisplay();
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        if (player == null)
            player = FindAnyObjectByType<PlayerController>();

        if (capsuleInventory == null)
        {
            capsuleInventory = player != null
                ? player.GetComponentInChildren<NanoCapsuleUse>(true)
                : FindAnyObjectByType<NanoCapsuleUse>();
        }

        RefreshDisplay();
    }

    private void LoadSprites()
    {
        hpSprite = Resources.Load<Sprite>("image/UI/hp");
        hpBarSprite = Resources.Load<Sprite>("image/UI/hp창");
        recoverySprite = Resources.Load<Sprite>("image/아이템/회복");
        vaccineMissingSprite = Resources.Load<Sprite>("image/UI/백신미획득");
        vaccineAcquiredSprite = Resources.Load<Sprite>("image/UI/백신획득");
    }

    private void EnsureHudObjects()
    {
        Transform canvasTransform = transform.Find("PlayerHUDCanvas");
        if (canvasTransform == null)
        {
            GameObject canvasObject = new GameObject(
                "PlayerHUDCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasTransform = canvasObject.transform;
        }

        hudCanvas = canvasTransform.GetComponent<Canvas>();
        if (hudCanvas == null)
            hudCanvas = canvasTransform.gameObject.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasTransform.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = canvasTransform.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = GetOrCreateRect(canvasTransform, "HUDRoot");
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(topLeftOffset.x, -topLeftOffset.y);
        // [12-10] 새 체력바 그림 HP-창(797×224, 칸 3개) → 그림 좌표 × 0.6 (막대 두께·전체 폭이 전 체력바와 비슷하게)
        //   그림 좌표 (ax, ay) → 화면 (ax × 0.6 + BarX, -(ay × 0.6 + BarY))
        root.sizeDelta = new Vector2(500f, 120f);

        Image background = GetOrCreateImage(root, "HPBarBackground");
        background.sprite = hpBarSprite;
        background.preserveAspect = false;
        SetRect(background.rectTransform, new Vector2(797f * BarScale, 224f * BarScale), new Vector2(BarX, -BarY));

        capsuleIcon = GetOrCreateImage(root, "NanoRepairCapsuleIcon");
        capsuleIcon.sprite = recoverySprite;
        SetRect(capsuleIcon.rectTransform, new Vector2(54f, 54f), ArtToHud(111.5f, 104f) + new Vector2(-27f, 27f));   // 큰 원(지름 155) 가운데

        capsuleCountText = GetOrCreateText(root, "NanoRepairCapsuleCount");
        // 11-29: ×3 글자가 동그라미 테두리에 걸쳐서 → 조금 작게, 동그라미 안 오른쪽 아래 빈 곳에 (캡슐 그림·테두리와 안 겹침)
        SetRect(capsuleCountText.rectTransform, new Vector2(30f, 24f), ArtToHud(111.5f, 104f) + new Vector2(11f, -5f));   // 12-10 새 큰 원 기준 (전과 같은 오른쪽 아래 자리)
        capsuleCountText.fontSize = 16;
        capsuleCountText.fontStyle = FontStyle.Bold;
        capsuleCountText.alignment = TextAnchor.MiddleCenter;
        capsuleCountText.color = new Color(0.05f, 0.24f, 0.25f, 1f);
        capsuleCountText.raycastTarget = false;

        // [12-10] 체력 칸 3개 = 새 그림의 동그라미 3개 가운데 (그림 좌표). HP 그림(75×75)도 같은 배율
        Vector2[] slotCenters = { new Vector2(326f, 131.5f), new Vector2(477.5f, 131.5f), new Vector2(629.5f, 129.5f) };
        float slotSize = 75f * BarScale;
        for (int i = 0; i < HealthSlotCount; i++)
        {
            string slotName = "HP" + (i + 1);
            healthSlots[i] = GetOrCreateImage(root, slotName);
            healthSlots[i].sprite = hpSprite;
            SetRect(healthSlots[i].rectTransform, new Vector2(slotSize, slotSize),
                ArtToHud(slotCenters[i].x, slotCenters[i].y) + new Vector2(-slotSize / 2f, slotSize / 2f));
        }

        // 백신: 막대 오른쪽 끝 옆, 막대 높이 가운데 (새 그림 96×99)
        vaccineIcon = GetOrCreateImage(root, "VaccineStatus");
        SetRect(vaccineIcon.rectTransform, new Vector2(58f, 60f), ArtToHud(745f, 130f) + new Vector2(10f, 30f));
    }

    private const float BarScale = 0.6f, BarX = -20f, BarY = -14f;   // 그림 둘레 빛 여백만큼 왼쪽 위로 당겨서 테두리가 전 자리에 오게

    private static Vector2 ArtToHud(float ax, float ay)
    {
        return new Vector2(ax * BarScale + BarX, -(ay * BarScale + BarY));
    }

    private RectTransform GetOrCreateRect(Transform parent, string objectName)
    {
        Transform child = parent.Find(objectName);
        if (child != null)
            return child as RectTransform;

        GameObject childObject = new GameObject(objectName, typeof(RectTransform));
        childObject.transform.SetParent(parent, false);
        return childObject.GetComponent<RectTransform>();
    }

    private Image GetOrCreateImage(Transform parent, string objectName)
    {
        Transform child = parent.Find(objectName);
        Image image = child != null ? child.GetComponent<Image>() : null;
        if (image == null)
        {
            GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            image = imageObject.GetComponent<Image>();
        }

        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    private Text GetOrCreateText(Transform parent, string objectName)
    {
        Transform child = parent.Find(objectName);
        Text text = child != null ? child.GetComponent<Text>() : null;
        if (text == null)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            text = textObject.GetComponent<Text>();
        }

        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.raycastTarget = false;
        return text;
    }

    private void SetRect(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private void RefreshDisplay()
    {
        if (capsuleCountText != null)
        {
            int capsuleCount = 3;
            if (Application.isPlaying)
            {
                if (capsuleInventory != null)
                    capsuleCount = capsuleInventory.RemainingCount;
                else if (player != null)
                    capsuleCount = player.RemainingHealPotion;
            }
            capsuleCountText.text = "×" + Mathf.Max(0, capsuleCount);
        }

        int currentHealth = Application.isPlaying && player != null ? player.CurrentHealth : HealthSlotCount;
        for (int i = 0; i < healthSlots.Length; i++)
        {
            if (healthSlots[i] == null)
                continue;

            healthSlots[i].sprite = hpSprite;
            healthSlots[i].enabled = i < currentHealth && hpSprite != null;
        }

        if (vaccineIcon != null)
        {
            // [12-10] 나노로봇이 백신을 들고 다니다가(파란색 = 백신획득 그림) 보스에게 쓰면 하얀색(백신미획득 그림)
            //   감염 심장·감염된 문(VaccineController)과는 상관없이, 보스를 잡았는지만 봄
            bool usedOnBoss = Application.isPlaying && BossRoomController.AnyBossDefeated;
            vaccineIcon.sprite = usedOnBoss ? vaccineMissingSprite : vaccineAcquiredSprite;
            vaccineIcon.enabled = vaccineIcon.sprite != null;
        }
    }

    // InfectionHeart의 onHeartBroken UnityEvent에 연결합니다.
    public void OnInfectionHeartBroken()
    {
        VaccineController.AcquireVaccine();
        RefreshDisplay();
    }
}






