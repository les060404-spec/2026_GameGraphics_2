using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SpaceMashMiniGame : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject panelRoot;           // SpaceMiniGamePanel
    public Image gaugeFillImage;           // GaugeFill (Image Type: Filled)
    public GameObject spaceKeyNormalObj;   // SpaceKeyIcon 1 (누르기 전)
    public GameObject spaceKeyPressedObj;  // SpaceKeyIcon 2 (누른 후)

    [Header("게이지 밸런스")]
    [Range(0.02f, 0.5f)]
    public float fillPerPress = 0.12f;
    public float decayPerSecond = 0.18f;
    public float pressAnimDuration = 0.08f;

    public static bool IsPlaying { get; private set; }

    [Header("성공 시 실행")]
    public UnityEvent onSuccess;

    private float currentFill = 0f;
    private bool isPlaying = false;
    private bool isCompleted = false;
    private Coroutine pressAnimRoutine;

    void Awake()
    {
        IsPlaying = false;
        SetIdleVisual();
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    void OnDisable()
    {
        if (isPlaying)
        {
            isPlaying = false;
            IsPlaying = false;
        }
    }

    public void StartMiniGame()
    {
        isPlaying = true;
        IsPlaying = true;
        isCompleted = false;
        currentFill = 0f;

        if (gaugeFillImage != null)
        {
            gaugeFillImage.fillAmount = 0f;
        }

        SetIdleVisual();

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    public void CloseMiniGame()
    {
        isPlaying = false;
        IsPlaying = false;
        if (pressAnimRoutine != null)
        {
            StopCoroutine(pressAnimRoutine);
        }
        SetIdleVisual();

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    void Update()
    {
        if (!isPlaying || isCompleted) { return; }

        Keyboard kb = Keyboard.current;
        bool spacePressed = kb != null && kb.spaceKey.wasPressedThisFrame;

        if (spacePressed)
        {
            currentFill = Mathf.Clamp01(currentFill + fillPerPress);
            TriggerPressMotion();

            if (currentFill >= 1f)
            {
                isCompleted = true;
                isPlaying = false;
                IsPlaying = false;
                if (gaugeFillImage != null)
                {
                    gaugeFillImage.fillAmount = 1f;
                }
                StartCoroutine(CompleteAfterMotion());
                return;
            }
        }
        else if (decayPerSecond > 0f)
        {
            currentFill = Mathf.Clamp01(currentFill - decayPerSecond * Time.deltaTime);
        }

        if (gaugeFillImage != null)
        {
            gaugeFillImage.fillAmount = currentFill;
        }
    }

    private void TriggerPressMotion()
    {
        if (pressAnimRoutine != null)
        {
            StopCoroutine(pressAnimRoutine);
        }
        pressAnimRoutine = StartCoroutine(PressMotionRoutine());
    }

    private IEnumerator PressMotionRoutine()
    {
        ApplyPressedVisual();
        yield return new WaitForSeconds(pressAnimDuration);
        SetIdleVisual();
    }

    private IEnumerator CompleteAfterMotion()
    {
        yield return new WaitForSeconds(pressAnimDuration);
        CloseMiniGame();
        onSuccess?.Invoke();
    }

    private void ApplyPressedVisual()
    {
        if (spaceKeyNormalObj != null)
        {
            spaceKeyNormalObj.SetActive(false);
        }
        if (spaceKeyPressedObj != null)
        {
            spaceKeyPressedObj.SetActive(true);
        }
    }

    private void SetIdleVisual()
    {
        if (spaceKeyNormalObj != null)
        {
            spaceKeyNormalObj.SetActive(true);
        }
        if (spaceKeyPressedObj != null)
        {
            spaceKeyPressedObj.SetActive(false);
        }
    }
}