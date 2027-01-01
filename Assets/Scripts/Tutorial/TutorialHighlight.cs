using UnityEngine.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityPipeline.Microsoft.CodeAnalysis.FlowAnalysis;
using UnityEngine.U2D;

public class TutorialHighlight : MonoBehaviour
{
    public Image[] edges;
    public Color color = new Color(1f, 0.85f, 0.2f, 1f);
    public float pulseSpeed = 6f;

    private RectTransform frame;
    private RectTransform canvasRect;
    public void ShowOver(RectTransform target)
    {
        if (target == null)
        {
            Hide();
            return;
        }
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
        if (frame == null)
        {
            frame = (RectTransform)transform;
            canvasRect = frame.parent as RectTransform;
        }
        PlaceOver(target);
    }
    public void Hide()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }
    private void Update()
    {
        float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        ApplyAlpha(pulse);
    }
    private void ApplyAlpha(float alpha)
    {
        if (edges == null)
            return;
        Color edgeColor = new Color(color.r, color.g, color.b, alpha);
        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i] != null)
                edges[i].color = edgeColor;
        }
    }
    private void PlaceOver(RectTransform target)
    {
        if (canvasRect == null)
            return;

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);

        Canvas targetCanvas = target.GetComponentInParent<Canvas>();
        Camera cam = targetCanvas.worldCamera;

        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local))
                continue;
            Vector2 point = local - canvasRect.rect.center;
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxY = Mathf.Max(maxY, point.y);
        }
        if (minX > maxX || minY > maxY)
            return;
        frame.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        frame.sizeDelta = new Vector2(Mathf.Max(4f, maxX - minX), Mathf.Max(4f, maxY - minY));
    }
}