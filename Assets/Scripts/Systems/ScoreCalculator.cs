using UnityEngine;

/// <summary>
/// Bazde-Game adil ve dengeli bölüm skoru + Overall Skor hesaplayıcısı.
///
/// Denge prensibi:
/// - Hız puanı saniye başına 20 puan değerindedir (maks. 2400 puan).
/// - Tüm güneşleri toplamak bölümdeki güneş sayısından (8..16) bağımsız olarak
///   2400 puan + 600 Tam Güneş Bonusu = 3000 puan kazandırır.
/// - Örnek:
///     * 0 güneş, 30 sn, 0 ölüm  -> 1000 + 1800 +    0 +   0 + 250 = 3050
///     * Tüm güneş, 45 sn, 0 ölüm -> 1000 + 1500 + 2400 + 600 + 250 = 5750 (net önde!)
///     * Tüm güneş, 38 sn, 0 ölüm -> 1000 + 1640 + 2400 + 600 + 250 = 5890 (daha hızlı olan kazanır!)
/// </summary>
public static class ScoreCalculator
{
    public const int BaseCompletionPoints = 1000;
    public const float MaxSpeedPoints = 2400f;
    public const float PointsLostPerSecond = 20f;
    public const float FullSunPoolPoints = 2400f;
    public const int FallbackPointsPerSun = 250;
    public const int AllSunsBonusPoints = 600;
    public const int NoDeathBonusPoints = 250;
    public const int PenaltyPerDeath = 30;
    public const int MaxDeathPenalty = 300;
    public const int MinimumLevelScore = 100;

    public struct ScoreBreakdown
    {
        public int baseScore;
        public int speedScore;
        public int sunScore;
        public int allSunsBonus;
        public int noDeathBonus;
        public int deathPenalty;
        public int totalScore;
        public int sunsCollected;
        public int totalSuns;
        public float timeSeconds;
        public int deaths;
    }

    public static ScoreBreakdown Calculate(float timeSeconds, int sunsCollected, int totalSunsInLevel, int deaths)
    {
        int safeTotalSuns = Mathf.Max(0, totalSunsInLevel);
        int safeSuns = safeTotalSuns > 0
            ? Mathf.Clamp(sunsCollected, 0, safeTotalSuns)
            : Mathf.Max(0, sunsCollected);
        int safeDeaths = Mathf.Max(0, deaths);

        int speed = timeSeconds > 0f
            ? Mathf.RoundToInt(Mathf.Clamp(MaxSpeedPoints - timeSeconds * PointsLostPerSecond, 0f, MaxSpeedPoints))
            : 0;

        int sunPts = safeTotalSuns > 0
            ? Mathf.RoundToInt(FullSunPoolPoints * ((float)safeSuns / safeTotalSuns))
            : safeSuns * FallbackPointsPerSun;

        int allBonus = (safeTotalSuns > 0 && safeSuns >= safeTotalSuns) ? AllSunsBonusPoints : 0;
        int noDeath = safeDeaths == 0 ? NoDeathBonusPoints : 0;
        int penalty = Mathf.Min(MaxDeathPenalty, safeDeaths * PenaltyPerDeath);

        int total = Mathf.Max(
            MinimumLevelScore,
            BaseCompletionPoints + speed + sunPts + allBonus + noDeath - penalty);

        return new ScoreBreakdown
        {
            baseScore = BaseCompletionPoints,
            speedScore = speed,
            sunScore = sunPts,
            allSunsBonus = allBonus,
            noDeathBonus = noDeath,
            deathPenalty = penalty,
            totalScore = total,
            sunsCollected = safeSuns,
            totalSuns = safeTotalSuns,
            timeSeconds = timeSeconds,
            deaths = safeDeaths
        };
    }

    public static string FormatBreakdownSummary(ScoreBreakdown b)
    {
        string bonus = b.allSunsBonus > 0 ? $" + Tam Güneş {b.allSunsBonus}" : "";
        string clean = b.noDeathBonus > 0 ? $" + Hatasız {b.noDeathBonus}" : (b.deathPenalty > 0 ? $" - Ölüm {b.deathPenalty}" : "");
        return $"Taban {b.baseScore} + Hız {b.speedScore} + Güneş {b.sunScore}{bonus}{clean}";
    }
}
