using UnityEngine;

public class Item : MonoBehaviour
{
    public enum ItemType
    {
        Key,
        Leaf,
        Stone
    }

    public ItemType itemType = ItemType.Key;
    public GameObject prompt;
    public DialogueBox dialogueBox;

    [Header("스페이스 연타 미니게임 (Key 전용)")]
    public SpaceMashMiniGame spaceMiniGame;
    [Header("방향키 미니게임 (Leaf 전용)")]
    public ArrowRhythmMiniGame arrowMiniGame;

    private Inventory playerInventory;
    private bool isMiniGameStarted = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInventory = other.GetComponent<Inventory>();
            if (prompt != null)
            {
                prompt.SetActive(true);
            }
            if (dialogueBox != null)
            {
                dialogueBox.nearItem = this;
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
            if (dialogueBox != null && dialogueBox.nearItem == this)
            {
                dialogueBox.nearItem = null;
            }
            playerInventory = null;
        }
    }

    // 기존 Collect() 대신 이 함수를 호출하면 Key일 때 미니게임부터 시작합니다.
    public void StartInteractionOrCollect()
    {
        if (itemType == ItemType.Key && spaceMiniGame != null)
        {
            if (isMiniGameStarted) { return; }
            isMiniGameStarted = true;

            if (prompt != null)
            {
                prompt.SetActive(false);
            }

            spaceMiniGame.StartMiniGame();
            return;
        }

        Collect();
    }

    public void Collect()
    {
        if (playerInventory == null)
        {
            playerInventory = FindFirstObjectByType<Inventory>();
        }

        string itemLabel = "고대의 문석";

        if (playerInventory != null)
        {
            if (itemType == ItemType.Key)
            {
                itemLabel = "기억의 수정";
                playerInventory.AddKey();
            }
            else if (itemType == ItemType.Leaf)
            {
                itemLabel = "생명의 잎";
                playerInventory.AddLeaf();
            }
            else if (itemType == ItemType.Stone)
            {
                itemLabel = "고대의 석판";
                playerInventory.AddStone();
            }
        }
        else
        {
            if (itemType == ItemType.Key) { itemLabel = "기억의 수정"; }
            else if (itemType == ItemType.Leaf) { itemLabel = "생명의 잎"; }
        }

        if (prompt != null)
        {
            prompt.SetActive(false);
        }
        if (dialogueBox != null && dialogueBox.nearItem == this)
        {
            dialogueBox.nearItem = null;
        }

        if (dialogueBox == null)
        {
            dialogueBox = FindFirstObjectByType<DialogueBox>();
        }

        if (dialogueBox != null)
        {
            dialogueBox.ShowMessage($"{itemLabel} 획득");
        }

        Destroy(gameObject);
        if (itemType == ItemType.Key && spaceMiniGame != null)
        {
            if (isMiniGameStarted) { return; }
            isMiniGameStarted = true;

            if (prompt != null) { prompt.SetActive(false); }
            spaceMiniGame.StartMiniGame();
            return;
        }
        else if (itemType == ItemType.Leaf && arrowMiniGame != null)
        {
            if (isMiniGameStarted) { return; }
            isMiniGameStarted = true;

            if (prompt != null) { prompt.SetActive(false); }
            arrowMiniGame.StartMiniGame();
            return;
        }
    }
}