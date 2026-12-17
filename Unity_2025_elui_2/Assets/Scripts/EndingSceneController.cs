using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EndingSceneController : MonoBehaviour
{
    [Header("돌아갈 첫 씬 이름")]
    public string startSceneName = "Scene 1";

    [Header("페이드 아웃 (선택)")]
    public CanvasGroup fadeGroup;
    public float fadeDuration = 0.6f;

    private bool isRestarting = false;

    void Start()
    {
        isRestarting = false;
        if (fadeGroup != null)
        {
            fadeGroup.gameObject.SetActive(true);
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
        }
    }

    void Update()
    {
        if (isRestarting) { return; }

        if (IsRestartPressed())
        {
            isRestarting = true;
            StartCoroutine(ReturnToStartRoutine());
        }
    }

    bool IsRestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null &&
            (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            return true;
        }
#endif
        return false;
    }

    IEnumerator ReturnToStartRoutine()
    {
        if (fadeGroup != null && fadeDuration > 0f)
        {
            fadeGroup.gameObject.SetActive(true);
            fadeGroup.blocksRaycasts = true;

            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                fadeGroup.alpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
            fadeGroup.alpha = 1f;
        }

        if (!string.IsNullOrEmpty(startSceneName))
        {
            SceneManager.LoadScene(startSceneName);
        }
    }
}