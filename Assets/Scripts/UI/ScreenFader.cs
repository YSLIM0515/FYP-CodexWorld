using System.Collections;
using UnityEngine;

public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance;
    public float fadeOutTime = 0.35f;

    Animator _anim;
    UnityEngine.UI.Image _img;
    bool _leaving;

    void Awake()
    {
        Instance = this;
        _anim = GetComponent<Animator>();
        _img = GetComponent<UnityEngine.UI.Image>();
        if (_anim != null) _anim.updateMode = AnimatorUpdateMode.UnscaledTime;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public static void LoadScene(string sceneName)
    {
        if (Instance == null)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
            return;
        }
        if (!Instance._leaving)
            Instance.StartCoroutine(Instance.FadeThenLoad(sceneName));
    }

    IEnumerator FadeThenLoad(string sceneName)
    {
        _leaving = true;
        if (_img != null) _img.raycastTarget = true; 
        if (_anim != null) _anim.SetTrigger("Out");
        yield return new WaitForSecondsRealtime(fadeOutTime);
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
}
