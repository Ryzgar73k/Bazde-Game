using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// İlk açılışta veya Ana Menü profil butonuna tıklandığında açılan
/// Zagros Low-Poly oyuncu adı (PlayFab DisplayName) belirleme penceresi.
/// </summary>
public static class PlayerNameModalUI
{
    public static GameObject Show(Transform parent, bool allowCancel, Action<string> onSaved = null, Action onCancelled = null)
    {
        RuntimeUIFactory.EnsureEventSystem();

        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "PlayerNameOverlay", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0f, 0f, 0f, 0.78f), false, true);

        RectTransform card = RuntimeUIFactory.CreateRect(
            "PlayerNameCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(860f, 470f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateIcon(
            "TrophyIcon", card, "ui_icon_trophy",
            new Vector2(0.5f, 1f), new Vector2(68f, 68f), new Vector2(0f, -52f));

        RuntimeUIFactory.CreateLabel(
            "Title", card, "OYUNCU ADINI BELİRLE", 40, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(760f, 54f), new Vector2(0f, -118f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", card, "Liderlik tablosunda bu isimle görüneceksin (3–16 karakter)", 21,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(760f, 34f), new Vector2(0f, -162f));

        InputField input = RuntimeUIFactory.CreateInputField(
            "NameInput", card, "Örn: ZagrosKartali",
            new Vector2(0.5f, 1f), new Vector2(640f, 74f), new Vector2(0f, -236f),
            PlayFabLoginManager.MaxNameLength, 30);

        if (PlayFabLoginManager.HasCustomDisplayName)
            input.text = PlayFabLoginManager.CurrentDisplayName;

        Text feedback = RuntimeUIFactory.CreateLabel(
            "Feedback", card, "", 20, new Color(1f, 0.45f, 0.45f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(740f, 44f), new Vector2(0f, -304f));

        Button saveBtn = null;
        float saveX = allowCancel ? -155f : 0f;
        float saveW = allowCancel ? 290f : 380f;

        saveBtn = RuntimeUIFactory.CreateButton(
            "SaveNameButton", card, "KAYDET",
            new Vector2(0.5f, 0f), new Vector2(saveW, 74f), new Vector2(saveX, 74f),
            RuntimeUIFactory.Gold, () =>
            {
                if (saveBtn != null) saveBtn.interactable = false;
                feedback.color = RuntimeUIFactory.Gold;
                feedback.text = "Kaydediliyor...";

                PlayFabLoginManager.SetDisplayName(input.text, (ok, msg) =>
                {
                    if (overlay == null) return;
                    if (ok)
                    {
                        GameAudioManager.PlayUi(SoundId.UiConfirm);
                        string finalName = PlayFabLoginManager.CurrentDisplayName;
                        UnityEngine.Object.Destroy(overlay.gameObject);
                        onSaved?.Invoke(finalName);
                    }
                    else
                    {
                        feedback.color = new Color(1f, 0.45f, 0.45f);
                        feedback.text = msg ?? "İsim kaydedilemedi.";
                        if (saveBtn != null) saveBtn.interactable = true;
                    }
                });
            }, 26);

        if (allowCancel)
        {
            RuntimeUIFactory.CreateButton(
                "CancelNameButton", card, "VAZGEÇ",
                new Vector2(0.5f, 0f), new Vector2(290f, 74f), new Vector2(155f, 74f),
                RuntimeUIFactory.ButtonDark, () =>
                {
                    GameAudioManager.PlayUi(SoundId.UiBack);
                    if (overlay != null) UnityEngine.Object.Destroy(overlay.gameObject);
                    onCancelled?.Invoke();
                }, 26);
        }

        input.ActivateInputField();
        return overlay.gameObject;
    }
}
