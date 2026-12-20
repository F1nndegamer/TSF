using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public class PlotCellUI : MonoBehaviour
{
    public Button button;

    public GameObject ownedVisual;
    public GameObject buyableVisual;
    public GameObject lockedVisual;

    public GameObject selectVisual;
    public TMP_Text priceLabel;

    public Vector2Int Plot { get; private set; }
    public void Setup(Vector2Int plot, PlotState state, string price, bool selected, Action<Vector2Int> onClick)
    {
        Plot = plot;

        Show(ownedVisual, state == PlotState.Owned);
        Show(buyableVisual, state == PlotState.Buyable);
        Show(lockedVisual, state == PlotState.Locked);
        Show(selectVisual, selected);

        priceLabel.gameObject.SetActive(state == PlotState.Buyable);
        priceLabel.text = price;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke(plot));
    }
    private static void Show(GameObject gameObject, bool on)
    {
        gameObject.SetActive(on);
    }
}