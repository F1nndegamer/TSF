using System.Xml.Serialization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialUI : MonoBehaviour
{
    public TextMeshProUGUI stepLabel;
    public TextMeshProUGUI bodyLabel;
    public TextMeshProUGUI hintLabel;
    public TextMeshProUGUI skipLabel;
    public TutorialHighlight highlight;

    private string lastStep;
    private string lastHint;
    private string lastBody;
    private string lastSkip;

    public void Show()
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }
    public void Hide()
    {
        highlight.Hide();
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }
    public void SetStep(string text)
    {
        SetText(stepLabel, text, ref lastStep);
    }
    public void SetBody(string text)
    {
        SetText(bodyLabel, text, ref lastBody);
    }
    public void SetHint(string text)
    {
        SetText(hintLabel, text, ref lastHint);
    }
    public void SetSkip(string text)
    {
        SetText(skipLabel, text, ref lastSkip);
    }
    public void ShowSkip(bool show)
    {
        if (skipLabel.gameObject.activeSelf != show)
            skipLabel.gameObject.SetActive(show);
    }
    public void ShowHighLight(RectTransform target)
    {
        highlight.ShowOver(target);
    }
    public static void SetText(TextMeshProUGUI label, string value, ref string cache)
    {
        if (value == cache)
            return;
        cache = value;
        label.text = value;
    }
}