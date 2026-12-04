using UnityEngine;

public class Door : MonoBehaviour
{
    public Transform target;
    public GameObject prompt;
    public DialogueBox dialogueBox;
    public int needKeys = 0;
    public bool requireLeaf = false;
    public bool requireStone = false;
    public Talk lockedTalk;
    private Transform player;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            player = other.transform;
            if (prompt != null)
            {
                prompt.SetActive(true);
            }
            if (dialogueBox != null)
            {
                dialogueBox.nearDoor = this;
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
            if (dialogueBox != null && dialogueBox.nearDoor == this)
            {
                dialogueBox.nearDoor = null;
            }
        }
    }

    public void Use()
    {
        if (player == null) { return; }

        Inventory inventory = player.GetComponent<Inventory>();
        if (inventory == null) { return; }

        bool hasEnoughKeys = inventory.keys >= needKeys;
        bool hasRequiredLeaf = !requireLeaf || inventory.hasLeaf;
        bool hasRequiredStone = !requireStone || inventory.hasStone;

        if (hasEnoughKeys && hasRequiredLeaf && hasRequiredStone)
        {
            if (target != null)
            {
                player.position = target.position;
            }
        }
        else if (lockedTalk != null)
        {
            lockedTalk.Say();
        }
    }
}