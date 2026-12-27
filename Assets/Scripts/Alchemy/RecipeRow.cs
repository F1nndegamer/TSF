using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using Unity.Mathematics;
public class RecipeRow : MonoBehaviour
{
    public Button btn;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI recipeText;
    public Image image;
    public Button maxButton;
    public Button minButton;
    public Button plusButton;
    public TMP_InputField input;
    public int amount = 1;
    private Recipe currentRecipe;
    public void ReMakeDescription(Recipe recipe)
    {
        currentRecipe = recipe;
        string costStr = recipe.craftCropCostA * amount + "/" + Inventory.instance.TryGetPlant(recipe.IngredientA) + " " + (recipe.IngredientA ? recipe.IngredientA.plantName : "None") + " + " +
                           recipe.craftCostCostB * amount + "/" + Inventory.instance.TryGetPlant(recipe.IngredientB) + " " + (recipe.IngredientB ? recipe.IngredientB.plantName : "None");
        recipeText.text = costStr;
        input.SetTextWithoutNotify(amount.ToString());
    }
    public void Start()
    {
        maxButton.onClick.AddListener(MaxValue);
        minButton.onClick.AddListener(MinValue);
        input.onValueChanged.AddListener(SetValue);
        plusButton.onClick.AddListener(AddValue);
        input.onEndEdit.AddListener(_ => SetAmount(amount));
    }
    public void SetValue(string value)
    {
        string numbers = new string(value.Where(char.IsDigit).ToArray());
        if (numbers.Length == 0)
        {
            amount = 1;
            ReMakeDescription(currentRecipe);
            return;
        }
        if (!int.TryParse(numbers, out int val))
        {
            val = 1;
        }
        SetAmount(val);
    }
    public void MinValue()
    {
        SetAmount(amount - 1);
    }
    public void AddValue()
    {
        SetAmount(amount + 1);
    }
    public void MaxValue()
    {
        SetAmount(GetMax());
    }
    private void SetAmount(int value)
    {
        int maxAllowed = Mathf.Max(1, GetMax());
        amount = Mathf.Clamp(value, 1, maxAllowed);
        input.SetTextWithoutNotify(amount.ToString());
        ReMakeDescription(currentRecipe);
    }
    private int GetMax()
    {
        if (currentRecipe == null) return 1;
        int max = int.MaxValue;
        if (currentRecipe.IngredientA != null && currentRecipe.craftCropCostA > 0)
            max = Mathf.Min(max, Inventory.instance.TryGetPlant(currentRecipe.IngredientA) / currentRecipe.craftCropCostA);
        if (currentRecipe.IngredientB != null && currentRecipe.craftCostCostB > 0)
            max = Mathf.Min(max, Inventory.instance.TryGetPlant(currentRecipe.IngredientB) / currentRecipe.craftCostCostB);
        return max == int.MaxValue ? 1 : max;
    }
}