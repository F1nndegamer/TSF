using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class UIButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public string hoverSfx = "ui_hover";
    public string clickSfx = "ui_click";
    private Selectable selectable;
    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (selectable.IsInteractable() && !string.IsNullOrEmpty(clickSfx))
            MusicManager.Sfx(clickSfx);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable.IsInteractable() && !string.IsNullOrEmpty(hoverSfx))
            MusicManager.Sfx(hoverSfx);
    }
}