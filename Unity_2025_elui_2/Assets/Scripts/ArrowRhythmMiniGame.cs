using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ArrowRhythmMiniGame : MonoBehaviour
{
    public enum DirectionType
    {
        Up,
        Down,
        Left,
        Right
    }

    [Serializable]
    public class ArrowSlotUI
    {
        public GameObject activeObj;   // 컬러 화살표 (Image/1 ~ 6)
        public GameObject clearedObj;  // 색이 빠진 회색 화살표 (GameObject/1 ~ 6)
    }

    [Header("UI 연결")]
    public GameObject panelRoot;
    public List<ArrowSlotUI> arrowSlots = new List<ArrowSlotUI>();

    [Header("패턴 설정")]
    public bool randomizePattern = false;
    public List<DirectionType> fixedPattern = new List<DirectionType>()
    {
        DirectionType.Up,
        DirectionType.Left,
        DirectionType.Down,
        DirectionType.Right,
        DirectionType.Up,
        DirectionType.Right
    };
    public bool resetOnWrongInput = false;
    public float completeDelay = 0.03f;

    [Header("성공 시 실행")]
    public UnityEvent onSuccess;

    private readonly List<DirectionType> currentPattern = new List<DirectionType>();
    private int currentIndex = 0;
    private bool isPlaying = false;
    private bool isCompleted = false;

    void Awake()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void StartMiniGame()
    {
        BuildPattern();
        currentIndex = 0;
        isCompleted = false;
        isPlaying = true;

        RefreshSlotsVisual();

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    public void CloseMiniGame()
    {
        isPlaying = false;
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void BuildPattern()
    {
        currentPattern.Clear();
        int count = arrowSlots.Count;

        if (randomizePattern)
        {
            for (int i = 0; i < count; i++)
            {
                int rand = UnityEngine.Random.Range(0, 4);
                currentPattern.Add((DirectionType)rand);
            }
            return;
        }

        List<DirectionType> source = (fixedPattern != null && fixedPattern.Count > 0)
            ? fixedPattern
            : new List<DirectionType>
            {
                DirectionType.Up,
                DirectionType.Left,
                DirectionType.Down,
                DirectionType.Right,
                DirectionType.Up,
                DirectionType.Right
            };

        for (int i = 0; i < count; i++)
        {
            currentPattern.Add(source[i % source.Count]);
        }
    }

    private void RefreshSlotsVisual()
    {
        for (int i = 0; i < arrowSlots.Count; i++)
        {
            ArrowSlotUI slot = arrowSlots[i];
            if (slot == null) { continue; }

            bool isCleared = i < currentIndex;

            if (slot.activeObj != null)
            {
                slot.activeObj.SetActive(!isCleared);
            }
            if (slot.clearedObj != null)
            {
                slot.clearedObj.SetActive(isCleared);
            }
        }
    }

    void Update()
    {
        if (!isPlaying || isCompleted) { return; }

        Keyboard kb = Keyboard.current;
        if (kb == null) { return; }

        if (!TryGetPressedDirection(kb, out DirectionType pressedDir)) { return; }
        if (currentIndex >= currentPattern.Count) { return; }

        if (pressedDir == currentPattern[currentIndex])
        {
            currentIndex++;
            RefreshSlotsVisual();

            if (currentIndex >= currentPattern.Count)
            {
                isCompleted = true;
                isPlaying = false;
                StartCoroutine(CompleteRoutine());
            }
        }
        else if (resetOnWrongInput)
        {
            currentIndex = 0;
            RefreshSlotsVisual();
        }
    }

    private bool TryGetPressedDirection(Keyboard kb, out DirectionType dir)
    {
        if (kb.upArrowKey.wasPressedThisFrame)
        {
            dir = DirectionType.Up;
            return true;
        }
        if (kb.downArrowKey.wasPressedThisFrame)
        {
            dir = DirectionType.Down;
            return true;
        }
        if (kb.leftArrowKey.wasPressedThisFrame)
        {
            dir = DirectionType.Left;
            return true;
        }
        if (kb.rightArrowKey.wasPressedThisFrame)
        {
            dir = DirectionType.Right;
            return true;
        }

        dir = DirectionType.Up;
        return false;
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