using UnityEditor;
using UnityEngine;

// 시험용: 소리 파일에서 가장 크게 터지는 순간(초)을 기록 (이펙트 타이밍을 소리에 맞추려고). Tools > 새맵 > 테스트 이동 > 보스 소리 크기 재기
public static class NewMapSoundPeek
{
    [MenuItem("Tools/새맵/테스트 이동/보스 소리 크기 재기")]
    static void Peek()
    {
        string log = "";
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/사운드/Boss" }))
        {
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (c == null) continue;
            c.LoadAudioData();
            float[] data = new float[c.samples * c.channels];
            if (!c.GetData(data, 0)) { log += c.name + ": 못 읽음\n"; continue; }
            int win = Mathf.Max(1, c.frequency / 10) * c.channels;
            string env = "";
            float best = 0f; int bestI = 0;
            for (int w = 0; w * win < data.Length; w++)
            {
                double sum = 0; int n = 0;
                for (int k = w * win; k < Mathf.Min(data.Length, (w + 1) * win); k += 4) { sum += data[k] * data[k]; n++; }
                float rms = n > 0 ? Mathf.Sqrt((float)(sum / n)) : 0f;
                if (rms > best) { best = rms; bestI = w; }
                env += Mathf.RoundToInt(rms * 30f).ToString("0");
            }
            log += c.name + " 길이 " + c.length.ToString("0.00") + "초, 가장 큰 순간 " + (bestI * 0.1f).ToString("0.0") + "초  [" + env + "]\n";
        }
        Debug.Log("[소리 크기]\n" + log);
    }
}
