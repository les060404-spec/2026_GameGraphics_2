using UnityEngine;
using TMPro;
public class Inventory : MonoBehaviour
{
    public int keys = 0;
    public TMP_Text keyText;
    public void AddKey()
    {
        keys += 1;
        keyText.text = "기억의 수정 " + keys;
    }
}
