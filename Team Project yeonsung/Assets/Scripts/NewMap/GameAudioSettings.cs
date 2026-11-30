using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// [11-30] 설정창 볼륨 (마스터 / 배경 음악 BGM / 효과음 SFX). 0~1, 게임을 껐다 켜도 기억함 (PlayerPrefs).
// 팀원 SoundManager·몬스터 소리 스크립트는 고치지 않고, 게임 내내 붙어 있는 GameAudioApplier가 매 프레임 볼륨을 맞춤:
//   마스터 = 전체 소리 크기 (AudioListener.volume)
//   BGM   = SoundManager의 배경 음악 소리 × 원래 크기(bgmVolume 0.42)
//   SFX   = 그 밖의 모든 소리 × 원래 크기 (각 소리가 원래 쓰던 크기를 기억해 두고 곱함)
public static class GameAudioSettings
{
    const string KeyMaster = "설정_마스터볼륨", KeyBgm = "설정_BGM볼륨", KeySfx = "설정_SFX볼륨";
    static bool loaded;
    static float master = 1f, bgm = 1f, sfx = 1f;

    public static float Master { get { Load(); return master; } set { Load(); master = Mathf.Clamp01(value); PlayerPrefs.SetFloat(KeyMaster, master); } }
    public static float Bgm { get { Load(); return bgm; } set { Load(); bgm = Mathf.Clamp01(value); PlayerPrefs.SetFloat(KeyBgm, bgm); } }
    public static float Sfx { get { Load(); return sfx; } set { Load(); sfx = Mathf.Clamp01(value); PlayerPrefs.SetFloat(KeySfx, sfx); } }

    public static void Save() { PlayerPrefs.Save(); }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        master = PlayerPrefs.GetFloat(KeyMaster, 1f);
        bgm = PlayerPrefs.GetFloat(KeyBgm, 1f);
        sfx = PlayerPrefs.GetFloat(KeySfx, 1f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Object.FindFirstObjectByType<GameAudioApplier>() != null) return;
        GameObject go = new GameObject("볼륨 설정 적용");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<GameAudioApplier>();
    }
}

public class GameAudioApplier : MonoBehaviour
{
    static readonly FieldInfo BgmSourceField = typeof(SoundManager).GetField("bgmSource", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo BgmVolumeField = typeof(SoundManager).GetField("bgmVolume", BindingFlags.Instance | BindingFlags.NonPublic);

    // 소리마다: 원래 크기(그 스크립트가 정한 값), 내가 마지막으로 넣은 값
    readonly Dictionary<AudioSource, Vector2> known = new Dictionary<AudioSource, Vector2>();
    readonly List<AudioSource> dead = new List<AudioSource>();
    AudioSource[] sources = new AudioSource[0];
    float nextScan;

    void LateUpdate()
    {
        AudioListener.volume = GameAudioSettings.Master;

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.5f;
            sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            dead.Clear();
            foreach (AudioSource s in known.Keys) if (s == null) dead.Add(s);
            foreach (AudioSource s in dead) known.Remove(s);
        }

        SoundManager sm = SoundManager.Instance;
        AudioSource bgmSource = sm != null && BgmSourceField != null ? BgmSourceField.GetValue(sm) as AudioSource : null;
        float bgmBase = sm != null && BgmVolumeField != null ? (float)BgmVolumeField.GetValue(sm) : 0.42f;

        foreach (AudioSource s in sources)
        {
            if (s == null) continue;
            if (s == bgmSource) { s.volume = bgmBase * GameAudioSettings.Bgm; continue; }
            float scale = GameAudioSettings.Sfx;
            if (!known.TryGetValue(s, out Vector2 v) || !Mathf.Approximately(s.volume, v.y))
                v.x = s.volume;   // 처음 보거나 그 스크립트가 크기를 바꿨으면 그걸 원래 크기로
            v.y = v.x * scale;
            s.volume = v.y;
            known[s] = v;
        }
    }
}
