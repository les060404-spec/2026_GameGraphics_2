using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DoorCutsceneController : MonoBehaviour
{
    [Header("카메라 및 타겟 연결")]
    public Camera targetCamera;
    public Transform doorTarget;

    [Header("화이트아웃 페이드 (클로즈업과 동시 진행)")]
    public CanvasGroup whiteFadeGroup;
    [Range(0f, 0.9f)]
    public float fadeStartRatio = 0f; // 0이면 클로즈업 시작과 동시에 페이드 시작

    [Header("카메라 클로즈업 설정")]
    public float moveDuration = 0.8f;
    public float zoomInSize = 2.5f;
    public float holdAfterZoom = 0f;

    [Header("문 열림 연출 (선택)")]
    public Animator doorAnimator;
    public string openTriggerName = "Open";
    public SpriteRenderer doorSpriteRenderer;
    public Sprite openedDoorSprite;
    public float doorShakeAmount = 0.08f;

    [Header("다음 씬 이동")]
    public string nextSceneName = "Scene 4";

    private bool isPlaying = false;

    public void StartDoorCutscene()
    {
        if (isPlaying) { return; }
        StartCoroutine(PlayCutsceneRoutine());
    }

    IEnumerator PlayCutsceneRoutine()
    {
        isPlaying = true;

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null)
        {
            targetCamera.transform.SetParent(null);
        }

        if (whiteFadeGroup != null)
        {
            whiteFadeGroup.gameObject.SetActive(true);
            whiteFadeGroup.alpha = 0f;
        }

        Vector3 startPos = targetCamera.transform.position;
        Vector3 endPos = new Vector3(doorTarget.position.x, doorTarget.position.y, startPos.z);
        float startSize = targetCamera.orthographicSize;

        // 1단계: 카메라 이동 + 줌인 + 화이트아웃 동시 진행
        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            float smoothT = t * t * (3f - 2f * t);

            targetCamera.transform.position = Vector3.Lerp(startPos, endPos, smoothT);
            targetCamera.orthographicSize = Mathf.Lerp(startSize, zoomInSize, smoothT);

            if (whiteFadeGroup != null)
            {
                float denom = Mathf.Max(0.0001f, 1f - fadeStartRatio);
                float fadeT = Mathf.Clamp01((t - fadeStartRatio) / denom);
                whiteFadeGroup.alpha = fadeT;
            }

            yield return null;
        }

        targetCamera.transform.position = endPos;
        targetCamera.orthographicSize = zoomInSize;
        if (whiteFadeGroup != null)
        {
            whiteFadeGroup.alpha = 1f;
        }

        // 2단계: 문 열림 연출 (필요할 때만 설정)
        if (doorAnimator != null && !string.IsNullOrEmpty(openTriggerName))
        {
            doorAnimator.SetTrigger(openTriggerName);
        }

        if (doorTarget != null && doorShakeAmount > 0f)
        {
            Vector3 doorOrigin = doorTarget.position;
            float shakeElapsed = 0f;
            float shakeDuration = 0.25f;

            while (shakeElapsed < shakeDuration)
            {
                shakeElapsed += Time.deltaTime;
                float offsetX = Random.Range(-doorShakeAmount, doorShakeAmount);
                doorTarget.position = new Vector3(doorOrigin.x + offsetX, doorOrigin.y, doorOrigin.z);
                yield return null;
            }
            doorTarget.position = doorOrigin;
        }

        if (doorSpriteRenderer != null && openedDoorSprite != null)
        {
            doorSpriteRenderer.sprite = openedDoorSprite;
        }

        if (holdAfterZoom > 0f)
        {
            yield return new WaitForSeconds(holdAfterZoom);
        }

        // 3단계: 바로 다음 씬으로 이동
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}