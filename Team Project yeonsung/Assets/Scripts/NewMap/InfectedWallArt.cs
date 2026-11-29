using System.Collections.Generic;
using UnityEngine;

// 감염벽 그림(감염벽_01·02·03, 작가님 그림)을 세로로 쌓아서 원하는 높이의 벽을 만듦.
// 조각을 01 → 02 → 03 → 01 … 순서로 아래로 쌓고, 이음새가 안 보이게 조금씩 겹친 뒤, 전체 높이가 딱 맞게 세로만 살짝 늘이거나 줄임.
// 보스방 문(에디터 메뉴 20)과 웨이브 방에서 자라나는 감염벽(WaveRoom)이 같이 씀.
public static class InfectedWallArt
{
    const float Overlap = 0.12f;   // 조각끼리 겹치는 비율 (울퉁불퉁한 위아래 끝이 이어져 보이게)

    // parent 안에 조각들을 만든다. 맨 위가 parent의 (0, 0)이고 아래로 height만큼 내려감. 가운데 정렬(x = 0).
    public static List<SpriteRenderer> Build(Transform parent, Sprite[] pieces, float width, float height,
                                             int sortingLayerID, int sortingOrder)
    {
        List<SpriteRenderer> made = new List<SpriteRenderer>();
        List<Sprite> usable = new List<Sprite>();
        if (pieces != null) foreach (Sprite s in pieces) if (s != null) usable.Add(s);
        if (usable.Count == 0 || width <= 0f || height <= 0f) return made;

        // 쌓을 조각 고르기: 겹친 뒤 높이 합이 목표에 가장 가까워질 때까지
        List<Sprite> stack = new List<Sprite>();
        List<float> heights = new List<float>();
        float total = 0f;
        for (int i = 0; i < 40; i++)
        {
            Sprite s = usable[i % usable.Count];
            float h = width * s.bounds.size.y / s.bounds.size.x;   // 가로를 width에 맞췄을 때의 세로
            float step = stack.Count == 0 ? h : h * (1f - Overlap);
            // 하나 더 넣었을 때 목표와 더 멀어지면 그만
            if (stack.Count > 0 && Mathf.Abs(total + step - height) > Mathf.Abs(total - height)) break;
            stack.Add(s);
            heights.Add(h);
            total += step;
        }
        float squash = height / total;   // 높이를 딱 맞추는 세로 비율
        // 그림이 찌그러져 보이지 않게 가로도 같이 키우거나 줄임 (너무 굵거나 가늘어지지 않게 0.75~1.35배까지만)
        width *= Mathf.Clamp(squash, 0.75f, 1.35f);

        float bottom = 0f;   // 바로 위 조각의 아래쪽 끝
        for (int i = 0; i < stack.Count; i++)
        {
            float h = heights[i] * squash;   // heights는 원래 가로 기준이라 squash만 곱하면 목표 높이에 딱 맞음
            float y = i == 0 ? 0f : bottom + h * Overlap;   // 이 조각의 위쪽 끝 (위 조각과 살짝 겹침)
            bottom = y - h;
            GameObject g = new GameObject("감염벽 조각 " + (i + 1));
            g.transform.SetParent(parent, false);
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            r.sprite = stack[i];
            r.sortingLayerID = sortingLayerID;
            r.sortingOrder = sortingOrder + (i % 2);   // 겹친 부분은 번갈아 위로 (자연스럽게)
            Vector2 size = stack[i].bounds.size;
            Vector2 center = stack[i].bounds.center;   // 조각 기준점이 가운데가 아닐 수도 있어서
            Vector3 scale = new Vector3(width / size.x, h / size.y, 1f);
            g.transform.localScale = scale;
            g.transform.localPosition = new Vector3(-center.x * scale.x, y - h * 0.5f - center.y * scale.y, 0f);
            // 짝수 번째는 좌우를 뒤집어 같은 모양이 반복돼 보이지 않게
            if (i >= usable.Count && (i / usable.Count) % 2 == 1) r.flipX = true;
            made.Add(r);
        }
        return made;
    }
}
