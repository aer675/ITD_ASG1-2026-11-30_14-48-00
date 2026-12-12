using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Every time the panel is
/// shown it loads the recipes and the player's collected drinks from the database.
/// </summary>
public class CollectionUI : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_Text counterText;   // shows "1/3"
    [SerializeField] private TMP_Text messageText;   // loading / error / guest message

    [Header("Buttons")]
    [Tooltip("Optional. Just closes this panel.")]
    [SerializeField] private Button backButton;
    [Tooltip("Optional. Loads the start/menu scene.")]
    [SerializeField] private Button backToStartButton;
    [Tooltip("Must be in File > Build Profiles > Scene List")]
    [SerializeField] private string startSceneName = "dda_firebase";

    [Header("Slots (one per drink)")]
    [SerializeField] private Image[] slotImages;
    [SerializeField] private TMP_Text[] slotLabels;  // optional, same order as slotImages

    [Header("Colors")]
    [SerializeField] private Color collectedColor = new Color(0.4f, 0.25f, 0.15f);
    [SerializeField] private Color emptyColor = new Color(0.85f, 0.85f, 0.85f);

    private void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(ClosePanel);

        if (backToStartButton != null)
            backToStartButton.onClick.AddListener(() => SceneManager.LoadScene(startSceneName));
    }

    // i put public so i can call it from the back button in the inspector, but you can also call it from other scripts if you want to close this panel.
    // Right-click this component's header in Play mode and choose the TEST entry to run it by hand. great hack for troubleshootinh
    [ContextMenu("TEST - Close panel")]
    public void ClosePanel()
    {
        Debug.Log("[CollectionUI] Back pressed, closing '" + gameObject.name + "'.");
        gameObject.SetActive(false);
    }

    private async void OnEnable()
    {
        await Refresh();
    }

    private async Task Refresh()
    {
        SetMessage("Loading your collection...");

        List<RecipeData> recipes = await DatabaseManager.LoadRecipesAsync();
        if (this == null) return; // panel was destroyed while loading

        if (recipes == null)
        {
            SetMessage("Couldn't load the drinks. Check your connection.");
            return;
        }

        HashSet<string> collected = await DatabaseManager.LoadCollectionAsync();
        if (this == null) return;

        bool isGuest = AuthManager.Instance == null || !AuthManager.Instance.IsSignedIn;
        if (collected == null)
        {
            collected = new HashSet<string>();
            SetMessage("Couldn't load your saved drinks.");
        }
        else
        {
            SetMessage(isGuest ? "Sign in to save your collection." : "");
        }

        int count = 0;
        for (int i = 0; i < slotImages.Length; i++)
        {
            bool hasRecipe = i < recipes.Count;
            slotImages[i].gameObject.SetActive(hasRecipe);
            if (!hasRecipe) continue;

            bool got = collected.Contains(recipes[i].id);
            if (got) count++;

            slotImages[i].color = got ? collectedColor : emptyColor;
            if (slotLabels != null && i < slotLabels.Length && slotLabels[i] != null)
                slotLabels[i].text = got ? recipes[i].name : "?";
        }

        if (counterText != null) counterText.text = count + "/" + recipes.Count;

        // Clear end of the experience: every drink collected.
        if (!isGuest && recipes.Count > 0 && count == recipes.Count)
            SetMessage("You've collected every drink! Well done!");
    }

    private void SetMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }

    // Right-click this component's header in Play mode to test without the AR scene.
    // Delete these two test methods before you submit.
    [ContextMenu("TEST - Save Kopi as collected")]
    private async void TestSaveKopi()
    {
        DbResultInfo result = await DatabaseManager.SaveCollectedAsync("kopi");
        Debug.Log("[Test] " + result.Message);
        await Refresh();
    }

    [ContextMenu("TEST - Refresh")]
    private async void TestRefresh()
    {
        await Refresh();
    }
}