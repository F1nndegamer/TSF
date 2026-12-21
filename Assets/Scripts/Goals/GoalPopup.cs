using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class GoalPopup : MonoBehaviour
{
    public RectTransform popup;
    public CanvasGroup group;
    public Image icon;
    public TMP_Text titleText;

    public TMP_Text progressText;
    public TMP_Text rewardText;

    public Image fillbar;

    public float slideDistance = 160f;
    public float slideTime = 0.35f;
    public float barTime = 1.0f;
    public float holdTime = 2.5f;

    private readonly Queue<(GoalData goal, int tier)> queue = new();
    private bool running;
    private Vector2 shownPos;
    void Awake()
    {
        shownPos = popup.anchoredPosition;
        popup.gameObject.SetActive(false);
    }
    void Start()
    {
        GoalManager.instance.OnTierCompleted += EnQueue;
    }
    void OnDestroy()
    {
        GoalManager.instance.OnTierCompleted -= EnQueue;
    }
    private void EnQueue(GoalData goal, int tier)
    {
        queue.Enqueue((goal, tier));
        if (!running) StartCoroutine(Run());
    }
    private IEnumerator Run()
    {
        running = true;
        while (queue.Count > 0)
        {
            var (goal, index) = queue.Dequeue();
            GoalTier tier = goal.tiers[index];
            int from = index > 0 ? goal.tiers[index - 1].target : 0;

            popup.gameObject.SetActive(true);
            icon.sprite = goal.icon;
            icon.enabled = goal.icon != null;
            titleText.text = goal.title + " - " + tier.tierName;
            fillbar.fillAmount = 0f;
            progressText.text = from + " / " + tier.target;
            rewardText.text = "";
            yield return Animate(slideTime, t =>
            {
                float e = EaseOutBack(t);
                popup.anchoredPosition = shownPos + Vector2.up * slideDistance * (1f - e);
                popup.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);
                group.alpha = Mathf.Clamp01(t * 2f);
            });

            yield return Animate(barTime, t =>
            {
                float e = 1f - Mathf.Pow(1f - t, 3f);
                fillbar.fillAmount = e;
                progressText.text = Mathf.RoundToInt(Mathf.Lerp(from, tier.target, e)) + " / " + tier.target;
            });

            string reward = tier.goldReward > 0 ? "+" + tier.goldReward + "G" : "";
            if (!string.IsNullOrEmpty(tier.recipeHint))
                reward += (reward != "" ? "  " : "") + "New recipe hint!";
            rewardText.text = reward;

            yield return Animate(
                0.25f,
                t => popup.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * Mathf.PI))
            );

            yield return new WaitForSecondsRealtime(holdTime);

            yield return Animate(slideTime, t =>
            {
                popup.anchoredPosition = shownPos + Vector2.up * slideDistance * t;
                group.alpha = 1f - t;
            });
            popup.gameObject.SetActive(false);
            popup.anchoredPosition = shownPos;
        }
        running = false;
    }
    private static IEnumerator Animate(float duration, Action<float> step)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            step(Mathf.Clamp01(t / duration));
            yield return null;
        }
        step(1f);
    }
    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}