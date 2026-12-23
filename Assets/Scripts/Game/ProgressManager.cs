//   cw_xp        (int)  total XP earned
//   cw_done_{i}  (0/1)  level i completed
//   cw_bonus_{i} (0/1)  level i completed at/below the optimal token count
//   cw_unlocked  (int)  highest unlocked level index

using UnityEngine;

public static class ProgressManager
{
    public static int BaseXP = 100;
    public static int BonusXP = 50;
    public static int LevelCount = 9;

    public static int TotalXP => PlayerPrefs.GetInt("cw_xp", 0);
    public static int HighestUnlocked => PlayerPrefs.GetInt("cw_unlocked", 0);
    public static bool IsCompleted(int level) => PlayerPrefs.GetInt($"cw_done_{level}", 0) == 1;
    public static bool HasBonus(int level) => PlayerPrefs.GetInt($"cw_bonus_{level}", 0) == 1;

    // Star rating per level (0-3)
    public static int Stars(int level)
    {
        int s = PlayerPrefs.GetInt($"cw_stars_{level}", 0);
        if (s == 0 && IsCompleted(level)) s = 1 + (HasBonus(level) ? 1 : 0);
        return s;
    }

    // Keeps the best rating ever earned for the level
    public static void SetStars(int level, int stars)
    {
        if (stars > PlayerPrefs.GetInt($"cw_stars_{level}", 0))
        {
            PlayerPrefs.SetInt($"cw_stars_{level}", stars);
            PlayerPrefs.Save();
        }
    }


    public static int AwardXP(int amount)
    {
        if (amount <= 0) return 0;
        PlayerPrefs.SetInt("cw_xp", TotalXP + amount);
        PlayerPrefs.Save();
        return amount;
    }

    // Awards XP for a completion and unlocks the next level.
    public static int CompleteLevel(int level, bool earnedBonus)
    {
        int gained = 0;

        if (!IsCompleted(level))
        {
            gained += BaseXP;
            PlayerPrefs.SetInt($"cw_done_{level}", 1);
        }
        if (earnedBonus && !HasBonus(level))
        {
            gained += BonusXP;
            PlayerPrefs.SetInt($"cw_bonus_{level}", 1);
        }
        if (gained > 0)
            PlayerPrefs.SetInt("cw_xp", TotalXP + gained);

        if (level + 1 < LevelCount && level + 1 > HighestUnlocked)
            PlayerPrefs.SetInt("cw_unlocked", level + 1);

        PlayerPrefs.Save();
        return gained;
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey("cw_xp");
        PlayerPrefs.DeleteKey("cw_xp_shown"); 
        PlayerPrefs.DeleteKey("cw_seen_level"); 
        PlayerPrefs.DeleteKey("cw_unlocked");
        PlayerPrefs.DeleteKey("cw_tutorial_done"); 
        PlayerPrefs.DeleteKey("cw_tut_loops");
        PlayerPrefs.DeleteKey("cw_tut_ifs");
        for (int i = 0; i < LevelCount; i++)
        {
            PlayerPrefs.DeleteKey($"cw_done_{i}");
            PlayerPrefs.DeleteKey($"cw_bonus_{i}");
            PlayerPrefs.DeleteKey($"cw_stars_{i}");
        }
        PlayerPrefs.DeleteKey("cw_codex_base");
        for (int i = 0; i < 8; i++)
            PlayerPrefs.DeleteKey($"cw_codex_seen_{i}");
        PlayerPrefs.Save();
    }
}
