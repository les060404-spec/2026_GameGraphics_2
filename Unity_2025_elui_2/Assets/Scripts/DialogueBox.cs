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

    private Talk current;
    private int index = 0;
    private bool choosing = false;
    private int selectedChoice = 1;
    private bool stoneRewardGiven = false;

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) { return; }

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
            else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
            {
                Choose(selectedChoice);
            }
        }
        else if (kb.eKey.wasPressedThisFrame)
        {
            if (isOpen) { Next(); }
            else if (nearItem != null) { nearItem.Collect(); }
            else if (nearTalk != null) { Open(nearTalk); }
            else if (nearDoor != null) { nearDoor.Use(); }
        }
    }

    public void Open(Talk talk)
    {
        current = talk;
        index = 0;
        isOpen = true;
        panel.SetActive(true);
        ShowLine();
    }

    void ShowLine()
    {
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
        if (index < current.lines.Length) { ShowLine(); }
        else { Close(); }
    }

    void ShowChoices()
    {
        choosing = true;
        selectedChoice = 1;

        bool hasChoice2 = current.HasChoice2();
        choiceText2.gameObject.SetActive(hasChoice2);

        RefreshChoiceCursor();
        choicePanel.SetActive(true);
    }

    void RefreshChoiceCursor()
    {
        string prefix1 = (selectedChoice == 1) ? "> " : "   ";
        choiceText1.text = prefix1 + current.choice1;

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
        if (number == 1) { chosen.onChoice1.Invoke(); }
        else { chosen.onChoice2.Invoke(); }
    }

    void Close()
    {
        Talk finishedTalk = current;

        choosing = false;
        isOpen = false;
        panel.SetActive(false);
        choicePanel.SetActive(false);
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
    }
}