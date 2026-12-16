using UnityEngine;

/// <summary>
/// Bazde-Game adil ve dengeli bölüm skoru hesaplayıcısı.
///
/// Denge prensibi:
/// - Eksik toplanan her güneş, süreye +10 saniye ceza ekler (süre daha kötü sayılır).
/// - Hız puanı saniye başına 20 puan değerindedir (maks. 2400 puan).
/// - Tüm güneşleri toplamak bölümdeki güneş sayısından (8..16) bağımsız olarak
///   2400 puan + 600 Tam Güneş Bonusu = 3000 puan kazandırır.
/// - Genel (overall) sıralama skor değil, tüm bölümlerin en iyi cezalı sürelerinin
///   toplamıdır (daha düşük süre daha iyi sıralama).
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

    /// <summary>Toplanmayan her güneş için süreye eklenen ceza (saniye).</summary>
    public const float MissingSunTimePenaltySeconds = 10f;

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
        public int missingSuns;
        public float timeSeconds;
        public float effectiveTimeSeconds;
        public int deaths;
    }

    /// <summary>
    /// Eksik güneş cezası uygulanmış süre: gerçek süre + (eksik güneş × 10 sn).
    /// Skor, bölüm liderlik tablosu ve genel toplam süre bu cezalı süreyi kullanır.
    /// </summary>
    public static float GetEffectiveTime(float timeSeconds, int sunsCollected, int totalSunsInLevel)
    {
        if (timeSeconds <= 0f || float.IsNaN(timeSeconds) || float.IsInfinity(timeSeconds))
            return 0f;

        int safeTotal = Mathf.Max(0, totalSunsInLevel);
        int safeSuns = safeTotal > 0 ? Mathf.Clamp(sunsCollected, 0, safeTotal) : Mathf.Max(0, sunsCollected);
        int missing = safeTotal > 0 ? Mathf.Max(0, safeTotal - safeSuns) : 0;
        return timeSeconds + missing * MissingSunTimePenaltySeconds;
    }

    public static ScoreBreakdown Calculate(float timeSeconds, int sunsCollected, int totalSunsInLevel, int deaths)
    {
        int safeTotalSuns = Mathf.Max(0, totalSunsInLevel);
        int safeSuns = safeTotalSuns > 0
            ? Mathf.Clamp(sunsCollected, 0, safeTotalSuns)
            : Mathf.Max(0, sunsCollected);
        int safeDeaths = Mathf.Max(0, deaths);
        int missingSuns = safeTotalSuns > 0 ? Mathf.Max(0, safeTotalSuns - safeSuns) : 0;
        float effectiveTime = GetEffectiveTime(timeSeconds, safeSuns, safeTotalSuns);

        int speed = effectiveTime > 0f
            ? Mathf.RoundToInt(Mathf.Clamp(MaxSpeedPoints - effectiveTime * PointsLostPerSecond, 0f, MaxSpeedPoints))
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
            missingSuns = missingSuns,
            timeSeconds = timeSeconds,
            effectiveTimeSeconds = effectiveTime,
            deaths = safeDeaths
        };
    }

    public static string FormatBreakdownSummary(ScoreBreakdown b)
    {
        string bonus = b.allSunsBonus > 0 ? Loc.F(" + Tam Güneş {0}", b.allSunsBonus) : "";
        string clean = b.noDeathBonus > 0
            ? Loc.F(" + Hatasız {0}", b.noDeathBonus)
            : (b.deathPenalty > 0 ? Loc.F(" - Ölüm {0}", b.deathPenalty) : "");
        string sunPenalty = b.missingSuns > 0
            ? Loc.F("  •  Eksik Güneş: +{0} sn", Mathf.RoundToInt(b.missingSuns * MissingSunTimePenaltySeconds))
            : "";
        return Loc.F("Taban {0} + Hız {1} + Güneş {2}{3}{4}{5}",
            b.baseScore, b.speedScore, b.sunScore, bonus, clean, sunPenalty);
    }
}
