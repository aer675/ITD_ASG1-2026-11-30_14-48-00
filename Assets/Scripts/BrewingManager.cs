using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ImageRecipeLink
{
    [Tooltip("Exact name of the image in the Reference Image Library, e.g. kopi_c")]
    public string imageName;
    [Tooltip("Must match a drinkId in RecipeManager: kopi_o, kopi_c or kopi")]
    public string drinkId;
}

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

    [Header("Image -> Recipe (one entry per image target)")]
    public List<ImageRecipeLink> imageRecipes = new List<ImageRecipeLink>();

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
    private string lastScannedImage;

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
        OnReceiptScanned(null);
    }

    // Called by ImageTracker with the name of the image that was seen (kopi_o, kopi_c, kopi).
    public void OnReceiptScanned(string imageName)
    {
        if (Time.time < nextScanAllowedTime) return;
        if (uiManager == null || !uiManager.IsScannerActive()) return;

        // Each image shows its own recipe. If that drink is already collected, ignore the image
        // so the player has to find the next one (this also leaves time to tap Collection).
        ImageRecipeLink link = FindLink(imageName);
        if (link != null && collectedDrinkIds.Contains(link.drinkId)) return;

        lastScannedImage = imageName;
        StartNewBrewSession();
    }

    private ImageRecipeLink FindLink(string imageName)
    {
        if (string.IsNullOrEmpty(imageName)) return null;

        foreach (ImageRecipeLink l in imageRecipes)
        {
            if (l != null && string.Equals(l.imageName, imageName, StringComparison.OrdinalIgnoreCase)) return l;
        }
        return null;
    }

    // Editor shortcuts: right-click the BrewingManager header to test each image without scanning.
    [ContextMenu("TEST: Scan image kopi_o")]
    private void TestScanKopiO() { OnReceiptScanned("kopi_o"); }

    [ContextMenu("TEST: Scan image kopi_c")]
    private void TestScanKopiC() { OnReceiptScanned("kopi_c"); }

    [ContextMenu("TEST: Scan image kopi")]
    private void TestScanKopi() { OnReceiptScanned("kopi"); }

    [ContextMenu("TEST: Simulate Receipt Scan")]
    public void StartNewBrewSession()
    {
        if (recipeManager == null || uiManager == null) return;

        ResetCup();
        ImageRecipeLink link = FindLink(lastScannedImage);
        KopiRecipe fromImage = link != null ? recipeManager.allRecipes.Find(r => r.drinkId == link.drinkId) : null;
        currentTarget = fromImage != null ? fromImage : recipeManager.GetRandomRecipe(collectedDrinkIds);
        lastScannedImage = null; // the TEST: Simulate Receipt Scan menu item falls back to a random recipe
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
