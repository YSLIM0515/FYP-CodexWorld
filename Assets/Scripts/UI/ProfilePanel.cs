using UnityEngine;
using UnityEngine.UI;

public class ProfilePanel : MonoBehaviour
{
 
    public GameObject panelRoot;
    public InputField nameInput;
    public Button[] iconOptions;
    public Toggle[] badgeToggles;
    public Text[] badgeLabels;
    public Sprite[] badgeSprites;
    public Button saveButton;
    public Button backButton;
    public Text cardNameText;
    public Image cardAvatar;
    public Text cardAvatarGlyph;
    public Sprite[] avatarSprites;
    public Image[] cardBadgeSlots;
    public Text[] cardBadgeGlyphs;

    int _selectedIcon;

    void Awake()
    {
        GameProfile.Load();
        RefreshCard();
        Hide();
    }

    public void Open()
    {
        GameProfile.Load();
        Root().SetActive(true);
        if (nameInput) nameInput.text = GameProfile.Name;
        SelectIcon(GameProfile.Icon);
        for (int i = 0; i < badgeToggles.Length; i++)
        {
            if (!badgeToggles[i]) continue;
            bool unlocked = GameProfile.BadgeUnlocked(i);
            badgeToggles[i].interactable = unlocked;
            badgeToggles[i].isOn = unlocked && GameProfile.Badges.Contains(i);
            if (badgeLabels != null && i < badgeLabels.Length && badgeLabels[i])
            {
                badgeLabels[i].text = GameProfile.BadgeNames[i] + (unlocked ? "" : "   [LOCKED]");
                badgeLabels[i].color = unlocked ? GameProfile.BadgeColors[i] : new Color(0.62f, 0.66f, 0.72f);
            }
        }

        transform.SetAsLastSibling();
    }


    public void Close() => Hide();


    public void SelectIcon(int index)
    {
        _selectedIcon = Mathf.Clamp(index, 0, GameProfile.IconGlyphs.Length - 1);
        for (int i = 0; i < iconOptions.Length; i++)
        {
            if (!iconOptions[i]) continue;
            var outline = iconOptions[i].GetComponent<Outline>();
            if (outline) outline.enabled = i == _selectedIcon;
        }
    }

    public void Save()
    {
        if (nameInput) GameProfile.Name = nameInput.text;
        GameProfile.Icon = _selectedIcon;

        GameProfile.Badges.Clear();
        for (int i = 0; i < badgeToggles.Length && GameProfile.Badges.Count < GameProfile.MaxBadges; i++)
            if (badgeToggles[i] && badgeToggles[i].isOn && GameProfile.BadgeUnlocked(i))
                GameProfile.Badges.Add(i);

        GameProfile.Save();
        RefreshCard();
        Hide();
    }


    public void RefreshCard()
    {
        if (cardNameText) cardNameText.text = GameProfile.Name;
        if (cardAvatar)
        {
            if (avatarSprites != null && avatarSprites.Length > 0)
            {
                cardAvatar.sprite = avatarSprites[Mathf.Clamp(GameProfile.Icon, 0, avatarSprites.Length - 1)];
                cardAvatar.color = Color.white;
            }
            else cardAvatar.color = GameProfile.IconColors[GameProfile.Icon];
        }
        if (cardAvatarGlyph) cardAvatarGlyph.text = GameProfile.IconGlyphs[GameProfile.Icon];

        for (int slot = 0; slot < cardBadgeSlots.Length; slot++)
        {
            bool used = slot < GameProfile.Badges.Count;
            if (cardBadgeSlots[slot]) cardBadgeSlots[slot].gameObject.SetActive(used);
            if (!used) continue;
            int badge = GameProfile.Badges[slot];
            bool hasArt = badgeSprites != null && badge < badgeSprites.Length && badgeSprites[badge] != null;
            if (cardBadgeSlots[slot])
            {
                cardBadgeSlots[slot].sprite = hasArt ? badgeSprites[badge] : null;
                cardBadgeSlots[slot].color = hasArt ? Color.white : GameProfile.BadgeColors[badge];
            }
            if (slot < cardBadgeGlyphs.Length && cardBadgeGlyphs[slot])
                cardBadgeGlyphs[slot].text = hasArt ? "" : GameProfile.BadgeGlyphs[badge];
        }
    }

    void Hide() => Root().SetActive(false);

    GameObject Root() => panelRoot != null ? panelRoot : gameObject;
}
