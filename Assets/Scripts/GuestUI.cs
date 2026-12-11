using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Put this on the Choice panel (or any always-active object) and drag the
/// "Continue As Guest" button into the slot. Guests have no Firebase account,
/// so nothing is saved to the database for them.
/// </summary>
public class GuestUI : MonoBehaviour
{
    [SerializeField] private Button guestButton;

    [Tooltip("Must be added to File > Build Profiles > Scene List")]
    [SerializeField] private string nextSceneName = "ARGameScene_Testing";

    private bool isLoading;

    private void Start()
    {
        if (guestButton == null)
        {
            Debug.LogError("[GuestUI] The 'Guest Button' slot is empty. Drag the button into it in the Inspector.", this);
            return;
        }
        guestButton.onClick.AddListener(OnGuestClicked);
    }

    private void OnGuestClicked()
    {
        if (isLoading) return; // ignore double taps
        isLoading = true;

        // Make sure a previously signed-in account doesn't carry over into guest play.
        if (AuthManager.Instance != null)
            AuthManager.Instance.SignOut();

        Debug.Log("[GuestUI] Continuing as guest.");
        SceneManager.LoadScene(nextSceneName);
    }
}