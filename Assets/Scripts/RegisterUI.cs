using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// register panel blalalal, make sure you call the authmanager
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

    private void Start()
    {
        passwordInput.contentType = TMP_InputField.ContentType.Password;
        passwordInput.ForceLabelUpdate();

        registerButton.onClick.AddListener(OnRegisterClicked);
        goToSignInButton.onClick.AddListener(OnGoToSignIn);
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
            SceneManager.LoadScene(nextSceneName);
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
        feedbackText.text = message;
        feedbackText.color = color;
    }
}