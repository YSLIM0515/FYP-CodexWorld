using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameModeScreen : MonoBehaviour
{
    public GameObject panelRoot;
    public Button beginnerButton;
    public Button challengeButton;
    public Image challengeFrame;
    public Sprite challengeLockedFrame;     // grey achievements frame
    public Sprite challengeUnlockedFrame;   // gold achievements frame
    public Image challengeIcon;
    public GameObject challengePadlock;    
    public Text challengeHint;
    public Button backButton;

    const string GameScene = "CodexWorld";

    static readonly Color LockedIcon = new Color(0.44f, 0.47f, 0.53f, 1f);

    void Awake() => Hide();

    public static bool ChallengeUnlocked
    {
        get
        {
            for (int i = 0; i < ProgressManager.LevelCount; i++)
                if (!ProgressManager.IsCompleted(i)) return false;
            return true;
        }
    }

    public void Open()
    {
        Refresh();
        Root().SetActive(true);
        transform.SetAsLastSibling();
    }

    public void Close() => Hide();

    public void PlayBeginner()
    {
        PlayerPrefs.SetInt("cw_mode", 0);
        PlayerPrefs.Save();
        ScreenFader.LoadScene(GameScene);
    }

    public void PlayChallenge()
    {
        if (!ChallengeUnlocked) return;
        PlayerPrefs.SetInt("cw_mode", 1);
        PlayerPrefs.Save();
        ScreenFader.LoadScene(GameScene);
    }

    public void Refresh()
    {
        bool unlocked = ChallengeUnlocked;
        if (challengeButton) challengeButton.interactable = unlocked;
        if (challengeFrame && challengeLockedFrame && challengeUnlockedFrame)
            challengeFrame.sprite = unlocked ? challengeUnlockedFrame : challengeLockedFrame;
        if (challengeIcon) challengeIcon.color = unlocked ? Color.white : LockedIcon;
        if (challengePadlock) challengePadlock.SetActive(!unlocked);
        if (challengeHint) challengeHint.text = unlocked
            ? "Harder puzzles - tighter command limits!"
            : "Complete Beginner Mode to unlock";
    }

    void Hide() => Root().SetActive(false);

    GameObject Root() => panelRoot != null ? panelRoot : gameObject;
}
