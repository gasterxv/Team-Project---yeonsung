using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class TitleSceneButton : MonoBehaviour
{
    [SerializeField] private string titleSceneName = "Title";
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(GoToTitle);
    }

    private AudioClip PlayButtonSound(string resourcePath)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip == null) return null;

        SoundManager soundManager = SoundManager.Instance;
        if (soundManager == null)
        {
            GameObject soundManagerObject = new GameObject("SoundManager");
            soundManager = soundManagerObject.AddComponent<SoundManager>();
        }

        soundManager.PlaySE(clip);
        return clip;
    }

    private void OnDestroy()
    {
        button.onClick.RemoveListener(GoToTitle);
    }

    private IEnumerator LoadTitleAfterSound(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        SceneManager.LoadScene(titleSceneName);
    }

    private void GoToTitle()
    {
        Time.timeScale = 1f;
        AudioClip exitClip = PlayButtonSound("사운드/UI/나가기");
        if (button != null) button.interactable = false;

        if (exitClip == null)
        {
            SceneManager.LoadScene(titleSceneName);
            return;
        }

        StartCoroutine(LoadTitleAfterSound(exitClip.length));
    }
}