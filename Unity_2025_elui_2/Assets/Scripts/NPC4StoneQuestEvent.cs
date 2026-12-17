using UnityEngine;

public class NPC4StoneQuestEvent : MonoBehaviour
{
    [Header("연결 오브젝트")]
    public TimingBarMiniGame timingBarMiniGame;
    public DialogueBox dialogueBox;

    [Header("Elder 이동 및 대화")]
    public Transform playerTransform;
    public Transform elderMoveTarget;
    public Talk elderTalk;

    [Header("문구 설정")]
    public string rewardMessage = "고대의 문석 획득";

    private bool stoneGiven = false;

    public void StartTimingMiniGame()
    {
        if (timingBarMiniGame != null)
        {
            timingBarMiniGame.StartMiniGame();
        }
    }

    public void OnTimingBarSuccess()
    {
        if (!stoneGiven)
        {
            stoneGiven = true;
            Inventory inv = FindFirstObjectByType<Inventory>();
            if (inv != null)
            {
                inv.AddStone();
            }
        }

        if (dialogueBox == null)
        {
            dialogueBox = FindFirstObjectByType<DialogueBox>();
        }

        if (dialogueBox != null)
        {
            dialogueBox.ShowMessage(rewardMessage, MoveToElderAndTalk);
        }
        else
        {
            MoveToElderAndTalk();
        }
    }

    private void MoveToElderAndTalk()
    {
        if (playerTransform != null && elderMoveTarget != null)
        {
            playerTransform.position = elderMoveTarget.position;
        }

        if (dialogueBox == null)
        {
            dialogueBox = FindFirstObjectByType<DialogueBox>();
        }

        if (dialogueBox != null && elderTalk != null)
        {
            dialogueBox.Open(elderTalk);
        }
    }
}