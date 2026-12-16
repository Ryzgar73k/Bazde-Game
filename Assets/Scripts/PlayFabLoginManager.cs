using System;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

/// <summary>
/// PlayFab giriş ve oyuncu görünen adı (DisplayName) yöneticisi.
/// - Tekil (singleton) çalışarak çoklu giriş/token ezilmesini önler.
/// - Oyuncunun kendi seçtiği ismi PlayFab'a senkronize eder; garip Entity ID görünmesini engeller.
/// </summary>
public class PlayFabLoginManager : MonoBehaviour
{
    private const string CustomIdKey = "PF_CUSTOM_ID";
    private const string DisplayNameKey = "PF_DISPLAY_NAME";
    private const string DisplayNameConfirmedKey = "PF_DISPLAY_NAME_CONFIRMED";

    public const int MinNameLength = 3;
    public const int MaxNameLength = 16;

    public static PlayFabLoginManager Instance { get; private set; }
    public static bool IsLoggedIn { get; private set; }
    public static bool IsLoggingIn { get; private set; }
    public static string EntityToken { get; private set; }
    public static string EntityId { get; private set; }
    public static string EntityType { get; private set; }
    public static string PlayFabId { get; private set; }

    public static event Action<string> OnDisplayNameChanged;

    public static bool HasCustomDisplayName =>
        PlayerPrefs.GetInt(DisplayNameConfirmedKey, 0) == 1 &&
        !string.IsNullOrWhiteSpace(PlayerPrefs.GetString(DisplayNameKey, ""));

    public static string CurrentDisplayName
    {
        get
        {
            string saved = PlayerPrefs.GetString(DisplayNameKey, "").Trim();
            return string.IsNullOrEmpty(saved) ? Loc.T("Oyuncu") : saved;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (!IsLoggedIn && !IsLoggingIn)
            Login();
    }

    public static PlayFabLoginManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        var existing = FindAnyObjectByType<PlayFabLoginManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        var go = new GameObject("PlayFabLoginManager");
        return go.AddComponent<PlayFabLoginManager>();
    }

    public void Login()
    {
        if (IsLoggedIn || IsLoggingIn) return;
        IsLoggingIn = true;

        string customId = PlayerPrefs.GetString(CustomIdKey, "");
        if (string.IsNullOrEmpty(customId))
        {
            customId = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(CustomIdKey, customId);
            PlayerPrefs.Save();
        }

        var request = new LoginWithCustomIDRequest
        {
            CustomId = customId,
            CreateAccount = true,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true
            }
        };

        PlayFabClientAPI.LoginWithCustomID(
            request,
            result =>
            {
                IsLoggingIn = false;
                PlayFabId = result.PlayFabId;

                if (result.EntityToken != null)
                {
                    EntityToken = result.EntityToken.EntityToken;
                    EntityId = result.EntityToken.Entity.Id;
                    EntityType = result.EntityToken.Entity.Type;
                    IsLoggedIn = !string.IsNullOrEmpty(EntityToken);
                }
                else
                {
                    IsLoggedIn = false;
                }

                // Sunucuda zaten kayıtlı bir DisplayName varsa onu yerel kayda yansıt
                string serverName = result.InfoResultPayload?.PlayerProfile?.DisplayName;
                if (!string.IsNullOrWhiteSpace(serverName) && !serverName.StartsWith("Runner_", StringComparison.OrdinalIgnoreCase))
                {
                    SaveLocalDisplayName(serverName, confirmed: true);
                }
                else if (HasCustomDisplayName)
                {
                    // Kullanıcının yerel olarak seçtiği ismi PlayFab'a senkronize et
                    PushDisplayNameToServer(CurrentDisplayName, null);
                }
            },
            error =>
            {
                IsLoggingIn = false;
                IsLoggedIn = false;
                Debug.LogWarning("[PlayFabLoginManager] Giriş hatası: " + error.GenerateErrorReport());
            }
        );
    }

    public static bool ValidateDisplayName(string rawName, out string cleaned, out string error)
    {
        cleaned = (rawName ?? "").Trim();
        if (cleaned.Length < MinNameLength)
        {
            error = Loc.F("Oyuncu adı en az {0} karakter olmalı.", MinNameLength);
            return false;
        }
        if (cleaned.Length > MaxNameLength)
        {
            error = Loc.F("Oyuncu adı en fazla {0} karakter olabilir.", MaxNameLength);
            return false;
        }
        for (int i = 0; i < cleaned.Length; i++)
        {
            char c = cleaned[i];
            bool ok = char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == ' ';
            if (!ok)
            {
                error = Loc.T("Sadece harf, rakam, boşluk, '_' ve '-' kullanılabilir.");
                return false;
            }
        }
        error = null;
        return true;
    }

    /// <summary>
    /// Oyuncunun seçtiği ismi doğrular, PlayFab'a yazar ve başarı/hata mesajıyla döner.
    /// </summary>
    public static void SetDisplayName(string rawName, Action<bool, string> onDone)
    {
        if (!ValidateDisplayName(rawName, out string cleaned, out string validationError))
        {
            onDone?.Invoke(false, validationError);
            return;
        }

        EnsureInstance();

        if (!IsLoggedIn)
        {
            // Çevrimdışıysa yerel olarak kaydet ve giriş açılınca senkronize et
            SaveLocalDisplayName(cleaned, confirmed: true);
            Instance.Login();
            onDone?.Invoke(true, Loc.T("İsim kaydedildi (çevrimiçi olunca eşitlenecek)."));
            return;
        }

        PushDisplayNameToServer(cleaned, onDone);
    }

    private static void PushDisplayNameToServer(string cleanedName, Action<bool, string> onDone)
    {
        var req = new UpdateUserTitleDisplayNameRequest { DisplayName = cleanedName };
        PlayFabClientAPI.UpdateUserTitleDisplayName(
            req,
            res =>
            {
                string finalName = string.IsNullOrWhiteSpace(res.DisplayName) ? cleanedName : res.DisplayName;
                SaveLocalDisplayName(finalName, confirmed: true);
                onDone?.Invoke(true, null);
            },
            err =>
            {
                string msg;
                switch (err.Error)
                {
                    case PlayFabErrorCode.NameNotAvailable:
                        msg = Loc.T("Bu isim başka bir oyuncu tarafından alınmış. Farklı bir ad dene.");
                        break;
                    case PlayFabErrorCode.ProfaneDisplayName:
                        msg = Loc.T("Lütfen uygun bir oyuncu adı seç.");
                        break;
                    case PlayFabErrorCode.InvalidParams:
                        msg = Loc.T("Geçersiz karakter veya uzunluk (3-16 karakter).");
                        break;
                    default:
                        msg = Loc.T("Sunucuya kaydedilemedi. Bağlantını kontrol edip tekrar dene.");
                        break;
                }
                Debug.LogWarning("[PlayFabLoginManager] DisplayName güncellenemedi: " + err.GenerateErrorReport());
                onDone?.Invoke(false, msg);
            }
        );
    }

    private static void SaveLocalDisplayName(string name, bool confirmed)
    {
        PlayerPrefs.SetString(DisplayNameKey, name);
        if (confirmed)
            PlayerPrefs.SetInt(DisplayNameConfirmedKey, 1);
        PlayerPrefs.Save();
        OnDisplayNameChanged?.Invoke(name);
    }
}
