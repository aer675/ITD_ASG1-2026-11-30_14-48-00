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
    [Tooltip("Max of each ingredient allowed in the cup.")]
    public int maxPerIngredient = 3;
    [Tooltip("After a round ends, how long before a visible receipt can start a new round.")]
    public float scanCooldownSeconds = 2f;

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
    private float nextScanAllowedTime = 0f;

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
        if (Time.time < nextScanAllowedTime) return;

        if (uiManager != null && uiManager.IsScannerActive())
        {
            StartNewBrewSession();
        }
    }

    [ContextMenu("TEST: Simulate Receipt Scan")]
    public void StartNewBrewSession()
    {
        if (recipeManager == null || uiManager == null) return;

        ResetCup();
        currentTarget = recipeManager.GetRandomRecipe(collectedDrinkIds);
        uiManager.ShowRecipePanel(currentTarget.kopiNeeded, currentTarget.sugarNeeded, currentTarget.milkNeeded);
        Debug.Log($"[Brewing] Mystery target picked: {currentTarget.displayName}");
    }

    // ---------------- Adding ingredients ----------------
    // These return true if the ingredient was added, false if the cup is at its limit.

    public bool AddKopi()         { return TryAdd(ref currentKopi); }
    public bool AddSugar()        { return TryAdd(ref currentSugar); }
    public bool AddCondensedMilk(){ return TryAdd(ref currentMilk); }

    [ContextMenu("TEST: Add Kopi")]
    private void TestAddKopi() { AddKopi(); }

    [ContextMenu("TEST: Add Sugar")]
    private void TestAddSugar() { AddSugar(); }

    [ContextMenu("TEST: Add Condensed Milk")]
    private void TestAddCondensedMilk() { AddCondensedMilk(); }

    private bool TryAdd(ref int counter)
    {
        if (counter >= maxPerIngredient)
        {
            AudioManager.PlaySfx(SfxType.Error);
            return false;
        }

        counter++;
        RefreshCup();
        return true;
    }

    // ---------------- Cup helpers ----------------

    private void RefreshCup()
    {
        if (uiManager != null) uiManager.UpdateCupHUD(currentKopi, currentSugar, currentMilk);
        if (CupVisual.Instance != null) CupVisual.Instance.UpdateVisual(currentKopi, currentSugar, currentMilk);
    }

    // Silent reset used internally.
    private void ResetCup()
    {
        currentKopi = 0;
        currentSugar = 0;
        currentMilk = 0;
        RefreshCup();
    }

    // Hook to BrewingHUD -> ClearButton
    public void ClearCup()
    {
        bool hadContent = currentKopi + currentSugar + currentMilk > 0;
        ResetCup();
        if (hadContent) AudioManager.PlaySfx(SfxType.Clear);
    }

    // ---------------- Brewing ----------------

    // Hook to BrewingHUD -> BrewButton
    [ContextMenu("TEST: Check Brew")]
    public void CheckBrew()
    {
        if (currentTarget == null || recipeManager == null || uiManager == null) return;

        // Brewing an empty cup is just a mis-tap, not a failed attempt.
        if (currentKopi + currentSugar + currentMilk == 0)
        {
            AudioManager.PlaySfx(SfxType.Error);
            return;
        }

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

            AudioManager.PlaySfx(SfxType.Success);
            AudioManager.Haptic();
            if (CupVisual.Instance != null) CupVisual.Instance.PlaySuccess();

            OnDrinkBrewed?.Invoke(currentTarget.drinkId);
            uiManager.ShowSuccessPanel(currentTarget.displayName, collectedDrinkIds.Count, recipeManager.allRecipes.Count, currentTarget.drinkId);
        }
        else
        {
            ResetCup();
            AudioManager.PlaySfx(SfxType.Fail);
            AudioManager.Haptic();
            if (CupVisual.Instance != null) CupVisual.Instance.PlayFail();

            uiManager.ShowFailedPanel();
        }
    }

    // Hook to FailedPanel -> Button
    public void RetryCurrentRecipe()
    {
        ResetCup();
        if (uiManager != null) uiManager.ShowBrewingHUD();
    }

    // Hook to SuccessPanel -> Button
    public void OnSuccessContinue()
    {
        if (uiManager == null) return;

        ResetCup();
        nextScanAllowedTime = Time.time + scanCooldownSeconds;

        if (collectedDrinkIds.Count >= drinksRequiredForVoucher && !voucherUnlockedShown)
        {
            voucherUnlockedShown = true;
            AudioManager.PlaySfx(SfxType.Voucher);
            AudioManager.Haptic();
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
