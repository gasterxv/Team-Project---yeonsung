using UnityEngine;

// 사망 시 초기화 규칙:
// - 게임 시작할 때, 그리고 체크포인트를 밟을 때 모든 ResettableBehaviour 상태를 저장
// - 플레이어가 부활하면(GameFlowManager.OnPlayerRespawn) 저장한 상태로 되돌림
// 씬에 하나만 둡니다. (새맵 회색 상자 메뉴가 '규칙' 오브젝트에 붙여 줌)
public class CheckpointResetManager : MonoBehaviour
{
    public static CheckpointResetManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        GameFlowManager.OnPlayerRespawn += RestoreAll;
    }

    void OnDisable()
    {
        GameFlowManager.OnPlayerRespawn -= RestoreAll;
    }

    // 씬에 놓인 플레이어 크기 (새 맵은 2.44). GameFlowManager가 부활 때 프리팹 원래 크기로 새 플레이어를 만들기 때문에
    // GameFlowManager는 고치지 않고 여기서 부활 직후 크기를 되돌립니다.
    Vector3 playerScale;
    bool hasPlayerScale;

    // [버그 수정] 부활하면 GameFlowManager가 Player 프리팹으로 새 플레이어를 만드는데, 씬 플레이어에만 있던 것들이 빠짐
    //  - 체력 칸: 씬은 3칸, 프리팹은 4칸 → 부활 후 체력 4, 화면 칸은 3개라 첫 피격(4→3)이 화면에 안 보여 '피가 안 닮'으로 보였음
    //  - 회복 캡슐(NanoCapsuleUse): 씬 플레이어에만 붙어 있어서 부활 후엔 F를 눌러도 회복이 안 되고, 다시 죽어도 안 고쳐졌음
    // → 부활 직후 씬 플레이어 값대로 맞추고, 회복 캡슐을 다시 붙여 줌 (개수는 최대로 채움 = 부활 때 회복약을 채우는 것과 같게)
    int sceneMaxHearts = -1;
    NanoCapsuleUse currentCapsule;
    int capsuleMax = -1, capsuleAmount = 1;
    float capsuleTiming = 1f;
    KeyCode capsuleKey = KeyCode.F;
    const System.Reflection.BindingFlags CapsuleFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

    void Start()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            playerScale = player.transform.localScale;
            hasPlayerScale = true;
            sceneMaxHearts = player.maxHearts;
            currentCapsule = player.GetComponent<NanoCapsuleUse>();
            ReadCapsule(currentCapsule);
        }
        SaveAll();
    }

    static object GetCapsuleField(NanoCapsuleUse c, string name)
    {
        System.Reflection.FieldInfo f = typeof(NanoCapsuleUse).GetField(name, CapsuleFlags);
        return f != null ? f.GetValue(c) : null;
    }

    static void SetCapsuleField(NanoCapsuleUse c, string name, object value)
    {
        System.Reflection.FieldInfo f = typeof(NanoCapsuleUse).GetField(name, CapsuleFlags);
        if (f != null) f.SetValue(c, value);
    }

    void ReadCapsule(NanoCapsuleUse c)
    {
        if (c == null) return;
        capsuleMax = (int)GetCapsuleField(c, "MaxRemainingHealPotion");
        capsuleTiming = (float)GetCapsuleField(c, "HpRecoveryTiming");
        capsuleAmount = (int)GetCapsuleField(c, "HeartCellRecoveryAmount");
        capsuleKey = (KeyCode)GetCapsuleField(c, "useKey");
    }

    void FixRespawnedPlayer()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null) return;

        if (sceneMaxHearts > 0 && player.maxHearts != sceneMaxHearts)
        {
            player.maxHearts = sceneMaxHearts;
            player.RestoreFull();   // 체력을 새 최대치로 다시 채움
        }

        // 죽은 플레이어의 캡슐(아직 지워지기 직전)에서 주운 개수까지 반영한 최대치를 읽음
        if (currentCapsule != null && currentCapsule.gameObject != player.gameObject) ReadCapsule(currentCapsule);
        if (capsuleMax < 0) return;   // 씬 플레이어에 캡슐 기능이 없던 씬
        NanoCapsuleUse c = player.GetComponent<NanoCapsuleUse>();
        if (c == null) c = player.gameObject.AddComponent<NanoCapsuleUse>();
        SetCapsuleField(c, "MaxRemainingHealPotion", capsuleMax);
        SetCapsuleField(c, "RemainingHealPotion", capsuleMax);
        SetCapsuleField(c, "HealPotion", false);
        SetCapsuleField(c, "HpRecoveryTiming", capsuleTiming);
        SetCapsuleField(c, "HeartCellRecoveryAmount", capsuleAmount);
        SetCapsuleField(c, "useKey", capsuleKey);
        currentCapsule = c;
        Debug.Log("[새맵] 부활: 체력 " + player.maxHearts + "칸, 회복 캡슐 " + capsuleMax + "개로 맞췄어요.");
    }

    void KeepPlayerScale()
    {
        if (!hasPlayerScale) return;
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null) return;
        Vector3 s = player.transform.localScale;
        float facing = Mathf.Sign(s.x) == 0f ? 1f : Mathf.Sign(s.x);
        player.transform.localScale = new Vector3(facing * Mathf.Abs(playerScale.x), playerScale.y, playerScale.z);
    }

    public void SaveAll()
    {
        foreach (ResettableBehaviour r in ResettableBehaviour.All)
        {
            if (r != null) r.SaveState();
        }
    }

    public void RestoreAll()
    {
        KeepPlayerScale();
        FixRespawnedPlayer();
        foreach (ResettableBehaviour r in ResettableBehaviour.All)
        {
            if (r != null) r.RestoreState();
        }
        Debug.Log("[새맵] 부활: 마지막 체크포인트 상태로 되돌렸어요.");
    }
}
