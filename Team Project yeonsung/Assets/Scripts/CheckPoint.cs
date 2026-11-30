using System.Collections.Generic;
using UnityEngine;

public class CheckPoint : MonoBehaviour
{
    private static readonly HashSet<string> PlayedCheckpointSoundKeys = new HashSet<string>();

    [Header("Checkpoint Settings")]
    public bool checkPointSpot = false;
    public bool activateOnTouch = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!activateOnTouch)
        {
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        Activate();

        // 모든 체크포인트에서 보유 최대치까지 나노캡슐을 충전합니다.
        NanoCapsuleUse inventory = player.GetComponent<NanoCapsuleUse>();
        if (inventory == null)
        {
            inventory = player.GetComponentInChildren<NanoCapsuleUse>(true);
        }

        if (inventory != null)
        {
            inventory.RefillAtCheckpoint();
        }
        else
        {
            Debug.LogWarning("Player needs NanoCapsuleUse to refill at a checkpoint.", player);
        }
    }

    public void Activate()
    {
        if (PlayedCheckpointSoundKeys.Add(GetCheckpointSoundKey()))
        {
            PlayActivationSound();
        }

        CheckPoint[] all = FindObjectsByType<CheckPoint>(FindObjectsSortMode.None);
        foreach (CheckPoint checkPoint in all)
        {
            checkPoint.checkPointSpot = false;
        }

        checkPointSpot = true;
        GameFlowManager.RememberCheckPoint(transform.position);
        Debug.Log("Checkpoint saved!");
    }

    private string GetCheckpointSoundKey()
    {
        string scenePath = gameObject.scene.path;
        if (string.IsNullOrEmpty(scenePath))
        {
            scenePath = gameObject.scene.name;
        }

        string hierarchyPath = string.Empty;
        Transform current = transform;
        while (current != null)
        {
            hierarchyPath = current.GetSiblingIndex() + "/" + hierarchyPath;
            current = current.parent;
        }

        return scenePath + "|" + hierarchyPath;
    }

    private void PlayActivationSound()
    {
        AudioClip clip = Resources.Load<AudioClip>("사운드/Object/체크포인트활성화");
        if (clip == null)
        {
            Debug.LogWarning("Checkpoint activation sound was not found.", this);
            return;
        }

        SoundManager soundManager = SoundManager.Instance;
        if (soundManager == null)
        {
            GameObject soundManagerObject = new GameObject("SoundManager");
            soundManager = soundManagerObject.AddComponent<SoundManager>();
        }

        soundManager.PlaySE(clip, 1.7f);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = checkPointSpot ? Color.green : Color.gray;
        Gizmos.DrawWireSphere(transform.position, 0.4f);
    }
}