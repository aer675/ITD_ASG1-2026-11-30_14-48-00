using UnityEngine;

public class PanelNavigator : MonoBehaviour
{
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private GameObject signInPanel;
    [SerializeField] private GameObject registerPanel;

    private void Start()
    {
        // Always begin on Home, whatever was ticked in the editor.
        ShowHome();
    }

    public void ShowHome()     { ShowOnly(homePanel); }
    public void ShowChoice()   { ShowOnly(choicePanel); }
    public void ShowSignIn()   { ShowOnly(signInPanel); }
    public void ShowRegister() { ShowOnly(registerPanel); }

    private void ShowOnly(GameObject target)
    {
        SetActiveSafe(homePanel, homePanel == target);
        SetActiveSafe(choicePanel, choicePanel == target);
        SetActiveSafe(signInPanel, signInPanel == target);
        SetActiveSafe(registerPanel, registerPanel == target);
    }

    // Avoids errors if a slot hasn't been assigned yet.
    private void SetActiveSafe(GameObject panel, bool active)
    {
        if (panel != null) panel.SetActive(active);
    }
}