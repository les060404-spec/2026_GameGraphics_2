using UnityEngine;
using TMPro;

public class Inventory : MonoBehaviour
{
    public int keys = 0;
    public TMP_Text keyText;

    public bool hasLeaf = false;
    public TMP_Text leafText;

    public bool hasStone = false;
    public TMP_Text stoneText;

    public void AddKey()
    {
        keys += 1;
        if (keyText != null)
        {
            keyText.text = "기억의 수정 획득";
        }
    }

    public void AddLeaf()
    {
        hasLeaf = true;

        if (leafText == null)
        {
            TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (TMP_Text t in texts)
            {
                if (t.gameObject.name == "leafText" || t.gameObject.name == "LeafText")
                {
                    leafText = t;
                    break;
                }
            }
        }

        if (leafText != null)
        {
            leafText.text = "생명의 잎 획득";
        }
        else
        {
            Debug.LogWarning("[Inventory] leafText를 찾지 못했습니다.");
        }
    }

    public void AddStone()
    {
        hasStone = true;
        if (stoneText != null)
        {
            stoneText.text = "고대의 문양석 획득";
        }
        else
        {
            Debug.LogWarning("[Inventory] stoneText 슬롯이 비어 있습니다.");
        }
    }
    public void GiveStone()
    {
        AddStone();
    }
}