using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Oyun ilk açılırken (ve Ana Menüdeki Karakter butonuna basıldığında) gösterilen
/// Ryzgar / Berfyn 2 karakter seçim ekranı.
/// </summary>
public static class CharacterSelectUI
{
    private class CardRefs
    {
        public CharacterId id;
        public RectTransform root;
        public Image borderImage;
        public Image cardBg;
        public Text nameText;
        public Text subtitleText;
        public GameObject selectedBadge;
    }

    public static GameObject Show(
        Transform parent,
        bool allowCancel,
        Action<CharacterId> onConfirmed = null,
        Action onCancelled = null)
    {
        RuntimeUIFactory.EnsureEventSystem();

        CharacterId initialCharacter = CharacterSelectionManager.SelectedCharacter;
        CharacterId chosen = initialCharacter;

        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "CharacterSelectOverlay", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0.015f, 0.025f, 0.05f, 0.88f), false, true);
        overlay.SetAsLastSibling();

        RectTransform panel = RuntimeUIFactory.CreateRect(
            "CharacterSelectPanel", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1140f, 800f), Vector2.zero);
        RuntimeUIFactory.CreateImage(panel, RuntimeUIFactory.PanelColor, true, true);

        // Üst başlık
        RuntimeUIFactory.CreateLabel(
            "Title", panel, Loc.T("KARAKTERİNİ SEÇ"), 44, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(980f, 58f), new Vector2(0f, -54f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", panel, Loc.T("Ryzgar veya Berfyn ile Zagros macerasına başla"), 22,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(980f, 34f), new Vector2(0f, -104f));

        // 2 Karakter Kartı (Sol: Ryzgar, Sağ: Berfyn)
        CardRefs ryzgarCard = null;
        CardRefs berfynCard = null;

        void RefreshSelectionVisuals()
        {
            ApplyCardVisualState(ryzgarCard, chosen == CharacterId.Ryzgar);
            ApplyCardVisualState(berfynCard, chosen == CharacterId.Berfyn);
        }

        void SelectCard(CharacterId id)
        {
            chosen = id;
            RefreshSelectionVisuals();
            GameAudioManager.PlayUi(SoundId.UiClick);
            // Ana menüdeki 3D karakteri anlık önizleme olarak güncelle.
            CharacterSelectionManager.ApplySelectedCharacterToMainMenuShowcase(id, playWave: true);
        }

        ryzgarCard = CreateCharacterCard(panel, CharacterId.Ryzgar, new Vector2(-258f, 12f), () => SelectCard(CharacterId.Ryzgar));
        berfynCard = CreateCharacterCard(panel, CharacterId.Berfyn, new Vector2(258f, 12f), () => SelectCard(CharacterId.Berfyn));

        // Özelliklerin eşit olduğuna dair bilgi bandı
        RectTransform infoPill = RuntimeUIFactory.CreateRect(
            "EqualStatsPill", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(880f, 44f), new Vector2(0f, 126f));
        RuntimeUIFactory.CreateHudPanel(infoPill, 0.85f);
        RuntimeUIFactory.CreateLabel(
            "EqualStatsText", infoPill,
            Loc.T("Hız  •  Zıplama  •  Yetenekler: Her iki karakterde tamamen aynı"),
            20, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(840f, 36f), Vector2.zero);

        // Alt butonlar
        float confirmX = allowCancel ? -168f : 0f;
        float confirmW = allowCancel ? 320f : 440f;
        string confirmLabel = allowCancel ? Loc.T("SEÇ") : Loc.T("SEÇ VE BAŞLA");

        Button confirmBtn = RuntimeUIFactory.CreateButton(
            "ConfirmCharacterButton", panel, confirmLabel,
            new Vector2(0.5f, 0f), new Vector2(confirmW, 74f), new Vector2(confirmX, 56f),
            UIButtonStyle.Highlight, () =>
            {
                CharacterSelectionManager.SelectCharacter(chosen, markSessionSelected: true, saveNow: true);
                CharacterSelectionManager.ApplySelectedCharacterToMainMenuShowcase(chosen, playWave: true);
                GameAudioManager.PlayUi(SoundId.UiConfirm);
                if (overlay != null) UnityEngine.Object.Destroy(overlay.gameObject);
                onConfirmed?.Invoke(chosen);
            }, 30);
        RuntimeUIFactory.AddButtonIcon(confirmBtn, "ui_icon_play", 28f, 12f, 24f);

        if (allowCancel)
        {
            RuntimeUIFactory.CreateButton(
                "CancelCharacterButton", panel, Loc.T("Geri"),
                new Vector2(0.5f, 0f), new Vector2(280f, 74f), new Vector2(184f, 56f),
                UIButtonStyle.Secondary, () =>
                {
                    // İptal edilirse 3D vitrini eski seçili karaktere geri döndür.
                    CharacterSelectionManager.ApplySelectedCharacterToMainMenuShowcase(initialCharacter, playWave: false);
                    GameAudioManager.PlayUi(SoundId.UiBack);
                    if (overlay != null) UnityEngine.Object.Destroy(overlay.gameObject);
                    onCancelled?.Invoke();
                }, 28);
        }

        RefreshSelectionVisuals();
        return overlay.gameObject;
    }

    private static CardRefs CreateCharacterCard(
        Transform parent,
        CharacterId id,
        Vector2 position,
        Action onClick)
    {
        RectTransform root = RuntimeUIFactory.CreateRect(
            "Card_" + id, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(476f, 488f), position);

        // Dış seçim çerçevesi
        Image border = RuntimeUIFactory.CreateImage(root, new Color(0.28f, 0.34f, 0.44f, 0.9f), true, true);

        // İç kart yüzeyi
        RectTransform inner = RuntimeUIFactory.CreateRect(
            "Inner", root, Vector2.zero, Vector2.one, new Vector2(-12f, -12f), Vector2.zero);
        Image bg = RuntimeUIFactory.CreateImage(inner, RuntimeUIFactory.SubCardColor, true, false);

        // Karakter 3D portre görseli
        Sprite portrait = RuntimeUIFactory.LoadUiSprite(CharacterSelectionManager.GetPortraitResourceName(id));
        RectTransform portraitRect = RuntimeUIFactory.CreateRect(
            "Portrait", inner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(340f, 340f), new Vector2(0f, 44f));
        Image portraitImg = portraitRect.gameObject.AddComponent<Image>();
        portraitImg.sprite = portrait;
        portraitImg.preserveAspect = true;
        portraitImg.raycastTarget = false;
        if (portrait == null)
            portraitImg.color = new Color(1f, 1f, 1f, 0.08f);

        // Seçili rozeti (sağ üst)
        RectTransform badgeRect = RuntimeUIFactory.CreateRect(
            "SelectedBadge", inner, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(138f, 38f), new Vector2(-84f, -32f));
        RuntimeUIFactory.CreateImage(badgeRect, RuntimeUIFactory.Gold, true, false);
        RuntimeUIFactory.CreateLabel(
            "SelectedBadgeText", badgeRect, "✓ " + Loc.T("SEÇİLİ"), 18,
            RuntimeUIFactory.TextDark, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(130f, 32f), Vector2.zero);

        // Alt isim şeridi
        Text nameText = RuntimeUIFactory.CreateLabel(
            "Name", inner, CharacterSelectionManager.GetDisplayName(id).ToUpperInvariant(),
            36, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(420f, 48f), new Vector2(0f, 70f));

        Text subText = RuntimeUIFactory.CreateLabel(
            "Subtitle", inner, CharacterSelectionManager.GetSubtitle(id),
            20, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(420f, 30f), new Vector2(0f, 30f));

        Button btn = root.gameObject.AddComponent<Button>();
        btn.targetGraphic = border;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => onClick?.Invoke());

        return new CardRefs
        {
            id = id,
            root = root,
            borderImage = border,
            cardBg = bg,
            nameText = nameText,
            subtitleText = subText,
            selectedBadge = badgeRect.gameObject
        };
    }

    private static void ApplyCardVisualState(CardRefs card, bool selected)
    {
        if (card == null) return;

        card.borderImage.color = selected
            ? RuntimeUIFactory.Gold
            : new Color(0.24f, 0.30f, 0.40f, 0.85f);

        card.cardBg.color = selected
            ? new Color(0.16f, 0.21f, 0.30f, 0.98f)
            : new Color(0.10f, 0.13f, 0.20f, 0.94f);

        card.nameText.color = selected ? RuntimeUIFactory.Gold : RuntimeUIFactory.TextLight;
        card.selectedBadge.SetActive(selected);
        card.root.localScale = selected ? Vector3.one * 1.03f : Vector3.one * 0.98f;
    }
}
