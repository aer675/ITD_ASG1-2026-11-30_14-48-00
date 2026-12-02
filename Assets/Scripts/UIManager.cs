using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
// Panels
public GameObject startPanel;
public GameObject authChoicePanel;
public GameObject loginPanel;
public GameObject scannerHUD;
public GameObject collectionPanel;
public GameObject recipePanel;
public GameObject brewingHUD;
public GameObject successPanel;
public GameObject failedPanel;
public GameObject voucherPanel;

// TMP
public TMP_Text recipeHintText;         // Inside RecipePanel
public TMP_Text cupContentsText;        // Inside BrewingHUD
public TMP_Text successMessageText;     // Inside SuccessPanel
public TMP_Text collectionProgressText; // Inside ScannerHUD or CollectionPanel

void Start()
{
    ShowStartPanel();
}

public void HideAllPanels()
{
    if (startPanel)      startPanel.SetActive(false);
    if (authChoicePanel) authChoicePanel.SetActive(false);
    if (loginPanel)      loginPanel.SetActive(false);
    if (scannerHUD)      scannerHUD.SetActive(false);
    if (collectionPanel) collectionPanel.SetActive(false);
    if (recipePanel)     recipePanel.SetActive(false);
    if (brewingHUD)      brewingHUD.SetActive(false);
    if (successPanel)    successPanel.SetActive(false);
    if (failedPanel)     failedPanel.SetActive(false);
    if (voucherPanel)    voucherPanel.SetActive(false);
}

// --- Button Navigation Methods ---
public void ShowStartPanel()      { HideAllPanels(); if (startPanel)      startPanel.SetActive(true); }
public void ShowAuthChoicePanel() { HideAllPanels(); if (authChoicePanel) authChoicePanel.SetActive(true); }
public void ShowLoginPanel()      { HideAllPanels(); if (loginPanel)      loginPanel.SetActive(true); }
public void ShowScannerHUD()      { HideAllPanels(); if (scannerHUD)      scannerHUD.SetActive(true); }
public void ShowCollectionPanel() { HideAllPanels(); if (collectionPanel) collectionPanel.SetActive(true); }
public void ShowBrewingHUD()      { HideAllPanels(); if (brewingHUD)      brewingHUD.SetActive(true); }
public void ShowVoucherPanel()    { HideAllPanels(); if (voucherPanel)    voucherPanel.SetActive(true); }

public bool IsScannerActive()
{
    return scannerHUD != null && scannerHUD.activeSelf;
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
}