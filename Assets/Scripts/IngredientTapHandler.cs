using UnityEngine;

public class IngredientTapHandler : MonoBehaviour
{
    public enum IngredientType { Kopi, Sugar, CondensedMilk }
    public IngredientType ingredientType;

    // Hook this to XR Simple Interactable -> Select -> Select Entered
    public void OnTapped()
    {
        UIManager ui = FindFirstObjectByType<UIManager>();
        if (ui != null && !ui.IsBrewingActive()) return;

        BrewingManager manager = FindFirstObjectByType<BrewingManager>();
        if (manager == null) return;

        switch (ingredientType)
        {
            case IngredientType.Kopi:
                manager.AddKopi();
                break;
            case IngredientType.Sugar:
                manager.AddSugar();
                break;
            case IngredientType.CondensedMilk:
                manager.AddCondensedMilk();
                break;
        }
    }
}