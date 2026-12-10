
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System;

public class PlayFabLoginManager : MonoBehaviour
{
    private const string CustomIdKey = "PF_CUSTOM_ID";
    private const string DisplayNameKey = "PF_DISPLAY_NAME";

    public static bool IsLoggedIn { get; private set; }
    public static string EntityToken { get; private set; }
    public static string EntityId { get; private set; }
    public static string EntityType { get; private set; }

    private void Start()
    {
        Login();
    }

    public void Login()
    {
        IsLoggedIn = false;
        EntityToken = null;
        EntityId = null;
        EntityType = null;

        string customId = PlayerPrefs.GetString(CustomIdKey, "");

        if (string.IsNullOrEmpty(customId))
        {
            customId = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(CustomIdKey, customId);
            PlayerPrefs.Save();
        }

        string displayName = PlayerPrefs.GetString(DisplayNameKey, "");

        if (string.IsNullOrEmpty(displayName))
        {
            displayName = "Runner_" +
                Guid.NewGuid().ToString("N").Substring(0, 6);

            PlayerPrefs.SetString(DisplayNameKey, displayName);
            PlayerPrefs.Save();
        }

        var request = new LoginWithCustomIDRequest
        {
            CustomId = customId,
            CreateAccount = true
        };

        Debug.Log("PlayFab bağlantısı kuruluyor...");

        PlayFabClientAPI.LoginWithCustomID(
            request,
            result =>
            {
                Debug.Log("PLAYFAB BAĞLANTISI BAŞARILI!");
                Debug.Log("PlayFab ID: " + result.PlayFabId);

                if (result.EntityToken != null)
                {
                    EntityToken = result.EntityToken.EntityToken;
                    EntityId = result.EntityToken.Entity.Id;
                    EntityType = result.EntityToken.Entity.Type;

                    IsLoggedIn = !string.IsNullOrEmpty(EntityToken);

                    Debug.Log("ENTITY TOKEN ALINDI!");
                    Debug.Log("ENTITY TYPE: " + EntityType);
                    Debug.Log("ENTITY ID: " + EntityId);
                }
                else
                {
                    IsLoggedIn = false;
                    Debug.LogError("ENTITY TOKEN ALINAMADI!");
                }

                UpdateUserTitleDisplayNameRequest nameRequest =
                    new UpdateUserTitleDisplayNameRequest
                    {
                        DisplayName = displayName
                    };

                PlayFabClientAPI.UpdateUserTitleDisplayName(
                    nameRequest,
                    nameResult =>
                    {
                        Debug.Log("Oyuncu adı: " + nameResult.DisplayName);
                    },
                    error =>
                    {
                        Debug.LogError("İsim hatası: " +
                            error.GenerateErrorReport());
                    }
                );
            },
            error =>
            {
                IsLoggedIn = false;
                EntityToken = null;
                EntityId = null;
                EntityType = null;

                Debug.LogError("PLAYFAB GİRİŞ HATASI: " +
                    error.GenerateErrorReport());
            }
        );
    }
}
