using UnityEngine;
using UnityEngine.Events;

public class Talk : MonoBehaviour
{
    public DialogueLine[] lines;
    public string choice1;
    public string choice2;
    public UnityEvent onChoice1;
    public UnityEvent onChoice2;
    public GameObject prompt;
    public DialogueBox dialogueBox;
    public UnityEvent onDialogueEnd;

    [Header("고대의 문 퍼즐 충돌 방지 (선택)")]
    [Tooltip("고대의 문 퍼즐 패널 오브젝트를 연결하면 퍼즐이 켜진 동안 대화를 막음")]
    public GameObject ancientDoorPuzzlePanel;

    public bool HasChoice1()
    {
        return !string.IsNullOrWhiteSpace(choice1);
    }

    public bool HasChoice2()
    {
        return !string.IsNullOrWhiteSpace(choice2);
    }

    public bool giveStoneOnEnd = false;

    private bool IsBlocked()
    {
        if (TimingBarMiniGame.IsAnyPlaying || AltarSocketMiniGame.IsPlaying || AltarSocketMiniGame.IsBlockingInteraction)
        {
            return true;
        }

        if (ancientDoorPuzzlePanel != null && ancientDoorPuzzlePanel.activeInHierarchy)
        {
            return true;
        }

        return false;
    }

    public void Say()
    {
        if (IsBlocked())
        {
            if (dialogueBox != null && dialogueBox.nearTalk == this)
            {
                dialogueBox.nearTalk = null;
            }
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
            bool blocked = IsBlocked();

            if (prompt != null)
            {
                prompt.SetActive(!blocked);
            }
            if (dialogueBox != null)
            {
                dialogueBox.nearTalk = blocked ? null : this;
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (prompt != null)
            {
                prompt.SetActive(false);
            }
            if (dialogueBox != null && dialogueBox.nearTalk == this)
            {
                dialogueBox.nearTalk = null;
            }
        }
    }
}