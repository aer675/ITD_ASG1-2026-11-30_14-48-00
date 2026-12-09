using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Register panel: email + password, matching the wireframe.
/// Validates input, calls AuthManager, shows feedback, then moves on.
/// </summary>
public class RegisterUI : MonoBehaviour
{
    [Header("Inputs")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;

    [Header("UI")]
    [SerializeField] private Button registerButton;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Panel switching (\"Have an account? Sign in here!\")")]
    [SerializeField] private Button goToSignInButton;
    [SerializeField] private GameObject registerPanel;
    [SerializeField] private GameObject signInPanel;

    [Header("Flow")]
    [Tooltip("Must be added to File > Build Settings > Scenes In Build")]
    [SerializeField] private string nextSceneName = "ARScan";

    [Header("Colors")]
    [SerializeField] private Color errorColor = new Color(0.85f, 0.2f, 0.2f);
    [SerializeField] private Color successColor = new Color(0.15f, 0.6f, 0.25f);
    [SerializeField] private Color infoColor = Color.gray;

    private bool isBusy;

    // Reports any empty Inspector slot by name. Click the console message
    // and Unity highlights the object that has the problem.
    private bool ValidateReferences()
    {
        bool ok = true;
        ok &= CheckSlot(emailInput, "Email Input");
        ok &= CheckSlot(passwordInput, "Password Input");
        ok &= CheckSlot(registerButton, "Register Button");
        ok &= CheckSlot(feedbackText, "Feedback Text");
        ok &= CheckSlot(goToSignInButton, "Go To Sign In Button");
        ok &= CheckSlot(registerPanel, "Register Panel");
        ok &= CheckSlot(signInPanel, "Sign In Panel");
        return ok;
    }

    private bool CheckSlot(UnityEngine.Object slot, string slotName)
    {
        if (slot != null) return true;
        Debug.LogError("[RegisterUI] The '" + slotName + "' slot is empty. Drag the object into it in the Inspector.", this);
        return false;
    }

    private void Start()
    {
        if (!ValidateReferences()) return;

        passwordInput.contentType = TMP_InputField.ContentType.Password;
        passwordInput.ForceLabelUpdate();

        registerButton.onClick.AddListener(OnRegisterClicked);
        goToSignInButton.onClick.AddListener(OnGoToSignIn);
        Debug.Log("[RegisterUI] Ready, button listeners attached.");
    }

    private void OnEnable()
    {
        // Clear old messages whenever this panel is shown again.
        if (feedbackText != null) ShowMessage("", infoColor);
    }

    private void OnGoToSignIn()
    {
        if (isBusy) return;
        registerPanel.SetActive(false);
        signInPanel.SetActive(true);
    }

    private async void OnRegisterClicked()
    {
        Debug.Log("[RegisterUI] Register button clicked.");
        if (isBusy) return;

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        // ---- Local validation ----
        if (string.IsNullOrEmpty(email))
        {
            ShowMessage("Please enter your email.", errorColor);
            return;
        }
        if (password.Length < 6)
        {
            ShowMessage("Password must be at least 6 characters.", errorColor);
            return;
        }

        if (AuthManager.Instance == null)
        {
            ShowMessage("Setup error: AuthManager is missing from the first scene.", errorColor);
            return;
        }

        SetBusy(true);
        ShowMessage("Creating your account...", infoColor);

        AuthResultInfo result = await AuthManager.Instance.RegisterAsync(email, password);

        ShowMessage(result.Message, result.Success ? successColor : errorColor);

        if (result.Success)
        {
            await Task.Delay(1500);

            // Leave nextSceneName empty while the AR scene isn't ready yet.
            if (!string.IsNullOrEmpty(nextSceneName))
                SceneManager.LoadScene(nextSceneName);
            else
                SetBusy(false);
        }
        else
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        isBusy = busy;
        registerButton.interactable = !busy;
    }

    private void ShowMessage(string message, Color color)
    {
        if (!string.IsNullOrEmpty(message)) Debug.Log("[RegisterUI] Message: " + message);
        feedbackText.text = message;
        feedbackText.color = color;
    }
}