using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneFader : Singleton<SceneFader>
{
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 1f;

    private bool isTransitioning;

    override protected void Awake()
    {
        if (_instance == null)
        {
            base.Awake();
        }
        else if (_instance != this)
        {
            SceneFader existing = _instance as SceneFader;
            if (existing != null && existing.fadeImage == null && fadeImage != null)
            {
                existing.fadeImage = fadeImage;
            }

            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (HasFadeImage()) StretchToFullScreen(fadeImage.rectTransform);
        SetAlpha(0f);
    }

    static void StretchToFullScreen(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(8f, 8f);
        rt.localScale = Vector3.one;
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.K))
        {
            Debug.Log("Pressed K " + isTransitioning);
            if (!isTransitioning) {
                StartCoroutine(Fade(1f - fadeImage.color.a));
            }
        }
#endif
    }

    public void FadeToScene(string sceneName, Transform newPosition)
    {
        Debug.Log("Fading to scene " + sceneName);
        if (!isTransitioning)
            StartCoroutine(TransitionRoutine(sceneName, newPosition));
    }

    public IEnumerator FadeToBlack()
    {
        if (isTransitioning)
        {
            yield break;
        }

        isTransitioning = true;
        yield return StartCoroutine(Fade(1f));
        isTransitioning = false;
    }

    public IEnumerator FadeFromBlack()
    {
        if (isTransitioning)
        {
            yield break;
        }

        isTransitioning = true;
        yield return StartCoroutine(Fade(0f));
        isTransitioning = false;
    }

    public void SetBlackImmediate()
    {
        if (!HasFadeImage()) return;
        SetAlpha(1f);
    }

    public void LoadSceneAndFadeFromBlack(string sceneName)
    {
        StartCoroutine(LoadSceneAndFadeFromBlackRoutine(sceneName));
    }

    private IEnumerator LoadSceneAndFadeFromBlackRoutine(string sceneName)
    {
        if (isTransitioning)
        {
            yield break;
        }

        isTransitioning = true;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName);
        while (loadOperation != null && !loadOperation.isDone)
        {
            yield return null;
        }

        // Let scene UI initialize before fading back in.
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();

        if (HasFadeImage())
        {
            SetBlackImmediate();
            yield return StartCoroutine(Fade(0f));
        }

        isTransitioning = false;
    }

    IEnumerator TransitionRoutine(string sceneName, Transform newPosition) {
        Vector3 position = newPosition.position;
        Quaternion rotation = newPosition.rotation;
        isTransitioning = true;

        Time.timeScale = 0f; // pause game

        // Fade out
        yield return StartCoroutine(Fade(1f));

        // Load scene async
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        // Wait until almost loaded
        while (op.progress < 0.9f)
        {
            yield return null;
        }

        // Activate scene
        op.allowSceneActivation = true;
        
        PlayerID.isReset = false;

        // wait until scene is actually done loading
        while (!op.isDone)
            yield return null;

        // Wait until Player is loaded
        while (!PlayerID.isReset)
        {
            yield return null;
        }
        
        // extra stabilization frames for UI rebuild
        yield return null;
        yield return null;

        // force UI to settle
        Canvas.ForceUpdateCanvases();

        // lock correct black state
        SetAlpha(1f);

        // Manually set player's transform for start position in new scene
        PlayerID.Instance.gameObject.transform.position = position;
        PlayerID.Instance.gameObject.transform.rotation = rotation;

        // Fade in
        yield return StartCoroutine(Fade(0f));

        Time.timeScale = 1f;

        isTransitioning = false;
    }

    IEnumerator Fade(float targetAlpha)
    {
        if (!HasFadeImage()) yield break;

        Debug.Log("Fading to " + targetAlpha);
        float startAlpha = fadeImage.color.a;
        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.unscaledDeltaTime;

            float t = time / fadeDuration;

            // Smooth easing (ease-in-out)
            t = t * t * (3f - 2f * t);

            float alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            Debug.Log(alpha);
            SetAlpha(alpha);

            yield return null;
        }

        SetAlpha(targetAlpha);
    }

    void SetAlpha(float a)
    {
        Color c = fadeImage.color;
        c.a = a;
        fadeImage.color = c;
    }

    private bool HasFadeImage()
    {
        if (fadeImage != null)
        {
            return true;
        }

        fadeImage = GetComponentInChildren<Image>(true);
        if (fadeImage == null)
        {
            Debug.LogWarning("SceneFader: fadeImage is missing. Assign it on SceneFader.");
            return false;
        }

        return true;
    }
}