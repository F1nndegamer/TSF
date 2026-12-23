using TMPro;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.UI;
public enum Function
{
    Hoe,
    Can,
    Seeds,
    Sythe,
    Untill,
    Sell,
    Buy,
    Plant,
    Nothing,
}

[AutoStaticsCleanup]
public partial class HotBarSlot : MonoBehaviour
{
    public Function function;
    public PlantData data;
    public Sprite sprite;
    public int index;
    public Image modImage;
    public TextMeshProUGUI count;
    void Start()
    {
        count = GetComponentInChildren<TextMeshProUGUI>();
        for (int i = 0; i < transform.parent.childCount; i++)
        {
            if (transform.parent.GetChild(i) == this.transform)
            {
                index = i;
                break;
            }
        }
    }

    public void ClearSlot()
    {
        function = Function.Nothing;
        data = null;
        sprite = null;
        count.text = "";
        count.enabled = false;
    }
}
