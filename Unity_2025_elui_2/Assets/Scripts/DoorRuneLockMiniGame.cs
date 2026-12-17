using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DoorRuneLockMiniGame : MonoBehaviour
{
    public enum RuneSymbol
    {
        Square,       // □ 사각형
        UpChevron,    // ^ 위 화살표
        Diamond,      // ◇ 마름모
        FourStar,     // ✦ 십자 별
        FourDots,     // :: 점 4개
        CrescentMoon, // ☾ 초승달
        DownTriangle, // ▼ 역삼각형
        FourPetal     // ❖ 꽃무늬 마름모
    }

    [System.Serializable]
    public class RuneButtonSlot
    {
        public RuneSymbol symbol;
        public Button button;       // 아치 위의 UI Button
        public Image buttonImage;   // 어둡게 눌린 상태를 표현할 Image (비워두면 button.targetGraphic 자동 사용)
    }

    [Header("UI 패널 및 석판 힌트")]
    public GameObject doorLockPanel;
    public List<RuneButtonSlot> archButtons = new List<RuneButtonSlot>();
    public List<Image> tabletHintImages = new List<Image>(); // 하단 석판 4칸 이미지 (선택 사항)
    public List<RuneSymbol> passwordSequence = new List<RuneSymbol>
    {
        RuneSymbol.Diamond,      // 1번째: ◇
        RuneSymbol.UpChevron,    // 2번째: ^
        RuneSymbol.CrescentMoon, // 3번째: ☾
        RuneSymbol.FourPetal     // 4번째: ❖
    };

    [Header("버튼 눌림 / 오답 색상 설정")]
    public Color normalColor = Color.white;
    public Color pressedDarkColor = new Color(0.42f, 0.42f, 0.48f, 1f); // 눌렸을 때 어두운 색
    public Color wrongFlashColor = new Color(1f, 0.45f, 0.45f, 1f);    // 틀렸을 때 잠깐 붉어지는 색
    public float wrongResetDelay = 0.45f;

    [Header("클리어 후 Elder_1 / Door 연동 및 씬 이동")]
    public GameObject doorObject;          // Hierarchy의 Door 오브젝트 (활성화할 대상)
    public Talk elderTalk;                 // NPC 2 아래 Elder_1의 Talk 컴포넌트
    public DialogueBox dialogueBox;        // 퍼즐 중 대화 충돌 방지용 DialogueBox (비워두면 자동 탐색)
    public float clearDelayBeforeAction = 0.4f;
    public bool loadNextSceneAfterUnlock = false; // Elder_1 선택지/컷신에서 씬 이동을 처리하면 false 유지
    public float nextSceneDelay = 1.2f;
    public string nextSceneName = "Scene 3";

    public static bool IsPlaying { get; private set; }

    private int currentStep = 0;
    private bool isBusy = false;

    void Awake()
    {
        IsPlaying = false;
        SetupButtons();

        if (dialogueBox == null)
        {
            dialogueBox = FindFirstObjectByType<DialogueBox>();
        }

        if (doorLockPanel != null)
        {
            doorLockPanel.SetActive(false);
        }
    }

    private void SetupButtons()
    {
        for (int i = 0; i < archButtons.Count; i++)
        {
            RuneButtonSlot slot = archButtons[i];
            if (slot == null || slot.button == null) { continue; }

            if (slot.buttonImage == null)
            {
                slot.buttonImage = slot.button.targetGraphic as Image;
            }

            slot.button.transition = Selectable.Transition.None;

            RuneSymbol capturedSymbol = slot.symbol;
            RuneButtonSlot capturedSlot = slot;

            slot.button.onClick.RemoveAllListeners();
            slot.button.onClick.AddListener(() => OnRuneButtonClicked(capturedSlot, capturedSymbol));
        }
    }

    // NPC 2 대화 선택지(On Choice 1) 또는 문 접근 이벤트에서 호출
    public void OpenDoorLockMiniGame()
    {
        StopAllCoroutines();
        SetupButtons();

        currentStep = 0;
        isBusy = false;
        IsPlaying = true;

        if (dialogueBox == null)
        {
            dialogueBox = FindFirstObjectByType<DialogueBox>();
        }

        if (dialogueBox != null)
        {
            dialogueBox.nearTalk = null;
            if (dialogueBox.isOpen)
            {
                dialogueBox.Close();
            }
        }

        if (doorLockPanel != null)
        {
            doorLockPanel.SetActive(true);
            doorLockPanel.transform.SetAsLastSibling();
        }

        ResetAllButtonsVisual();
    }

    public void CloseDoorLockMiniGame()
    {
        StopAllCoroutines();
        IsPlaying = false;
        isBusy = false;
        currentStep = 0;

        if (doorLockPanel != null)
        {
            doorLockPanel.SetActive(false);
        }
    }

    private void OnRuneButtonClicked(RuneButtonSlot clickedSlot, RuneSymbol clickedSymbol)
    {
        if (!IsPlaying || isBusy) { return; }
        if (passwordSequence == null || passwordSequence.Count == 0) { return; }

        RuneSymbol expected = passwordSequence[currentStep];

        if (clickedSymbol == expected)
        {
            SetSlotPressedState(clickedSlot, true);

            if (tabletHintImages != null && currentStep < tabletHintImages.Count && tabletHintImages[currentStep] != null)
            {
                tabletHintImages[currentStep].color = pressedDarkColor;
            }

            currentStep++;

            if (currentStep >= passwordSequence.Count)
            {
                isBusy = true;
                StartCoroutine(CompleteDoorUnlockRoutine());
            }
        }
        else
        {
            isBusy = true;
            StartCoroutine(WrongSequenceRoutine(clickedSlot));
        }
    }

    private void SetSlotPressedState(RuneButtonSlot slot, bool isPressed)
    {
        if (slot == null) { return; }

        if (slot.button != null)
        {
            slot.button.interactable = !isPressed;
        }

        if (slot.buttonImage != null)
        {
            slot.buttonImage.color = isPressed ? pressedDarkColor : normalColor;
        }
    }

    private void ResetAllButtonsVisual()
    {
        for (int i = 0; i < archButtons.Count; i++)
        {
            SetSlotPressedState(archButtons[i], false);
        }

        if (tabletHintImages != null)
        {
            for (int i = 0; i < tabletHintImages.Count; i++)
            {
                if (tabletHintImages[i] != null)
                {
                    tabletHintImages[i].color = normalColor;
                }
            }
        }
    }

    private IEnumerator WrongSequenceRoutine(RuneButtonSlot wrongSlot)
    {
        if (wrongSlot != null && wrongSlot.buttonImage != null)
        {
            wrongSlot.buttonImage.color = wrongFlashColor;
        }

        yield return new WaitForSeconds(wrongResetDelay);

        currentStep = 0;
        ResetAllButtonsVisual();
        isBusy = false;
    }

    private IEnumerator CompleteDoorUnlockRoutine()
    {
        if (clearDelayBeforeAction > 0f)
        {
            yield return new WaitForSeconds(clearDelayBeforeAction);
        }

        // 미니게임 패널 먼저 닫고 조작 잠금 해제 (이어지는 Elder_1 대화 및 컷신이 동작하도록)
        if (doorLockPanel != null)
        {
            doorLockPanel.SetActive(false);
        }

        IsPlaying = false;
        isBusy = false;
        currentStep = 0;

        if (doorObject != null)
        {
            doorObject.SetActive(true);
        }

        if (elderTalk != null)
        {
            elderTalk.Say();
        }

        if (loadNextSceneAfterUnlock && !string.IsNullOrWhiteSpace(nextSceneName))
        {
            if (nextSceneDelay > 0f)
            {
                yield return new WaitForSeconds(nextSceneDelay);
            }
            SceneManager.LoadScene(nextSceneName);
        }
    }
}