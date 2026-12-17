using System;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class IllustratedDialogueLine
{
    public string speaker;

    [TextArea(2, 5)]
    public string text;

    [Header("이 줄의 일러스트 (비워두면 해당 슬롯 비움/숨김)")]
    public Sprite backgroundSprite;
    public Sprite leftCharacterSprite;
    public Sprite rightCharacterSprite;

    [Header("화자 강조 여부")]
    public bool highlightActiveSpeaker = true;
}

public class IllustratedTalk : MonoBehaviour
{
    [Header("대사 및 일러스트 목록")]
    public IllustratedDialogueLine[] lines;

    [Header("선행 퀘스트 완료 조건 (선택)")]
    public StageQuestTracker questTracker;
    [Tooltip("이 퀘스트 인덱스가 완료되어야 본 대사와 onDialogueEnd가 열림 (예: NPC 2는 0)")]
    public int requiredCompletedQuestIndex = -1;
    [Tooltip("선행 퀘스트가 아직 안 끝났을 때 대신 띄울 대사")]
    public IllustratedDialogueLine[] lockedLines;
    [Tooltip("선행 퀘스트 미완료 대사 후 onDialogueEnd(다음 퀘스트 시작 등)를 막고 닫기")]
    public bool blockEndEventsWhenLocked = true;

    [Header("선택지 (비워두면 선택지 안 뜸)")]
    public string choice1;
    public string choice2;
    public UnityEvent onChoice1;
    public UnityEvent onChoice2;

    [Header("상호작용 느낌표(프롬프트) 및 전용 대화창")]
    public GameObject exclamationMark;
    public GameObject prompt;
    public IllustratedDialogueBox dialogueBox;
    public UnityEvent onDialogueEnd;

    [Header("선택지/대화 종료 후 씬 이동 (선택)")]
    public bool loadSceneOnEnd = false;
    public string nextSceneName = "";

    private bool playerInRange = false;

    void Awake()
    {
        SetIndicatorVisible(false);
    }

    void OnEnable()
    {
        if (!playerInRange)
        {
            SetIndicatorVisible(false);
        }
    }

    void Update()
    {
        if (!playerInRange)
        {
            SetIndicatorVisible(false);
            return;
        }

        bool blocked = TimingBarMiniGame.IsAnyPlaying || AltarSocketMiniGame.IsPlaying || AltarSocketMiniGame.IsBlockingInteraction;
        bool canShowIndicator = !blocked && CanOpenDialogue();

        SetIndicatorVisible(canShowIndicator);

        if (dialogueBox != null)
        {
            if (canShowIndicator)
            {
                dialogueBox.nearTalk = this;
            }
            else if (dialogueBox.nearTalk == this)
            {
                dialogueBox.nearTalk = null;
            }
        }
    }

    public bool IsQuestRequirementMet()
    {
        if (requiredCompletedQuestIndex < 0 || questTracker == null)
        {
            return true;
        }
        return questTracker.IsQuestCompleted(requiredCompletedQuestIndex);
    }

    private bool CanOpenDialogue()
    {
        if (IsQuestRequirementMet())
        {
            return true;
        }
        return lockedLines != null && lockedLines.Length > 0;
    }

    public IllustratedDialogueLine[] GetActiveLines()
    {
        if (!IsQuestRequirementMet() && lockedLines != null && lockedLines.Length > 0)
        {
            return lockedLines;
        }
        return lines;
    }

    public bool HasChoice1()
    {
        return !string.IsNullOrWhiteSpace(choice1);
    }

    public bool HasChoice2()
    {
        return !string.IsNullOrWhiteSpace(choice2);
    }

    public void SetIndicatorVisible(bool visible)
    {
        if (exclamationMark != null && exclamationMark.activeSelf != visible)
        {
            exclamationMark.SetActive(visible);
        }
        if (prompt != null && prompt.activeSelf != visible)
        {
            prompt.SetActive(visible);
        }
    }

    public void Say()
    {
        if (TimingBarMiniGame.IsAnyPlaying || AltarSocketMiniGame.IsPlaying || AltarSocketMiniGame.IsBlockingInteraction)
        {
            return;
        }

        if (!CanOpenDialogue())
        {
            return;
        }

        if (dialogueBox != null)
        {
            dialogueBox.Open(this);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            bool blocked = TimingBarMiniGame.IsAnyPlaying || AltarSocketMiniGame.IsPlaying || AltarSocketMiniGame.IsBlockingInteraction;
            bool canShow = !blocked && CanOpenDialogue();

            SetIndicatorVisible(canShow);
            if (dialogueBox != null && canShow)
            {
                dialogueBox.nearTalk = this;
            }
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            SetIndicatorVisible(false);

            if (dialogueBox != null && dialogueBox.nearTalk == this)
            {
                dialogueBox.nearTalk = null;
            }
        }
    }
}