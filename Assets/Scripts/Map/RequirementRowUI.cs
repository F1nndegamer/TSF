using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class RequirementRowUI : MonoBehaviour
{
    public TMP_Text label;
    public TMP_Text amount;
    public Image icon;

    public Color metColor = new Color(0.18f, 0.48f, 0.12f);
    public Color unmetColor = new Color(0.78f, 0.15f, 0.12f);
    public Color flashColor = new Color(1f, 0.23f, 0.19f);

    public bool met {get; private set;}

    private Coroutine flashRoutine;

    public void Setup(Requirement requirement, Sprite iconSprite)
    {
        met = requirement.met;
        string numbers = requirement.have + " / " + requirement.need;

        if(amount != null)
        {
            if(label != null) label.text = requirement.label;
            amount.text = numbers;
        }
        else if(label != null)
        {
            label.text = requirement.label + numbers;
        }
        icon.sprite = iconSprite;
        icon.enabled = iconSprite != null;

        ApplyColor(met ? metColor : unmetColor);
    }
    public void Flash()
    {
        if(met) return;
        if(flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }
    private IEnumerator FlashRoutine()
    {
        const float duration = 0.5f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            ApplyColor(Color.Lerp(flashColor, unmetColor, t / duration));
            yield return null;
        }
        ApplyColor(unmetColor);
    }
    private void ApplyColor(Color color)
    {
        label.color = color;
        amount.color = color;
    }
}