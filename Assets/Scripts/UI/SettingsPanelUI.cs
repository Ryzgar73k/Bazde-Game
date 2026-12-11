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

        float cardHeight = allowResetProgress ? 1060f : 965f;
        RectTransform card = RuntimeUIFactory.CreateRect(
            "SettingsCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1040f, cardHeight), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", card, "AYARLAR", 46, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(700f, 60f), new Vector2(0f, -52f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", card, "SES • KAMERA • İLERLEME", 18, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(700f, 30f), new Vector2(0f, -98f));

        // --- Ses durumu ---
        RuntimeUIFactory.CreateLabel(
            "MuteLabel", card, "SES DURUMU", 22, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 1f), new Vector2(300f, 50f), new Vector2(-320f, -162f));

        Button muteButton = RuntimeUIFactory.CreateButton(
            "MuteButton", card, "SES: AÇIK", new Vector2(0.5f, 1f), new Vector2(360f, 66f),
            new Vector2(110f, -162f), RuntimeUIFactory.Green, null, 24);

        void RefreshMuteButton()
        {
            bool muted = SaveManager.Settings.isMuted;
            RuntimeUIFactory.SetButtonLabel(muteButton, muted ? "SES: KAPALI" : "SES: AÇIK");
            if (muteButton.targetGraphic is Image image)
                image.color = muted ? RuntimeUIFactory.Red : RuntimeUIFactory.Green;
        }

        muteButton.onClick.AddListener(() =>
        {
            SaveManager.SetMuted(!SaveManager.Settings.isMuted);
            RefreshMuteButton();
        });
        RefreshMuteButton();

        // --- Slider satırları ---
        void AddSliderRow(string label, float min, float max, float value, float y,
            Func<float, string> format, Action<float> apply)
        {
            RuntimeUIFactory.CreateLabel(
                label + "Label", card, label, 22, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 1f), new Vector2(300f, 40f), new Vector2(-320f, y));

            Text valueText = RuntimeUIFactory.CreateLabel(
                label + "Value", card, format(value), 22, RuntimeUIFactory.Gold, TextAnchor.MiddleRight,
                new Vector2(0.5f, 1f), new Vector2(110f, 40f), new Vector2(360f, y));

            RuntimeUIFactory.CreateSlider(
                label + "Slider", card, new Vector2(0.5f, 1f), new Vector2(400f, 40f),
                new Vector2(35f, y), min, max, value,
                v =>
                {
                    apply(v);
                    if (valueText != null)
                        valueText.text = format(v);
                });
        }

        AddSliderRow("GENEL SES", 0f, 1f, SaveManager.Settings.masterVolume, -252f,
            LevelCatalog.FormatPercent, v => SaveManager.SetMasterVolume(v, false));

        AddSliderRow("SFX SESİ", 0f, 1f, SaveManager.Settings.sfxVolume, -347f,
            LevelCatalog.FormatPercent, v => SaveManager.SetSfxVolume(v, false));

        AddSliderRow("MÜZİK", 0f, 1f, SaveManager.Settings.musicVolume, -442f,
            LevelCatalog.FormatPercent, v => SaveManager.SetMusicVolume(v, false));

        AddSliderRow("KAMERA HASSASİYETİ", 0.4f, 2f, SaveManager.Settings.cameraSensitivity, -537f,
            v => v.ToString("0.00") + "x", v => SaveManager.SetCameraSensitivity(v, false));

        // --- Seçenek satırı: etiket solda, değer butonu sağda; tıklayınca sıradaki seçeneğe geçer ---
        void AddChoiceRow(string label, string[] optionLabels, Func<int> getIndex, Action<int> setIndex, float y)
        {
            RuntimeUIFactory.CreateLabel(
                label + "Label", card, label, 22, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 1f), new Vector2(300f, 40f), new Vector2(-320f, y));

            int index = Mathf.Clamp(getIndex(), 0, optionLabels.Length - 1);
            Button choiceButton = RuntimeUIFactory.CreateButton(
                label + "Button", card, optionLabels[index], new Vector2(0.5f, 1f), new Vector2(400f, 66f),
                new Vector2(140f, y), RuntimeUIFactory.ButtonDark, null, 23);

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

        AddChoiceRow("ZIPLAMA MODU",
            new[] { "TEK BUTON", "İKİ BUTON" },
            () => (int)ControlSettings.JumpMode,
            i => ControlSettings.JumpMode = (JumpControlMode)i, -632f);

        AddChoiceRow("JOYSTICK MODU",
            new[] { "SABİT", "DİNAMİK" },
            () => (int)ControlSettings.JoystickMode,
            i => ControlSettings.JoystickMode = (JoystickControlMode)i, -717f);

        AddChoiceRow("KAMERA",
            new[] { "OTOMATİK", "MANUEL" },
            () => (int)ControlSettings.CameraMode,
            i => ControlSettings.CameraMode = (CameraFollowMode)i, -802f);

        // --- İlerlemeyi sıfırla (yalnızca Ana Menü'den, çift onaylı) ---
        if (allowResetProgress)
        {
            Button resetButton = RuntimeUIFactory.CreateButton(
                "ResetProgressButton", card, "İLERLEMEYİ SIFIRLA", new Vector2(0.5f, 1f), new Vector2(460f, 64f),
                new Vector2(0f, -888f), new Color(0.55f, 0.14f, 0.16f, 1f), null, 23);

            resetButton.onClick.AddListener(() => ShowResetConfirmation(overlay));
        }

        // --- Kapat ---
        void Close()
        {
            SaveManager.Save();
            if (overlay != null)
                UnityEngine.Object.Destroy(overlay.gameObject);
            onClose?.Invoke();
        }

        float closeY = allowResetProgress ? -972f : -880f;
        RuntimeUIFactory.CreateButton(
            "CloseButton", card, "KAPAT", new Vector2(0.5f, 1f), new Vector2(340f, 64f),
            new Vector2(0f, closeY), RuntimeUIFactory.ButtonDark, () => Close(), 24);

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

        RuntimeUIFactory.CreateButton(
            "ConfirmYes", card, "EVET, SIFIRLA", new Vector2(0.5f, 0.5f), new Vector2(310f, 66f),
            new Vector2(-175f, -100f), RuntimeUIFactory.Red, () =>
            {
                SaveManager.ResetProgress();
                if (overlay != null)
                    UnityEngine.Object.Destroy(overlay.gameObject);
            }, 22);

        RuntimeUIFactory.CreateButton(
            "ConfirmNo", card, "VAZGEÇ", new Vector2(0.5f, 0.5f), new Vector2(310f, 66f),
            new Vector2(175f, -100f), RuntimeUIFactory.ButtonDark, () =>
            {
                if (overlay != null)
                    UnityEngine.Object.Destroy(overlay.gameObject);
            }, 22);
    }
}
