using UnityEngine;

// 화면 흔들림. 어디서든 ScreenShake.Shake(세기, 시간)으로 부름 (보스 내려찍기·튕김 등). 메인 카메라에 자동으로 붙음.
// 카메라를 옮기는 다른 스크립트(CameraFollow·CameraZoneClamp·CameraAirClamp)가 다 움직인 뒤에 흔들고,
// 다음 프레임 맨 처음에 흔든 만큼 되돌려서 카메라 따라가기에 섞이지 않게 함 (ScreenShakeUndo).
[DefaultExecutionOrder(200)]
public class ScreenShake : MonoBehaviour
{
    float amplitude, duration, left;
    internal Vector3 lastOffset;

    public static void Shake(float amount, float time)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        ScreenShake s = cam.GetComponent<ScreenShake>();
        if (s == null) { s = cam.gameObject.AddComponent<ScreenShake>(); cam.gameObject.AddComponent<ScreenShakeUndo>(); }
        // 더 센 흔들림이 오면 덮어씀
        if (amount >= s.amplitude * (s.duration > 0f ? s.left / s.duration : 0f))
        {
            s.amplitude = amount;
            s.duration = s.left = Mathf.Max(0.01f, time);
        }
    }

    void LateUpdate()
    {
        if (left <= 0f) { lastOffset = Vector3.zero; return; }
        left -= Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(left / duration);
        lastOffset = (Vector3)(Random.insideUnitCircle * amplitude * k);
        transform.position += lastOffset;
    }
}

[DefaultExecutionOrder(-200)]
public class ScreenShakeUndo : MonoBehaviour
{
    ScreenShake shake;

    void LateUpdate()
    {
        if (shake == null) shake = GetComponent<ScreenShake>();
        if (shake == null || shake.lastOffset == Vector3.zero) return;
        transform.position -= shake.lastOffset;
        shake.lastOffset = Vector3.zero;
    }
}
