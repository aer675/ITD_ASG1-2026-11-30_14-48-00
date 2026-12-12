using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Collection screen. Put this on the Collection panel. Every time the panel is
/// shown it loads the recipes and the player's collected drinks from the database.
/// </summary>
public class CollectionUI : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_Text counterText;   // shows "1/3"
    [SerializeField] private TMP_Text messageText;   // loading / error / guest message

    [Header("Buttons")]
    [SerializeField] private Button backButton;

    [Header("Slots (one per drink)")]
    [SerializeField] private Image[] slotImages;
    [SerializeField] private TMP_Text[] slotLabels;  // optional, same order as slotImages

    [Header("Colors")]
    [SerializeField] private Color collectedColor = new Color(0.4f, 0.25f, 0.15f);
    [SerializeField] private Color emptyColor = new Color(0.85f, 0.85f, 0.85f);

    private void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(() => gameObject.SetActive(false));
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
