using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class NanoCapsulePickup : MonoBehaviour
{
    private bool collected;

    private void PlayPickupSound()
    {
        AudioClip clip = Resources.Load<AudioClip>("사운드/Object/아이템획득");
        if (clip == null)
        {
            Debug.LogWarning("Item pickup sound was not found.", this);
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
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected)
        {
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        NanoCapsuleUse inventory = player.GetComponent<NanoCapsuleUse>();
        if (inventory == null)
        {
            Debug.LogWarning("Player needs NanoCapsuleUse to collect a Nano Repair Capsule.", player);
            return;
        }

        if (!inventory.TryAddHealPotion())
        {
            return;
        }

        PlayPickupSound();
        collected = true;
        Destroy(gameObject);
    }
}