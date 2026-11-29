using UnityEngine;

// 체크포인트 오브젝트에 같이 붙여서, 플레이어가 닿으면 맵 상태를 저장합니다.
// (부활 위치는 기존 CheckPoint 스크립트가 그대로 처리)
[RequireComponent(typeof(Collider2D))]
public class CheckpointSaveTrigger : MonoBehaviour
{
    float lastPillar = -99f;
    void OnTriggerEnter2D(Collider2D other)
    {
        if (PlayerStateReader.FindPlayer(other) == null) return;
        if (CheckpointResetManager.Instance == null) return;
        CheckpointResetManager.Instance.SaveAll();
        // [11-29 이펙트] 저장되면 빛 기둥 (왔다 갔다 할 때 너무 자주 안 나오게 4초에 한 번)
        if (Time.time - lastPillar > 4f)
        {
            lastPillar = Time.time;
            Bounds b = GetComponent<Collider2D>().bounds;
            GameFx.Pillar(new Vector2(b.center.x, b.min.y), 4f, new Color(1f, 0.85f, 0.55f), 1.2f);
        }
        Debug.Log("[새맵] 체크포인트 저장: " + name);
    }
}
