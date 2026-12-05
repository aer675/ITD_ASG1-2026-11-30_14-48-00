using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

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
    }

    public void ShowSuccessPanel(string drinkName, int totalCollected, int totalRecipes)
    {
        HideAllPanels();
        if (successPanel) successPanel.SetActive(true);

        if (successMessageText != null)
        {
            successMessageText.text = $"Added {drinkName} to your collection!\n({totalCollected}/{totalRecipes} Collected)";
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

    public void GoToStartMenu()
    {
        SceneManager.LoadScene(SceneBridge.LoginSceneName);
    }
}