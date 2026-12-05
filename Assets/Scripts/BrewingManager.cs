using System;
using System.Collections.Generic;
using UnityEngine;

public class BrewingManager : MonoBehaviour
{
    [Header("References")]
    public RecipeManager recipeManager;
    public UIManager uiManager;

    [Header("Settings")]
    public int drinksRequiredForVoucher = 3;

    [Header("Live Status (Read-Only)")]
    public KopiRecipe currentTarget;
    public int currentKopi;
    public int currentSugar;
    public int currentMilk;
    public List<string> collectedDrinkIds = new List<string>();

    // DDA Firebase hooks 
    public event Action<string> OnDrinkBrewed;
    public event Action OnVoucherUnlocked;

    private bool voucherUnlockedShown = false;

    void Start()
    {
        // Restore any drinks already brewed before switching scenes
        collectedDrinkIds = new List<string>(SceneBridge.sessionCollectedDrinks);
        voucherUnlockedShown = collectedDrinkIds.Count >= drinksRequiredForVoucher;

        if (recipeManager != null && uiManager != null)
        {
            uiManager.UpdateCollectionProgress(collectedDrinkIds.Count, recipeManager.allRecipes.Count);
        }
    }

    // Called automatically by ImageTracker when the Ya Kun receipt is scanned
    public void OnReceiptScanned()
    {
        if (uiManager != null && uiManager.IsScannerActive())
        {
            StartNewBrewSession();
        }
    }

    [ContextMenu("TEST: Simulate Receipt Scan")]
    public void StartNewBrewSession()
    {
        if (recipeManager == null || uiManager == null) return;

        ClearCup();
        currentTarget = recipeManager.GetRandomRecipe(collectedDrinkIds);
        uiManager.ShowRecipePanel(currentTarget.kopiNeeded, currentTarget.sugarNeeded, currentTarget.milkNeeded);
        Debug.Log($"[Brewing] Mystery target picked: {currentTarget.displayName}");
    }

    [ContextMenu("TEST: Add Kopi")]
    public void AddKopi()
    {
        currentKopi++;
        if (uiManager != null) uiManager.UpdateCupHUD(currentKopi, currentSugar, currentMilk);
    }

    [ContextMenu("TEST: Add Sugar")]
    public void AddSugar()
    {
        currentSugar++;
        if (uiManager != null) uiManager.UpdateCupHUD(currentKopi, currentSugar, currentMilk);
    }

    [ContextMenu("TEST: Add Condensed Milk")]
    public void AddCondensedMilk()
    {
        currentMilk++;
        if (uiManager != null) uiManager.UpdateCupHUD(currentKopi, currentSugar, currentMilk);
    }

    // Hook to BrewingHUD -> ClearButton
    public void ClearCup()
    {
        currentKopi = 0;
        currentSugar = 0;
        currentMilk = 0;
        if (uiManager != null)
        {
            uiManager.UpdateCupHUD(currentKopi, currentSugar, currentMilk);
        }
    }

    // Hook to BrewingHUD -> BrewButton
    [ContextMenu("TEST: Check Brew")]
    public void CheckBrew()
    {
        if (currentTarget == null || recipeManager == null || uiManager == null) return;

        bool isMatch = currentKopi == currentTarget.kopiNeeded &&
                       currentSugar == currentTarget.sugarNeeded &&
                       currentMilk == currentTarget.milkNeeded;

        if (isMatch)
        {
            if (!collectedDrinkIds.Contains(currentTarget.drinkId))
            {
                collectedDrinkIds.Add(currentTarget.drinkId);
                SceneBridge.sessionCollectedDrinks = new List<string>(collectedDrinkIds);
            }

            OnDrinkBrewed?.Invoke(currentTarget.drinkId);
            uiManager.ShowSuccessPanel(currentTarget.displayName, collectedDrinkIds.Count, recipeManager.allRecipes.Count);
        }
        else
        {
            ClearCup();
            uiManager.ShowFailedPanel();
        }
    }

    // Hook to FailedPanel -> Button
    public void RetryCurrentRecipe()
    {
        ClearCup();
        if (uiManager != null) uiManager.ShowBrewingHUD();
    }

    // Hook to SuccessPanel -> Button
    public void OnSuccessContinue()
    {
        if (uiManager == null) return;

        if (collectedDrinkIds.Count >= drinksRequiredForVoucher && !voucherUnlockedShown)
        {
            voucherUnlockedShown = true;
            OnVoucherUnlocked?.Invoke();
            uiManager.ShowVoucherPanel();
        }
        else
        {
            uiManager.ShowScannerHUD();
        }
    }

    // Lets DDA load existing Firebase drinks after login
    public void LoadSavedCollection(List<string> savedIds)
    {
        collectedDrinkIds = new List<string>(savedIds);
        SceneBridge.sessionCollectedDrinks = new List<string>(collectedDrinkIds);
        voucherUnlockedShown = collectedDrinkIds.Count >= drinksRequiredForVoucher;

        if (recipeManager != null && uiManager != null)
        {
            uiManager.UpdateCollectionProgress(collectedDrinkIds.Count, recipeManager.allRecipes.Count);
        }
    }
}