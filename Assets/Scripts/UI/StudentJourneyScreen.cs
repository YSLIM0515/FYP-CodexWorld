using UnityEngine;
using UnityEngine.UI;

public class StudentJourneyScreen : MonoBehaviour
{
    public GameObject panelRoot;
    public Text playerLabel;
    public Text totalXPLabel;
    public Image[] ringFills;          
    public Text[] masteryLabels;       
    public Text[] completedLabels;   
    public Text[] starLabels;       
    public Text[] xpLabels;        
    public Button backButton;

    const int LevelsPerRegion = 3;

    void Awake() => Hide();


    public void Open()
    {
        Refresh();
        Root().SetActive(true);
        transform.SetAsLastSibling();
    }


    public void Close() => Hide();

    public void Refresh()
    {
        GameProfile.Load();
        if (playerLabel) playerLabel.text = "Player: " + GameProfile.Name;
        if (totalXPLabel) totalXPLabel.text = ProgressManager.TotalXP + " / " +
            ProgressManager.LevelCount * (ProgressManager.BaseXP + ProgressManager.BonusXP) + " XP";

        int regions = ringFills != null ? ringFills.Length : 0;
        for (int r = 0; r < regions; r++)
        {
            int done = 0, bonus = 0, threeStar = 0, starSum = 0;
            for (int l = r * LevelsPerRegion; l < (r + 1) * LevelsPerRegion; l++)
            {
                if (ProgressManager.IsCompleted(l)) done++;
                if (ProgressManager.HasBonus(l)) bonus++;
                int s = ProgressManager.Stars(l);
                starSum += s;
                if (s >= 3) threeStar++;
            }

            float mastery = starSum / (3f * LevelsPerRegion);
            int xp = done * ProgressManager.BaseXP + bonus * ProgressManager.BonusXP;

            if (ringFills[r]) ringFills[r].fillAmount = mastery;
            Set(masteryLabels, r, Mathf.RoundToInt(mastery * 100f) + "%");
            Set(completedLabels, r, done + " / " + LevelsPerRegion);
            Set(starLabels, r, threeStar + " / " + LevelsPerRegion);
            Set(xpLabels, r, xp + " XP");
        }
    }

    static void Set(Text[] arr, int i, string value)
    {
        if (arr != null && i < arr.Length && arr[i]) arr[i].text = value;
    }

    void Hide() => Root().SetActive(false);

    GameObject Root() => panelRoot != null ? panelRoot : gameObject;
}
