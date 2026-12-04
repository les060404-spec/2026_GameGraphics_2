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

    private Inventory playerInventory;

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

    public void Collect()
    {
        if (playerInventory == null)
        {
            playerInventory = FindFirstObjectByType<Inventory>();
        }

        if (playerInventory != null)
        {
            if (itemType == ItemType.Key)
            {
                playerInventory.AddKey();
            }
            else if (itemType == ItemType.Leaf)
            {
                playerInventory.AddLeaf();
            }
            else if (itemType == ItemType.Stone)
            {
                playerInventory.AddStone();
            }
        }

        if (prompt != null)
        {
            prompt.SetActive(false);
        }
        if (dialogueBox != null && dialogueBox.nearItem == this)
        {
            dialogueBox.nearItem = null;
        }

        Destroy(gameObject);
    }
}