using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Connects the brewing game to Firebase without editing BrewingManager.
/// Put this on the same GameObject as BrewingManager (GameManager).
///  - When a drink is brewed correctly, it is saved to users/{uid}/collection.
///  - When the scene starts, the player's saved drinks are loaded back into the game.
/// Guests, or testing this scene directly (no AuthManager), are skipped quietly.
/// </summary>
[RequireComponent(typeof(BrewingManager))]
public class DatabaseSync : MonoBehaviour
{
    private BrewingManager brewing;

    private static bool IsSignedIn()
    {
        return AuthManager.Instance != null && AuthManager.Instance.IsSignedIn;
    }

    private void Awake()
    {
        brewing = GetComponent<BrewingManager>();
    }

    private void OnEnable()
    {
        brewing.OnDrinkBrewed += HandleDrinkBrewed;
    }

    private void OnDisable()
    {
        brewing.OnDrinkBrewed -= HandleDrinkBrewed;
    }

    private async void Start()
    {
        if (!IsSignedIn()) return;

        HashSet<string> saved = await DatabaseManager.LoadCollectionAsync();
        if (this == null || saved == null) return; // destroyed, or the load failed

        // Keep anything brewed while the load was running.
        var merged = new HashSet<string>(saved);
        foreach (string id in brewing.collectedDrinkIds) merged.Add(id);

        brewing.LoadSavedCollection(new List<string>(merged));
        Debug.Log("[DatabaseSync] Loaded " + saved.Count + " saved drink(s) from Firebase.");
    }

    private async void HandleDrinkBrewed(string drinkId)
    {
        if (!IsSignedIn()) return;

        DbResultInfo result = await DatabaseManager.SaveCollectedAsync(drinkId);
        Debug.Log("[DatabaseSync] Save '" + drinkId + "': " + result.Message);
    }
}
