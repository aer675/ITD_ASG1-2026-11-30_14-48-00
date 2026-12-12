using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Voucher popup and the end of the experience. Put this on the Voucher panel.
/// Call ClaimAndShow() when the player has collected every drink.
/// </summary>
public class VoucherUI : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button okButton;

    [SerializeField] private string voucherId = "voucher_free_kopi";

    [Tooltip("Scene to go back to when OK is pressed (your menu scene). Leave empty to just close the popup.")]
    [SerializeField] private string returnSceneName = "dda_firebase";

    private void Awake()
    {
        if (okButton != null) okButton.onClick.AddListener(OnOkClicked);
    }

    public async void ClaimAndShow()
    {
        gameObject.SetActive(true);
        messageText.text = "Claiming your voucher...";
        okButton.interactable = false;

        DbResultInfo result = await DatabaseManager.ClaimVoucherAsync(voucherId);
        if (this == null) return;

        messageText.text = result.Success ? "Voucher Collected!" : result.Message;
        okButton.interactable = true;
    }

    private void OnOkClicked()
    {
        if (!string.IsNullOrEmpty(returnSceneName))
            SceneManager.LoadScene(returnSceneName);
        else
            gameObject.SetActive(false);
    }

    // Right-click this component's header in Play mode to test. Delete before you submit.
    [ContextMenu("TEST - Claim voucher")]
    private void TestClaim()
    {
        ClaimAndShow();
    }
}
