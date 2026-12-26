using System;
using UnityEngine;
using UnityEngine.EventSystems;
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
        overlay.SetAsLastSibling();

        RectTransform card = RuntimeUIFactory.CreateRect(
            "PlayerNameCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(840f, 470f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateIcon(
            "TrophyIcon", card, "ui_icon_trophy",
            new Vector2(0.5f, 1f), new Vector2(60f, 60f), new Vector2(0f, -52f));

        RuntimeUIFactory.CreateLabel(
            "Title", card, Loc.T("OYUNCU ADINI BELİRLE"), 38, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(740f, 50f), new Vector2(0f, -112f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", card, Loc.T("Liderlik tablosunda bu isimle görüneceksin (3–16 karakter)"), 19,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(740f, 32f), new Vector2(0f, -154f));

        InputField input = RuntimeUIFactory.CreateInputField(
            "NameInput", card, Loc.T("Örn: ZagrosKartali"),
            new Vector2(0.5f, 1f), new Vector2(620f, 68f), new Vector2(0f, -222f),
            PlayFabLoginManager.MaxNameLength, 26);

        if (PlayFabLoginManager.HasCustomDisplayName)
            input.text = PlayFabLoginManager.CurrentDisplayName;

        Text feedback = RuntimeUIFactory.CreateLabel(
            "Feedback", card, "", 19, new Color(1f, 0.45f, 0.45f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(720f, 38f), new Vector2(0f, -286f));

        Button saveBtn = null;
        float saveX = allowCancel ? -158f : 0f;
        float saveW = allowCancel ? 290f : 360f;

        bool isSaving = false;
        void UpdateSaveInteractable()
        {
            if (saveBtn != null)
                saveBtn.interactable = !isSaving && !string.IsNullOrWhiteSpace(input.text);
        }

        saveBtn = RuntimeUIFactory.CreateButton(
            "SaveNameButton", card, Loc.T("KAYDET"),
            new Vector2(0.5f, 0f), new Vector2(saveW, 68f), new Vector2(saveX, 72f),
            UIButtonStyle.Highlight, () =>
            {
                isSaving = true;
                UpdateSaveInteractable();
                feedback.color = RuntimeUIFactory.Gold;
                feedback.text = Loc.T("Kaydediliyor...");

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
                        isSaving = false;
                        feedback.color = new Color(1f, 0.45f, 0.45f);
                        feedback.text = msg ?? Loc.T("İsim kaydedilemedi.");
                        UpdateSaveInteractable();
                    }
                });
            }, 26);

        input.onValueChanged.AddListener(_ => UpdateSaveInteractable());
        UpdateSaveInteractable();

        if (allowCancel)
        {
            RuntimeUIFactory.CreateButton(
                "CancelNameButton", card, Loc.T("VAZGEÇ"),
                new Vector2(0.5f, 0f), new Vector2(290f, 68f), new Vector2(158f, 72f),
                UIButtonStyle.Secondary, () =>
                {
                    GameAudioManager.PlayUi(SoundId.UiBack);
                    if (overlay != null) UnityEngine.Object.Destroy(overlay.gameObject);
                    onCancelled?.Invoke();
                }, 26);
        }

        // İlk açılışta mobil klavye otomatik çıkmasın; kullanıcı isim kutusuna dokununca açılsın.
        input.DeactivateInputField();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        return overlay.gameObject;
    }
}
