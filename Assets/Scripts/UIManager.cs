using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[Serializable]
public class DrinkSprite
{
    public string drinkId;   // must match RecipeManager ids: kopi_o, kopi_c, kopi
    public Sprite sprite;
}

public class UIManager : MonoBehaviour
{
    [Header("ARGameScene Panels (Drag from Canvas)")]
    public GameObject scannerHUD;
    public GameObject recipePanel;
    public GameObject brewingHUD;
    public GameObject successPanel;
    public GameObject failedPanel;
    public GameObject voucherPanel;

    [Header("TextMeshPro Fields")]
    public TMP_Text recipeHintText;         // Inside RecipePanel
    public TMP_Text cupContentsText;        // Inside BrewingHUD (CupContentText)
    public TMP_Text successMessageText;     // Inside SuccessPanel (SuccessResult)
    public TMP_Text collectionProgressText; // Text (TMP) inside ScannerHUD -> Collection button

    [Header("Optional Visuals (null-safe)")]
    [Tooltip("Image (Type = Filled, Horizontal) at the top of BrewingHUD, matches the wireframe bar.")]
    public Image cupFillBar;
    [Tooltip("Total ingredient count at which the bar is full.")]
    public int cupFullAtTotal = 5;
    [Tooltip("Image inside SuccessPanel that shows the drink you brewed.")]
    public Image successDrinkImage;
    public DrinkSprite[] drinkSprites;

    void Start()
    {
        ShowScannerHUD();
    }

    public void HideAllPanels()
    {
        if (scannerHUD)   scannerHUD.SetActive(false);
        if (recipePanel)  recipePanel.SetActive(false);
        if (brewingHUD)   brewingHUD.SetActive(false);
        if (successPanel) successPanel.SetActive(false);
        if (failedPanel)  failedPanel.SetActive(false);
        if (voucherPanel) voucherPanel.SetActive(false);
    }

    public void ShowScannerHUD()   { HideAllPanels(); if (scannerHUD)   scannerHUD.SetActive(true); }
    public void ShowBrewingHUD()   { HideAllPanels(); if (brewingHUD)   brewingHUD.SetActive(true); }
    public void ShowVoucherPanel() { HideAllPanels(); if (voucherPanel) voucherPanel.SetActive(true); }

    // Hook to RecipePanel -> OK! button
    public void OnRecipeOk()
    {
        ShowBrewingHUD();
    }

    public bool IsScannerActive()
    {
        return scannerHUD != null && scannerHUD.activeSelf;
    }

    public bool IsBrewingActive()
    {
        return brewingHUD != null && brewingHUD.activeSelf;
    }

    public void ShowRecipePanel(int kopi, int sugar, int milk)
    {
        HideAllPanels();
        if (recipePanel) recipePanel.SetActive(true);

        if (recipeHintText != null)
        {
            recipeHintText.text = $"Mystery Order:\n" +
                                  $"• Kopi: {kopi}\n" +
                                  $"• Sugar: {sugar}\n" +
                                  $"• Condensed Milk: {milk}";
        }
    }

    public void UpdateCupHUD(int kopi, int sugar, int milk)
    {
        if (cupContentsText != null)
        {
            cupContentsText.text = $"Kopi: {kopi}  |  Sugar: {sugar}  |  Milk: {milk}";
        }

        if (cupFillBar != null)
        {
            cupFillBar.fillAmount = Mathf.Clamp01((kopi + sugar + milk) / (float)Mathf.Max(1, cupFullAtTotal));
        }
    }

    public void ShowSuccessPanel(string drinkName, int totalCollected, int totalRecipes, string drinkId = null)
    {
        HideAllPanels();
        if (successPanel) successPanel.SetActive(true);

        if (successMessageText != null)
        {
            successMessageText.text = $"Added {drinkName} to your collection!\n({totalCollected}/{totalRecipes} Collected)";
        }

        if (successDrinkImage != null && drinkSprites != null && !string.IsNullOrEmpty(drinkId))
        {
            foreach (DrinkSprite ds in drinkSprites)
            {
                if (ds != null && ds.drinkId == drinkId && ds.sprite != null)
                {
                    successDrinkImage.sprite = ds.sprite;
                    break;
                }
            }
        }

        UpdateCollectionProgress(totalCollected, totalRecipes);
    }

    public void ShowFailedPanel()
    {
        HideAllPanels();
        if (failedPanel) failedPanel.SetActive(true);
    }

    public void UpdateCollectionProgress(int totalCollected, int totalRecipes)
    {
        if (collectionProgressText != null)
        {
            collectionProgressText.text = $"Collection ({totalCollected}/{totalRecipes})";
        }
    }

    // --- Scene Switching (Hook to Collection & Voucher Return buttons) ---
    public void GoToCollection()
    {
        SceneManager.LoadScene(SceneBridge.CollectionSceneName);
    }

    // Hook to VoucherPanel -> OK. Ends the experience and clears the local session so the next login starts clean.
    public void GoToStartMenu()
    {
        SceneBridge.ResetSession();
        SceneManager.LoadScene(SceneBridge.LoginSceneName);
    }
}
