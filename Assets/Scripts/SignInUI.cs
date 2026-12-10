using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sign In panel: email + password. Validates input, calls AuthManager,
/// shows feedback, then loads the next scene.
/// The "No Account? Register here!" link is wired with the PanelNavigator thingy 
/// in the button's OnClick, so it isn't handled here.
/// </summary>
public class SignInUI : MonoBehaviour
{
    [Header("Inputs")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;

    [Header("UI")]
    [SerializeField] private Button signInButton;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Flow")]
    [Tooltip("Must be added to File > Build Profiles > Scene List. Leave empty to stay on this screen.")]
    [SerializeField] private string nextSceneName = "ARGameScene_Testing";

    [Header("Colors")]
    [SerializeField] private Color errorColor = new Color(0.85f, 0.2f, 0.2f);
    [SerializeField] private Color successColor = new Color(0.15f, 0.6f, 0.25f);
    [SerializeField] private Color infoColor = new Color(0.3f, 0.3f, 0.3f);

    private bool isBusy;

    // Reports any empty Inspector slot by name. Click the console message
    // and Unity highlights the object that has the problem.
    private bool ValidateReferences()
    {
        bool ok = true;
        ok &= CheckSlot(emailInput, "Email Input");
        ok &= CheckSlot(passwordInput, "Password Input");
        ok &= CheckSlot(signInButton, "Sign In Button");
        ok &= CheckSlot(feedbackText, "Feedback Text");
        return ok;
    }

    private bool CheckSlot(UnityEngine.Object slot, string slotName)
    {
        if (slot != null) return true;
        Debug.LogError("[SignInUI] The '" + slotName + "' slot is empty. Drag the object into it in the Inspector.", this);
        return false;
    }

    private void Start()
    {
        if (!ValidateReferences()) return;

        passwordInput.contentType = TMP_InputField.ContentType.Password;
        passwordInput.ForceLabelUpdate();

        signInButton.onClick.AddListener(OnSignInClicked);
    }

    private void OnEnable()
    {
        // Clear old messages whenever this panel is shown again.
        if (feedbackText != null) ShowMessage("", infoColor);
    }

    private async void OnSignInClicked()
    {
        if (isBusy) return;

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        // ---- Local validation ----
        if (string.IsNullOrEmpty(email))
        {
            ShowMessage("Please enter your email.", errorColor);
            return;
        }
        if (string.IsNullOrEmpty(password))
        {
            ShowMessage("Please enter your password.", errorColor);
            return;
        }

        if (AuthManager.Instance == null)
        {
            ShowMessage("Setup error: AuthManager is missing from the first scene.", errorColor);
            return;
        }

        SetBusy(true);
        ShowMessage("Signing you in...", infoColor);

        AuthResultInfo result = await AuthManager.Instance.SignInAsync(email, password);

        ShowMessage(result.Message, result.Success ? successColor : errorColor);

        if (result.Success)
        {
            await Task.Delay(1000); // let the player read the message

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
        signInButton.interactable = !busy;
    }

    private void ShowMessage(string message, Color color)
    {
        feedbackText.text = message;
        feedbackText.color = color;
    }
}