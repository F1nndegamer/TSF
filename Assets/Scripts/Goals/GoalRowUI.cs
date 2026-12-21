using UnityEngine.UI;
using UnityEngine;
using TMPro;
using UnityEditor.ShaderGraph;

public class GoalRowUI : MonoBehaviour
{
    public Image icon;
    public TMP_Text title;
    public TMP_Text description;
    public TMP_Text tierText;
    public TMP_Text progressText;
    public TMP_Text rewardText;
    public Image fillBar;

    public GameObject completeBadge;
    public Color lockedColor = new Color(0.45f, 0.5f, 0.35f);
    public Color normalColor = new Color(0.23f, 0.13f, 0.06f);

    public void Setup(GoalData goal)
    {
        GoalManager goalManager = GoalManager.instance;
        bool reveald = goalManager.IsRevealed(goal);
        bool complete = goalManager.IsComplete(goal);
        if (!reveald)
        {
            title.text = "???";
            description.text = "Hidden achievement";
            tierText.text = "";
            progressText.text = "";
            rewardText.text = "";
            fillBar.fillAmount = 0f;
            icon.enabled = false;
            completeBadge.SetActive(false);
            title.color = lockedColor;
            return;
        }
        title.color = normalColor;
        title.text = goal.title;
        description.text = goal.description;
        icon.sprite = goal.icon;
        icon.enabled = goal.icon != null;
        completeBadge.SetActive(complete);

        GoalTier tier = goalManager.CurrentTier(goal);
        if (tier == null)
        {
            tierText.text = "Compelete";
            progressText.text = "";
            rewardText.text = "";
            fillBar.fillAmount = 1f;
            return;
        }
        tierText.text = tier.tierName + "  (" + goalManager.TiersDone(goal) + "/" + goal.tiers.Count + ")";
        progressText.text = goalManager.GetProgress(goal) + " / " + tier.target;
        rewardText.text = (tier.goldReward > 0 ? "+" + tier.goldReward + "G" : "") + (!string.IsNullOrEmpty(tier.recipeHint) ? "  + hint" : "");
        fillBar.fillAmount = goalManager.TierRatio(goal);
    }
}