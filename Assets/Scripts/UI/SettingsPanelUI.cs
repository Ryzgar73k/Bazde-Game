using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ana menü ve Pause ekranından ortak açılan ayarlar paneli.
/// Ses, mute, kamera hassasiyeti ve çift onaylı ilerleme sıfırlama içerir.
/// </summary>
public static class SettingsPanelUI
{
    public static GameObject Show(Transform parent, Action onClose = null, bool allowResetProgress = true)
    {
        RuntimeUIFactory.EnsureEventSystem();

        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "SettingsOverlay", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0f, 0f, 0f, 0.74f), false, true);

        const float cardHeight = 770f;
        RectTransform card = RuntimeUIFactory.CreateRect(
            "SettingsCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1640f, cardHeight), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", card, "Ayarlar", 46, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(540f, 54f), new Vector2(335f, -52f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", card, "Ses, kamera ve dokunmatik kontroller", 21, RuntimeUIFactory.TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(680f, 30f), new Vector2(405f, -96f));

        RectTransform divider = RuntimeUIFactory.CreateRect(
            "Divider", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(2f, 430f), new Vector2(0f, -10f));
        RuntimeUIFactory.CreateImage(divider, new Color(1f, 1f, 1f, 0.14f), false, false);

        const float leftColumnX = -388f;
        const float rightColumnX = 388f;
        const float sectionHeaderY = -152f;
        const float row0Y = -226f;
        const float row1Y = -318f;
        const float row2Y = -410f;
        const float row3Y = -502f;

        RuntimeUIFactory.CreateLabel(
            "LeftSectionHeader", card, "Ses Ayarları", 26, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 1f), new Vector2(680f, 40f), new Vector2(leftColumnX, sectionHeaderY));

        RuntimeUIFactory.CreateLabel(
            "RightSectionHeader", card, "Kontrol Ayarları", 26, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 1f), new Vector2(680f, 40f), new Vector2(rightColumnX, sectionHeaderY));

        void AddSliderRow(float columnCenterX, string label, float min, float max, float value, float y,
            Func<float, string> format, Action<float> apply)
        {
            RuntimeUIFactory.CreateLabel(
                label + "Label", card, label, 24, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 1f), new Vector2(260f, 44f), new Vector2(columnCenterX - 210f, y));

            Text valueText = RuntimeUIFactory.CreateLabel(
                label + "Value", card, format(value), 24, RuntimeUIFactory.Gold, TextAnchor.MiddleRight,
                new Vector2(0.5f, 1f), new Vector2(105f, 44f), new Vector2(columnCenterX + 288f, y));

            RuntimeUIFactory.CreateSlider(
                label + "Slider", card, new Vector2(0.5f, 1f), new Vector2(290f, 46f),
                new Vector2(columnCenterX + 78f, y), min, max, value,
                v =>
                {
                    apply(v);
                    if (valueText != null)
                        valueText.text = format(v);
                });
        }

        void AddChoiceRow(float columnCenterX, string label, string[] optionLabels,
            Func<int> getIndex, Action<int> setIndex, float y)
        {
            RuntimeUIFactory.CreateLabel(
                label + "Label", card, label, 24, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 1f), new Vector2(260f, 44f), new Vector2(columnCenterX - 210f, y));

            int index = Mathf.Clamp(getIndex(), 0, optionLabels.Length - 1);
            Button choiceButton = RuntimeUIFactory.CreateButton(
                label + "Button", card, optionLabels[index], new Vector2(0.5f, 1f), new Vector2(386f, 66f),
                new Vector2(columnCenterX + 148f, y), RuntimeUIFactory.ButtonDark, null, 24);
            RuntimeUIFactory.SetButtonStyle(choiceButton, UIButtonStyle.Secondary);

            void Refresh()
            {
                index = Mathf.Clamp(getIndex(), 0, optionLabels.Length - 1);
                RuntimeUIFactory.SetButtonLabel(choiceButton, optionLabels[index]);
            }

            choiceButton.onClick.AddListener(() =>
            {
                int next = (getIndex() + 1) % optionLabels.Length;
                setIndex(next);
                Refresh();
            });
            Refresh();
        }

        // --- Sol kolon: ses ayarları ---
        RuntimeUIFactory.CreateLabel(
            "MuteLabel", card, "Ses Durumu", 24, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 1f), new Vector2(260f, 44f), new Vector2(leftColumnX - 210f, row0Y));

        Button muteButton = RuntimeUIFactory.CreateButton(
            "MuteButton", card, "Ses Açık", new Vector2(0.5f, 1f), new Vector2(386f, 66f),
            new Vector2(leftColumnX + 148f, row0Y), RuntimeUIFactory.Green, null, 24);

        void RefreshMuteButton()
        {
            bool muted = SaveManager.Settings.isMuted;
            RuntimeUIFactory.SetButtonLabel(muteButton, muted ? "Ses Kapalı" : "Ses Açık");
            RuntimeUIFactory.SetButtonStyle(
                muteButton,
                muted ? UIButtonStyle.Danger : UIButtonStyle.Primary);
        }

        muteButton.onClick.AddListener(() =>
        {
            SaveManager.SetMuted(!SaveManager.Settings.isMuted);
            RefreshMuteButton();
        });
        RefreshMuteButton();

        AddSliderRow(leftColumnX, "Genel Ses", 0f, 1f, SaveManager.Settings.masterVolume, row1Y,
            LevelCatalog.FormatPercent, v => SaveManager.SetMasterVolume(v, false));

        AddSliderRow(leftColumnX, "Efekt Sesi", 0f, 1f, SaveManager.Settings.sfxVolume, row2Y,
            LevelCatalog.FormatPercent, v => SaveManager.SetSfxVolume(v, false));

        AddSliderRow(leftColumnX, "Müzik", 0f, 1f, SaveManager.Settings.musicVolume, row3Y,
            LevelCatalog.FormatPercent, v => SaveManager.SetMusicVolume(v, false));

        // --- Sağ kolon: kontrol ayarları ---
        AddSliderRow(rightColumnX, "Hassasiyet", 0.4f, 2f, SaveManager.Settings.cameraSensitivity, row0Y,
            v => v.ToString("0.00") + "x", v => SaveManager.SetCameraSensitivity(v, false));

        AddChoiceRow(rightColumnX, "Kamera Takibi",
            new[] { "Otomatik", "Manuel" },
            () => ControlSettings.AutoCamera ? 0 : 1,
            i => ControlSettings.AutoCamera = i == 0, row1Y);

        AddChoiceRow(rightColumnX, "Zıplama Modu",
            new[] { "Tek Buton", "İki Buton" },
            () => (int)ControlSettings.JumpMode,
            i => ControlSettings.JumpMode = (JumpControlMode)i, row2Y);

        AddChoiceRow(rightColumnX, "Joystick Modu",
            new[] { "Sabit", "Dinamik" },
            () => (int)ControlSettings.JoystickMode,
            i => ControlSettings.JoystickMode = (JoystickControlMode)i, row3Y);

        // --- Alt butonlar ---
        if (allowResetProgress)
        {
            Button resetButton = RuntimeUIFactory.CreateButton(
                "ResetProgressButton", card, "İlerlemeyi Sıfırla", new Vector2(0.5f, 0f), new Vector2(400f, 72f),
                new Vector2(-224f, 72f), RuntimeUIFactory.Red, null, 25);
            RuntimeUIFactory.SetButtonStyle(resetButton, UIButtonStyle.Danger);

            resetButton.onClick.AddListener(() => ShowResetConfirmation(overlay));
        }

        void Close()
        {
            SaveManager.Save();
            if (overlay != null)
                UnityEngine.Object.Destroy(overlay.gameObject);
            onClose?.Invoke();
        }

        Button closeButton;
        if (allowResetProgress)
        {
            closeButton = RuntimeUIFactory.CreateButton(
                "CloseButton", card, "Kapat", new Vector2(0.5f, 0f), new Vector2(400f, 72f),
                new Vector2(224f, 72f), RuntimeUIFactory.ButtonDark, () => Close(), 27);
        }
        else
        {
            closeButton = RuntimeUIFactory.CreateButton(
                "CloseButton", card, "Kapat", new Vector2(0.5f, 0f), new Vector2(420f, 72f),
                new Vector2(0f, 72f), RuntimeUIFactory.ButtonDark, () => Close(), 27);
        }
        RuntimeUIFactory.SetButtonStyle(closeButton, UIButtonStyle.Highlight);

        // Kart ekrana sigmiyorsa (16:9 disi en/boy oranlari) esit oranli kucult.
        var fit = overlay.gameObject.AddComponent<SettingsPanelFit>();
        fit.Setup(card, cardHeight);
        return overlay.gameObject;
    }

    private static void ShowResetConfirmation(RectTransform parent)
    {
        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "ResetConfirmOverlay", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0f, 0f, 0f, 0.68f), false, true);

        RectTransform card = RuntimeUIFactory.CreateRect(
            "ResetConfirmCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(800f, 380f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, new Color(0.10f, 0.11f, 0.17f, 0.99f), true, true);

        RuntimeUIFactory.CreateLabel(
            "ConfirmTitle", card, "İLERLEMEYİ SIFIRLA", 34, RuntimeUIFactory.Red, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(700f, 60f), new Vector2(0f, -54f));

        RuntimeUIFactory.CreateLabel(
            "ConfirmMessage", card,
            "Tüm seviye kilitleri, en iyi süreler ve skorlar silinecek.\nEmin misin?",
            22, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(700f, 100f), new Vector2(0f, 30f));

        Button confirmYes = RuntimeUIFactory.CreateButton(
            "ConfirmYes", card, "EVET, SIFIRLA", new Vector2(0.5f, 0.5f), new Vector2(310f, 66f),
            new Vector2(-175f, -100f), RuntimeUIFactory.Red, () =>
            {
                SaveManager.ResetProgress();
                if (overlay != null)
                    UnityEngine.Object.Destroy(overlay.gameObject);
            }, 22);
        RuntimeUIFactory.SetButtonStyle(confirmYes, UIButtonStyle.Danger);

        Button confirmNo = RuntimeUIFactory.CreateButton(
            "ConfirmNo", card, "VAZGEÇ", new Vector2(0.5f, 0.5f), new Vector2(310f, 66f),
            new Vector2(175f, -100f), RuntimeUIFactory.ButtonDark, () =>
            {
                if (overlay != null)
                    UnityEngine.Object.Destroy(overlay.gameObject);
            }, 22);
        RuntimeUIFactory.SetButtonStyle(confirmNo, UIButtonStyle.Secondary);
    }
}
