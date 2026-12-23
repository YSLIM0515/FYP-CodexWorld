using UnityEngine;
using UnityEngine.UI;

public class WelcomeScreen : MonoBehaviour
{
    public GameObject panelRoot;
    public InputField nameInput;
    public Button startButton;
    public ProfilePanel profilePanel;
    public MainMenuController mainMenu;
    public bool playOnFirstRun = true;

    void Awake()
    {
        if (nameInput) nameInput.onValueChanged.AddListener(_ => RefreshStartButton());

        if (playOnFirstRun && !GameProfile.HasProfile) Show();
        else Hide();
    }

    void RefreshStartButton()
    {
        if (startButton)
            startButton.interactable = nameInput && !string.IsNullOrWhiteSpace(nameInput.text);
    }

    public void Show()
    {
        GameProfile.Load();
        Root().SetActive(true);
        transform.SetAsLastSibling();
        if (nameInput)
        {
            nameInput.text = "";
            nameInput.Select();
            nameInput.ActivateInputField();
        }
        RefreshStartButton();
    }

    public void Confirm()
    {
        GameProfile.Name = nameInput ? nameInput.text : "";
        GameProfile.Save();
        if (profilePanel) profilePanel.RefreshCard();
        if (mainMenu) mainMenu.RefreshProfile();
        Hide();
    }

    void Hide() => Root().SetActive(false);

    GameObject Root() => panelRoot != null ? panelRoot : gameObject;
}
