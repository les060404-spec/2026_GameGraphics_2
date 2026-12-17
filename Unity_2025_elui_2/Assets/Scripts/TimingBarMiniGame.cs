using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class TimingBarMiniGame : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject panelRoot;
    public RectTransform barAreaRect;
    public List<RectTransform> targetZones = new List<RectTransform>();
    public RectTransform pointerRect;

    [Header("난이도 및 판정 설정")]
    public float moveSpeed = 1000f;
    public float padding = 24f;
    public float hitTolerance = 18f;
    public int requiredHits = 3;
    public bool resetHitsOnMiss = false;
    public float completeDelay = 0.05f;

    public static bool IsAnyPlaying { get; private set; }

    [Header("성공 시 실행")]
    public UnityEvent onSuccess;

    private float minX;
    private float maxX;
    private float currentX;
    private int direction = 1;
    private int currentIndex = 0;
    private bool isPlaying = false;
    private bool isCompleted = false;

    void Awake()
    {
        IsAnyPlaying = false;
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
            IsAnyPlaying = false;
        }
    }

    public void StartMiniGame()
    {
        currentIndex = 0;
        isCompleted = false;
        isPlaying = true;
        IsAnyPlaying = true;
        direction = 1;

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }

        RefreshTargetZones();
        RecalculateBounds();
        currentX = minX;
        ApplyPointerPosition();
    }

    public void CloseMiniGame()
    {
        isPlaying = false;
        IsAnyPlaying = false;
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void RefreshTargetZones()
    {
        if (targetZones == null) { return; }

        int targetCount = Mathf.Min(requiredHits, targetZones.Count);
        for (int i = 0; i < targetZones.Count; i++)
        {
            if (targetZones[i] != null)
            {
                bool shouldShow = (i < targetCount) && (i == currentIndex);
                targetZones[i].gameObject.SetActive(shouldShow);
            }
        }
    }

    private void RecalculateBounds()
    {
        float halfWidth = 300f;
        if (barAreaRect != null)
        {
            halfWidth = Mathf.Max(50f, barAreaRect.rect.width * 0.5f - padding);
        }

        minX = -halfWidth;
        maxX = halfWidth;
    }

    private void ApplyPointerPosition()
    {
        if (pointerRect == null) { return; }
        Vector2 pos = pointerRect.anchoredPosition;
        pos.x = currentX;
        pointerRect.anchoredPosition = pos;
    }

    void Update()
    {
        if (!isPlaying || isCompleted) { return; }

        Keyboard kb = Keyboard.current;
        if (kb == null) { return; }

        currentX += direction * moveSpeed * Time.deltaTime;
        if (currentX >= maxX)
        {
            currentX = maxX;
            direction = -1;
        }
        else if (currentX <= minX)
        {
            currentX = minX;
            direction = 1;
        }

        ApplyPointerPosition();

        if (kb.spaceKey.wasPressedThisFrame)
        {
            CheckHit();
        }
    }

    private void CheckHit()
    {
        RectTransform activeZone = GetCurrentZone();
        bool isHit = IsPointerInsideZone(activeZone);

        if (isHit)
        {
            currentIndex++;

            int goalCount = (targetZones != null && targetZones.Count > 0)
                ? Mathf.Min(requiredHits, targetZones.Count)
                : requiredHits;

            if (currentIndex >= goalCount)
            {
                isCompleted = true;
                isPlaying = false;
                SetAllZonesActive(false);
                StartCoroutine(CompleteRoutine());
            }
            else
            {
                RefreshTargetZones();
            }
        }
        else if (resetHitsOnMiss)
        {
            currentIndex = 0;
            RefreshTargetZones();
        }
    }

    private RectTransform GetCurrentZone()
    {
        if (targetZones == null || targetZones.Count == 0) { return null; }
        if (currentIndex < 0 || currentIndex >= targetZones.Count) { return null; }
        return targetZones[currentIndex];
    }

    private void SetAllZonesActive(bool active)
    {
        if (targetZones == null) { return; }
        for (int i = 0; i < targetZones.Count; i++)
        {
            if (targetZones[i] != null)
            {
                targetZones[i].gameObject.SetActive(active);
            }
        }
    }

    private bool IsPointerInsideZone(RectTransform zone)
    {
        if (pointerRect == null || zone == null) { return true; }

        float pointerX = pointerRect.position.x;
        float targetCenterX = zone.position.x;
        float targetHalfWidth = zone.rect.width * 0.5f * zone.lossyScale.x;
        float toleranceWorld = hitTolerance * zone.lossyScale.x;

        return Mathf.Abs(pointerX - targetCenterX) <= (targetHalfWidth + toleranceWorld);
    }

    private IEnumerator CompleteRoutine()
    {
        if (completeDelay > 0f)
        {
            yield return new WaitForSeconds(completeDelay);
        }
        CloseMiniGame();
        onSuccess?.Invoke();
    }
}