using System.Collections.Generic;
using System.Linq;

public static class HintPicker
{
    public static string Pick(List<Recipe> recipes, IReadOnlyList<string> given)
    {
        foreach (Recipe r in recipes)
        {
            if (!CanMake(r)) continue;
            PlantData result = r.basePlantvarient != null ? r.basePlantvarient : r.resultingSpecies;
            if (result == null || Journal.instance.isDiscovered(result)) continue;
            string hint = Next(given, (result.journalHint + " Try experimenting with " + r.IngredientA.plantName + ".").Trim(),
            "Combine " + r.IngredientA.plantName + " with " + r.IngredientB.plantName + " to find something new.");
            if (hint != null) return hint;
        }
        return null;
    }
    private static bool CanMake(Recipe r)
    {
        return r != null && r.IngredientA != null && r.IngredientB != null
            && Journal.instance.isDiscovered(r.IngredientA) && Journal.instance.isDiscovered(r.IngredientB);
    }
    private static string Next(IReadOnlyList<string> given, string vague, string exact)
    {
        if (!given.Contains(vague)) return vague;
        if (!given.Contains(exact)) return exact;
        return null;
    }
}