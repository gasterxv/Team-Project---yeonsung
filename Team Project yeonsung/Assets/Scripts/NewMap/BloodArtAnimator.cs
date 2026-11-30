using UnityEngine;

// 혈류 그림 (작가님 흐르는 4장)을 차례로 바꿔 흐르는 것처럼 보이게 함. 메뉴 27이 혈류마다 '혈류 그림' 자식에 붙임
[RequireComponent(typeof(SpriteRenderer))]
public class BloodArtAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float frameTime = 0.12f;

    SpriteRenderer sr;
    float t;
    int i;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        if (frames == null || frames.Length == 0 || sr == null) return;
        t += Time.deltaTime;
        if (t < frameTime) return;
        t -= frameTime;
        i = (i + 1) % frames.Length;
        if (frames[i] != null) sr.sprite = frames[i];
    }
}
