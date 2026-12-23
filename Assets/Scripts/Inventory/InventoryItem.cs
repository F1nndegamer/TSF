using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.EventSystems;

[AutoStaticsCleanup]
public partial class InventoryItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image Sprite;
    public Image modifierIcon;
    public TextMeshProUGUI countText;
    void IPointerEnterHandler.OnPointerEnter(PointerEventData data)
    {
        Inventory.instance.UpdateHover(this, true);
    }
    void IPointerExitHandler.OnPointerExit(PointerEventData data)
    {
        Inventory.instance.UpdateHover(this, false);
    }
    public void SetModifierIcon(Sprite icon)
    {
        if(modifierIcon == null)
            return;
        modifierIcon.sprite = icon;
        modifierIcon.enabled = icon != null;
    }
}
