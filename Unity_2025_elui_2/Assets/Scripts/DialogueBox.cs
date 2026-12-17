using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

public class DialogueBox : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text nameText;
    public TMP_Text bodyText;
    public GameObject choicePanel;
    public TMP_Text choiceText1;
    public TMP_Text choiceText2;
    public bool isOpen = false;
    public Talk nearTalk;
    public Door nearDoor;
    public Item nearItem;
    public Image portraitImage;

    [Header("미니게임 및 고대의 문 충돌 방지 (선택)")]
    public SpaceMashMiniGame spaceMiniGame;
    public ArrowRhythmMiniGame arrowMiniGame;
    public TimingBarMiniGame timingMiniGame;
    [Tooltip("고대의 문 퍼즐 UI 패널 (이 UI가 켜지는 순간을 기점으로 E키 대화 입력 비활성화)")]
    public GameObject ancientDoorPuzzlePanel;
    public float eKeyCooldownAfterAction = 0.15f;

    private System.Action onAfterMessageClose;
    private Talk current;
    private int index = 0;
    private bool choosing = false;
    private int selectedChoice = 1;
    private bool stoneRewardGiven = false;
    private bool isMessageOnly = false;
    private float messageCloseCooldown = 0f;
    private float actionCooldown = 0f;
    private bool wasPuzzleOpen = false;

    public bool IsAncientDoorPuzzleOpen()
    {
        return ancientDoorPuzzlePanel != null && ancientDoorPuzzlePanel.activeInHierarchy;
    }

    private void BlockByPuzzleUiIfNeeded()
    {
        bool puzzleOpen = IsAncientDoorPuzzleOpen();
        if (puzzleOpen)
        {
            if (!wasPuzzleOpen && isOpen)
            {
                Close();
            }
            nearTalk = null;
        }
        wasPuzzleOpen = puzzleOpen;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) { return; }

        if (actionCooldown > 0f)
        {
            actionCooldown -= Time.deltaTime;
        }

        BlockByPuzzleUiIfNeeded();

        // 고대의 문 퍼즐 UI가 켜진 상태에서는 E키 대화/상호작용 비활성화
        if (IsAncientDoorPuzzleOpen())
        {
            return;
        }

        // 제단 미니게임 실행 중 또는 부족 멘트 창을 E키로 닫은 직후 쿨다운 중에는 대화/상호작용 차단
        if (AltarSocketMiniGame.IsPlaying || AltarSocketMiniGame.IsBlockingInteraction)
        {
            return;
        }

        // 스페이스 연타 미니게임이 진행 중이면 대화/상호작용 키 입력을 막음
        if (spaceMiniGame != null && spaceMiniGame.panelRoot != null && spaceMiniGame.panelRoot.activeSelf)
        {
            return;
        }

        // 방향키 리듬게임이 진행 중이면 대화/상호작용 키 입력을 막음
        if (arrowMiniGame != null && arrowMiniGame.panelRoot != null && arrowMiniGame.panelRoot.activeSelf)
        {
            return;
        }
        if (timingMiniGame != null && timingMiniGame.panelRoot != null && timingMiniGame.panelRoot.activeSelf)
        {
            return;
        }

        if (TimingBarMiniGame.IsAnyPlaying)
        {
            return;
        }

        // 아이템 획득 등 한 줄 알림이 떠 있을 때 일정 시간 지난 뒤 키 입력으로 닫기
        if (isMessageOnly)
        {
            if (messageCloseCooldown > 0f)
            {
                messageCloseCooldown -= Time.deltaTime;
                return;
            }

            if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
            {
                isMessageOnly = false;
                Close();
            }
            return;
        }

        if (choosing)
        {
            bool hasChoice2 = current != null && current.HasChoice2();

            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            {
                selectedChoice = 1;
                RefreshChoiceCursor();
            }
            else if ((kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) && hasChoice2)
            {
                selectedChoice = 2;
                RefreshChoiceCursor();
            }
            else if (kb.digit1Key.wasPressedThisFrame)
            {
                selectedChoice = 1;
                RefreshChoiceCursor();
                Choose(1);
            }
            else if (kb.digit2Key.wasPressedThisFrame && hasChoice2)
            {
                selectedChoice = 2;
                RefreshChoiceCursor();
                Choose(2);
            }
            else if ((kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) && actionCooldown <= 0f)
            {
                actionCooldown = eKeyCooldownAfterAction;
                Choose(selectedChoice);
            }
        }
        else if (kb.eKey.wasPressedThisFrame && actionCooldown <= 0f)
        {
            actionCooldown = eKeyCooldownAfterAction;
            if (isOpen) { Next(); }
            else if (nearItem != null) { nearItem.StartInteractionOrCollect(); }
            else if (nearTalk != null) { Open(nearTalk); }
            else if (nearDoor != null) { nearDoor.Use(); }
        }
    }

    // 코드에서 직접 획득 대사/알림 문구를 띄울 때 호출
    public void ShowMessage(string message, System.Action afterClose = null)
    {
        if (IsAncientDoorPuzzleOpen()) { return; }

        isMessageOnly = true;
        messageCloseCooldown = 0.25f;
        actionCooldown = 0.2f;
        onAfterMessageClose = afterClose;
        current = null;
        choosing = false;
        isOpen = true;

        if (choicePanel != null) { choicePanel.SetActive(false); }
        if (portraitImage != null) { portraitImage.gameObject.SetActive(false); }
        if (nameText != null) { nameText.text = ""; }
        if (bodyText != null) { bodyText.text = message; }
        if (panel != null) { panel.SetActive(true); }
    }

    public void Open(Talk talk)
    {
        if (IsAncientDoorPuzzleOpen())
        {
            return;
        }

        if (AltarSocketMiniGame.IsPlaying || AltarSocketMiniGame.IsBlockingInteraction)
        {
            return;
        }

        isMessageOnly = false;
        messageCloseCooldown = 0f;
        actionCooldown = eKeyCooldownAfterAction;
        current = talk;
        index = 0;
        isOpen = true;
        if (panel != null) { panel.SetActive(true); }
        ShowLine();
    }

    void ShowLine()
    {
        if (current == null || current.lines == null || current.lines.Length == 0) { return; }

        nameText.text = current.lines[index].speaker;
        bodyText.text = current.lines[index].text;

        Sprite face = current.lines[index].portrait;
        portraitImage.sprite = face;
        portraitImage.gameObject.SetActive(face != null);

        bool last = index == current.lines.Length - 1;
        if (last && current.HasChoice1()) { ShowChoices(); }
    }

    void Next()
    {
        index += 1;
        if (current != null && index < current.lines.Length) { ShowLine(); }
        else { Close(); }
    }

    void ShowChoices()
    {
        choosing = true;
        selectedChoice = 1;

        bool hasChoice2 = current != null && current.HasChoice2();
        choiceText2.gameObject.SetActive(hasChoice2);

        RefreshChoiceCursor();
        choicePanel.SetActive(true);
    }

    void RefreshChoiceCursor()
    {
        string prefix1 = (selectedChoice == 1) ? "> " : "   ";
        choiceText1.text = prefix1 + (current != null ? current.choice1 : "");

        if (current != null && current.HasChoice2())
        {
            string prefix2 = (selectedChoice == 2) ? "> " : "   ";
            choiceText2.text = prefix2 + current.choice2;
        }
        else
        {
            choiceText2.text = "";
        }
    }

    void Choose(int number)
    {
        Talk chosen = current;
        Close();
        if (chosen != null)
        {
            if (number == 1) { chosen.onChoice1.Invoke(); }
            else { chosen.onChoice2.Invoke(); }
        }
    }

    public void Close()
    {
        Talk finishedTalk = current;
        System.Action afterMsg = onAfterMessageClose;

        isMessageOnly = false;
        messageCloseCooldown = 0f;
        actionCooldown = eKeyCooldownAfterAction;
        onAfterMessageClose = null;
        choosing = false;
        isOpen = false;

        if (panel != null) { panel.SetActive(false); }
        if (choicePanel != null) { choicePanel.SetActive(false); }
        current = null;

        if (finishedTalk != null && finishedTalk.giveStoneOnEnd && !stoneRewardGiven)
        {
            Inventory inv = FindFirstObjectByType<Inventory>();
            if (inv != null)
            {
                stoneRewardGiven = true;
                inv.AddStone();
            }
        }

        if (afterMsg != null)
        {
            afterMsg.Invoke();
        }

        if (finishedTalk != null && finishedTalk.onDialogueEnd != null)
        {
            finishedTalk.onDialogueEnd.Invoke();
        }
    }
}