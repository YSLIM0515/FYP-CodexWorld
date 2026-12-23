using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public GameObject panelRoot;
    public GameController controller;
    public SettingsPanel settingsPanel;
    public Button resumeButton;
    public Button restartButton;
    public Button settingsButton;
    public Button returnButton;

    public bool IsOpen => Root().activeSelf;

    void Awake()
    {
        Time.timeScale = 1f;
        Hide();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (settingsPanel != null && settingsPanel.panelRoot != null && settingsPanel.panelRoot.activeSelf)
        {
            settingsPanel.Close();
            return;
        }
        if (IsOpen) Resume();
        else Open();
    }


    public void Open()
    {
        Time.timeScale = 0f;
        Root().SetActive(true);
        transform.SetAsLastSibling();
    }

    public void Resume()
    {
        Time.timeScale = 1f;
        Hide();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        Hide();
        if (controller != null) controller.RestartLevel();
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.Open(); 
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        if (controller != null) controller.ReturnToMenu();
    }

    void Hide() => Root().SetActive(false);

    GameObject Root() => panelRoot != null ? panelRoot : gameObject;
}
