using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;


[AutoStaticsCleanup]
public partial class PlotMapUI : MonoBehaviour
{
    public static PlotMapUI instance;

    public static bool IsOpen => instance.panel.activeSelf;

    public GameObject panel;
    public RectTransform gridContainer;
    public PlotCellUI cellPrefab;

    public TMP_Text countText;
    public TMP_Text statusText;
    public Transform rowsContainer;
    public RequirementRowUI rowPrefab;
    public Sprite goldIcon;

    public RectTransform costPanel;

    public Button buyButton;
    public Graphic buyButtonTint;
    public Color buyActiveColor = new Color(0.42f, 0.66f, 0.31f);
    public Color buyMutedColor = new Color(0.73f, 0.66f, 0.54f);

    public int visibleRings = 1;

    private readonly List<PlotCellUI> cells = new();
    private readonly List<RequirementRowUI> rows = new();

    public Vector2Int selected;
    private bool hasSelection;
    private Coroutine shakeRoutine;
    void Awake()
    {
        instance = this;
        buyButton.onClick.AddListener(OnBuyClicked);
        panel.SetActive(false);
    }
    private void Start()
    {
        PlotManager.instance.OnPlotChanged += OnPlotChanged;
        InputManager.instance.ToggleMap += Toggle;
    }
    private void OnDestroy()
    {
        InputManager.instance.ToggleMap -= Toggle;
    }
    private void PlaceCostPanel()
    {
        costPanel.gameObject.SetActive(hasSelection);
        if (!hasSelection)
            return;

        PlotManager Plot = PlotManager.instance;
        Tilemap tilemap = TileManager.instance.groundTilemap;
        Vector2Int origin = Plot.PlotToTileOrigin(selected);
        Vector3 bottomLeft = tilemap.CellToWorld(new Vector3Int(origin.x, origin.y, 0));
        Vector3 size = new Vector3(Plot.plotSize.x * tilemap.cellSize.x, Plot.plotSize.y * tilemap.cellSize.y, 0);

        Vector2 rightEdge = RectTransformUtility.WorldToScreenPoint(Camera.main, bottomLeft + new Vector3(size.x, size.y / 2f, 0f));
        Vector2 leftEdge = RectTransformUtility.WorldToScreenPoint(Camera.main, bottomLeft + new Vector3(0f, size.y / 2f, 0f));

        float scale = costPanel.lossyScale.x;
        float gap = 12 * scale;
        float widh = costPanel.rect.width * scale;
        float halfheight = costPanel.rect.height * scale / 2f;

        bool fitsRight = rightEdge.x + gap + widh <= Screen.width;
        costPanel.pivot = new Vector2(fitsRight ? 0f : 1f, 0.5f);
        Vector2 pos = fitsRight ? rightEdge + Vector2.right * gap : leftEdge - Vector2.right * gap;
        pos.y = Mathf.Clamp(pos.y, halfheight, Screen.height - halfheight);
        costPanel.position = pos;
    }
    private void OnPlotChanged()
    {
        if (!IsOpen) return;
        RefreshGrid();
        RefreshSide();
    }
    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }
    public void Open()
    {
        PlotManager.instance.RefreshFromTiles();
        hasSelection = false;
        panel.SetActive(true);
        RefreshGrid();
        RefreshSide();
    }
    public void Close()
    {
        panel.SetActive(false);
    }
    private void RefreshGrid()
    {
        foreach (PlotCellUI cell in cells)
        {
            cell.gameObject.SetActive(false);
            Destroy(cell.gameObject);
        }
        cells.Clear();

        PlotManager Plot = PlotManager.instance;
        Plot.GetOwnedBounds(out Vector2Int min, out Vector2Int max);
        Vector2Int ring = new(visibleRings, visibleRings);
        min = Vector2Int.Max(min - ring, Plot.minPlot);
        max = Vector2Int.Min(max + ring, Plot.maxPlot);

        int cols = max.x - min.x + 1;

        GridLayoutGroup layout = gridContainer.GetComponent<GridLayoutGroup>();
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = cols;

        Tilemap tilemap = TileManager.instance.groundTilemap;
        float unitsperWorld = 1f / gridContainer.lossyScale.x;
        layout.spacing = Vector2.zero;
        layout.cellSize = new Vector2(Plot.plotSize.x * tilemap.cellSize.x, Plot.plotSize.y * tilemap.cellSize.y) * unitsperWorld;
        Vector2Int topLeftTile = Plot.PlotToTileOrigin(new Vector2Int(min.x, max.y));
        gridContainer.position = tilemap.CellToWorld(new Vector3Int(topLeftTile.x, topLeftTile.y + Plot.plotSize.y, 0));

        string price = Plot.GetCurrentCost().gold + "G";
        for (int posy = max.y; posy >= min.y; posy--)
        {
            for (int posx = min.x; posx <= max.x; posx++)
            {
                Vector2Int plot = new(posx, posy);
                PlotCellUI cell = Instantiate(cellPrefab, gridContainer);
                cell.Setup(plot, Plot.GetState(plot), price, hasSelection && selected == plot, Select);
                cells.Add(cell);
            }
        }
    }
    private void RefreshSide()
    {
        PlotManager Plot = PlotManager.instance;

        countText.text = "Expansions " + Plot.ExpansionsBought + " / " + Plot.MaxExpansions;

        foreach (RequirementRowUI row in rows)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        rows.Clear();

        bool affordable = false;
        string status;

        if (!hasSelection)
        {
            status = "Select a plot on the map";
        }
        else
        {
            PlotState state = Plot.GetState(selected);
            if (state == PlotState.Owned)
            {
                status = "You already have this :)";
            }
            else if (state == PlotState.Locked)
            {
                status = "Locked";
            }
            else
            {
                status = "";
                affordable = true;
                foreach (Requirement requirement in Plot.GetRequirements())
                {
                    RequirementRowUI row = Instantiate(rowPrefab, rowsContainer);
                    row.Setup(requirement, requirement.isGold ? goldIcon : requirement.icon);
                    rows.Add(row);
                    if (!requirement.met) affordable = false;
                }
            }
        }
        statusText.text = status;
        buyButtonTint.color = affordable ? buyActiveColor : buyMutedColor;
        PlaceCostPanel();
    }
    private void Select(Vector2Int plot)
    {
        selected = plot;
        hasSelection = true;
        RefreshGrid();
        RefreshSide();
    }
    private void OnBuyClicked()
    {
        if (!hasSelection)
        {
            Fail(false);
            return;
        }
        PurchaseResult result = PlotManager.instance.TryPurchase(selected);
        if (result == PurchaseResult.Success)
        {
            Close();
            return;
        }
        Fail(result == PurchaseResult.NotEnoughResource);
    }
    private void Fail(bool flashMissing)
    {
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(Shake());
        if (flashMissing)
        {
            foreach (RequirementRowUI row in rows)
                row.Flash();
        }
    }
    public IEnumerator Shake()
    {
        RectTransform rectTransform = (RectTransform)buyButton.transform;
        Vector2 basePos = rectTransform.anchoredPosition;
        const float duration = 0.3f;
        float t = 0;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float fade = 1f - t / duration;
            rectTransform.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 80f) * 6f * fade, 0f);
            yield return null;
        }
        rectTransform.anchoredPosition = basePos;
    }
}