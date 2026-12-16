using UnityEngine;

/// <summary>
/// 10 bölümlü oyunun sabit sahne adları, tema adları ve ortak biçimlendirme yardımcıları.
/// Kayıt (save) ve menü sistemleri bölüm numarasını tek yerden buradan çözer.
/// </summary>
public static class LevelCatalog
{
    public const int LevelCount = 12;
    public const string MainMenuSceneName = "MainMenu";
    public const string FirstLevelSceneName = "Level1";
    public const string TutorialSceneName = "Tutorial";

    /// <summary>Eğitim bölümü mü? Eğitimde can, süre, skor gibi rekabet öğeleri gösterilmez.</summary>
    public static bool IsTutorialScene(string sceneName)
    {
        return string.Equals(sceneName, TutorialSceneName, System.StringComparison.OrdinalIgnoreCase);
    }

    // 0 elemanı kullanılmaz; indeks = bölüm numarası.
    private static readonly string[] ThemeNames =
    {
        "",
        "Bahar Yaylası (Sabah)",
        "Kanyon Vadisi (Öğle)",
        "Yüksek Dağ Geçidi (Gün Batımı)",
        "Karlı Zirveler",
        "Zagros Altın Şafak",
        "Zagros Kızıl Şafak",
        "Zagros Alacakaranlık",
        "Zagros Bakır Kanyon",
        "Ay Kraterleri (Uzay)",
        "Zagros Antik Taş Labirenti",
        "Karanlık Gölge Labirenti",
        "Zagros Newroz Gecesi (Final)"
    };

    public static string GetSceneName(int levelIndex)
    {
        return "Level" + Mathf.Clamp(levelIndex, 1, LevelCount);
    }

    public static string GetThemeName(int levelIndex)
    {
        if (levelIndex < 1 || levelIndex > LevelCount) return Loc.T("Bilinmeyen Bölüm");
        return Loc.T(ThemeNames[levelIndex]);
    }

    /// <summary>"Level5" gibi bir sahne adından 1..10 arası bölüm numarası çıkarır.</summary>
    public static bool TryParseLevelNumber(string sceneName, out int levelIndex)
    {
        levelIndex = 0;
        if (string.IsNullOrEmpty(sceneName)) return false;
        if (!sceneName.StartsWith("Level", System.StringComparison.OrdinalIgnoreCase)) return false;
        if (!int.TryParse(sceneName.Substring(5), out int parsed)) return false;
        if (parsed < 1 || parsed > LevelCount) return false;
        levelIndex = parsed;
        return true;
    }

    public static bool IsGameplayScene(string sceneName)
    {
        return TryParseLevelNumber(sceneName, out _);
    }

    /// <summary>Dakika:saniye biçimi (mm:ss.t). Geçersiz sürelerde tire döner.</summary>
    public static string FormatTime(float seconds)
    {
        if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
            return "--:--.-";

        int minutes = Mathf.FloorToInt(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return string.Format("{0:00}:{1:00.0}", minutes, rest);
    }

    /// <summary>Yüzde biçiminde ses değeri.</summary>
    public static string FormatPercent(float value)
    {
        return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
    }
}
