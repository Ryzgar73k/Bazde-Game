using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tek bir bölümün kalıcı kaydı. Şema, ileride Yıldız/Elmas yerine
/// "Kürdistan Güneşi" ve Overall Score sistemine geçişe hazır tutulmuştur.
/// </summary>
[Serializable]
public class LevelSaveData
{
    public int levelIndex = 1;
    public bool unlocked;
    public bool completed;

    /// <summary>En iyi tamamlanma süresi (saniye). 0 veya negatifse kayıt yok.</summary>
    public float bestTimeSeconds = -1f;

    /// <summary>Şimdilik LevelHUD'da toplanan yıldız + elmas sayısı.</summary>
    public int bestSunsCollected;

    /// <summary>Şimdilik LevelHUD'daki toplam yıldız + elmas sayısı.</summary>
    public int totalSunsInLevel;

    /// <summary>Bölüm için hesaplanan en iyi genişletilebilir skor.</summary>
    public int bestScore;

    public bool HasBestTime => bestTimeSeconds > 0f;
}

/// <summary>Kullanıcı ayarları. Menü ve Pause ekranları bu veriyi ortak kullanır.</summary>
[Serializable]
public class GameSettingsData
{
    public float masterVolume = 1f;
    public float sfxVolume = 1f;
    public float musicVolume = 0.8f;
    public bool isMuted;
    public float cameraSensitivity = 1f;
}

/// <summary>Diske JSON olarak yazılan kök kayıt nesnesi.</summary>
[Serializable]
public class BazdeSaveData
{
    public int version = SaveManager.CurrentSaveVersion;
    public int highestUnlockedLevel = 1;
    public List<LevelSaveData> levels = new List<LevelSaveData>();
    public GameSettingsData settings = new GameSettingsData();
}

/// <summary>Bir bölüm tamamlandığında LevelGoal -> VictoryUI arasında taşınan özet.</summary>
public struct LevelCompletionResult
{
    public bool valid;
    public int levelIndex;
    public bool firstCompletion;
    public bool newBestTime;
    public bool newBestScore;
    public float previousBestTime;
    public float bestTime;
    public int score;
    public int bestScore;
}
