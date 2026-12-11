using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bölüm icin kamera rota rehberi.
/// Iki kaynagi birlestirir:
///  1) <see cref="waypoints"/> - editorde sahne akisindan uretilen sabit noktalar.
///  2) Calisma aninda oyuncunun gercekten yurudugu yol (son <see cref="maxRecordedPoints"/> nokta).
/// Kameraya "burada ileri bakis yonu nedir" sorusunun cevabini verir (yaw, derece).
/// </summary>
[DefaultExecutionOrder(-60)]
public class LevelCameraRoute : MonoBehaviour
{
    [Header("Sabit Rota (editor uretimi)")]
    [Tooltip("Sahne akisindan uretilen waypoint'ler (dunya uzayi). Bos ise yalnizca runtime yol kullanilir.")]
    public List<Vector3> waypoints = new List<Vector3>();

    [Header("Runtime Yol Kaydi")]
    [Tooltip("Oyuncunun yurudugu yolu otomatik kaydet (sabit rota zayif kaldiginda devreye girer).")]
    public bool recordRuntimePath = true;
    [Tooltip("Iki kayit noktasi arasi minimum mesafe (metre).")]
    public float recordMinDistance = 1.5f;
    [Tooltip("Tutulan maksimum runtime nokta sayisi.")]
    public int maxRecordedPoints = 256;

    [Header("Hizalama")]
    [Tooltip("Rota tegeti hesaplanirken bakilan mesafe (metre). Kucuk = daha kivrak donus.")]
    public float tangentWindow = 6f;
    [Tooltip("Bu mesafeden uzak noktalarda rota yonu guvenilir sayilmaz.")]
    public float maxRouteDistance = 18f;

    readonly List<Vector3> runtimePath = new List<Vector3>(256);
    readonly List<Vector3> combined = new List<Vector3>(512);
    Transform trackedTarget;
    Vector3 lastRecorded;

    /// <summary>Kamera bu rotayi kullanacaksa hedefi buraya baglar.</summary>
    public void SetTrackedTarget(Transform t)
    {
        trackedTarget = t;
        runtimePath.Clear();
        if (t != null) lastRecorded = t.position;
    }

    void Update()
    {
        if (!recordRuntimePath || trackedTarget == null) return;

        Vector3 p = trackedTarget.position;
        if (runtimePath.Count == 0)
        {
            runtimePath.Add(p);
            lastRecorded = p;
            return;
        }

        // Yalnizca yatay hareket kaydedilir; ziplama/dusme dikey gurultu yaratmasin.
        Vector3 flat = new Vector3(p.x - lastRecorded.x, 0f, p.z - lastRecorded.z);
        if (flat.sqrMagnitude < recordMinDistance * recordMinDistance) return;

        runtimePath.Add(p);
        lastRecorded = p;
        if (runtimePath.Count > maxRecordedPoints)
            runtimePath.RemoveAt(0);
    }

    /// <summary>Kaydedilmis runtime yolu temizler (yeniden dogus / sahne gecisi).</summary>
    public void ClearRuntimePath()
    {
        runtimePath.Clear();
        if (trackedTarget != null) lastRecorded = trackedTarget.position;
    }

    void BuildCombined()
    {
        combined.Clear();
        if (waypoints != null)
        {
            for (int i = 0; i < waypoints.Count; i++) combined.Add(waypoints[i]);
        }
        // Runtime yol sonuna eklenir; boylece oyuncunun gercek gecisi sabit rotayi tamamlar.
        for (int i = 0; i < runtimePath.Count; i++) combined.Add(runtimePath[i]);
    }

    /// <summary>
    /// Verilen dunya noktasina en yakin rota tegetinin yaw acisini (derece) dondurur.
    /// Rota yoksa veya cok uzaksa false.
    /// </summary>
    public bool TryGetYaw(Vector3 worldPos, out float yaw)
    {
        yaw = 0f;
        BuildCombined();
        if (combined.Count < 2) return false;

        int bestSeg = -1;
        float bestDistSq = float.MaxValue;
        float bestT = 0f;

        for (int i = 0; i < combined.Count - 1; i++)
        {
            Vector3 a = combined[i];
            Vector3 b = combined[i + 1];
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) continue;

            float t = Mathf.Clamp01(Vector3.Dot(worldPos - a, ab) / lenSq);
            Vector3 closest = a + ab * t;
            float dSq = (new Vector3(worldPos.x - closest.x, 0f, worldPos.z - closest.z)).sqrMagnitude;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                bestSeg = i;
                bestT = t;
            }
        }

        if (bestSeg < 0 || bestDistSq > maxRouteDistance * maxRouteDistance) return false;

        // Teget: en yakin segmentten ileri/geri yonde tangentWindow kadar ornekleyip yon bul.
        Vector3 tangent = SampleDirection(bestSeg, bestT);
        if (tangent.sqrMagnitude < 0.0001f) return false;

        yaw = Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
        return true;
    }

    Vector3 SampleDirection(int segIndex, float t)
    {
        Vector3 center = Vector3.Lerp(combined[segIndex], combined[Mathf.Min(segIndex + 1, combined.Count - 1)], t);
        Vector3 ahead = WalkAlong(segIndex, t, tangentWindow);
        Vector3 behind = WalkAlong(segIndex, t, -tangentWindow);

        Vector3 dir = ahead - behind;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
        {
            Vector3 ab = combined[Mathf.Min(segIndex + 1, combined.Count - 1)] - combined[segIndex];
            ab.y = 0f;
            dir = ab;
        }

        // Merkez ile ileri nokta ters yondeyse yonu cevir (segment ters kurulmus olabilir).
        Vector3 toAhead = ahead - center; toAhead.y = 0f;
        if (dir.sqrMagnitude > 0.0001f && toAhead.sqrMagnitude > 0.0001f &&
            Vector3.Dot(dir, toAhead) < 0f)
        {
            dir = -dir;
        }

        return dir.normalized;
    }

    Vector3 WalkAlong(int segIndex, float t, float distance)
    {
        float remaining = distance;
        int idx = segIndex;
        Vector3 cur = Vector3.Lerp(combined[segIndex], combined[Mathf.Min(segIndex + 1, combined.Count - 1)], t);
        int step = distance >= 0f ? 1 : -1;

        while (Mathf.Abs(remaining) > 0.0001f)
        {
            int nextIdx = idx + step;
            if (nextIdx < 0 || nextIdx >= combined.Count)
            {
                // Uca geldik: kalani son segment yonunde uzat.
                Vector3 ext = combined[idx] - combined[Mathf.Clamp(idx - step, 0, combined.Count - 1)];
                ext.y = 0f;
                if (ext.sqrMagnitude > 0.0001f) cur += ext.normalized * Mathf.Sign(remaining) * Mathf.Abs(remaining);
                break;
            }

            Vector3 target = combined[nextIdx];
            Vector3 delta = target - cur;
            delta.y = 0f;
            float segLen = delta.magnitude;
            if (segLen < 0.0001f)
            {
                idx = nextIdx;
                continue;
            }

            if (Mathf.Abs(remaining) <= segLen)
            {
                cur += delta.normalized * Mathf.Sign(remaining) * Mathf.Abs(remaining);
                break;
            }

            cur = target;
            remaining -= Mathf.Sign(remaining) * segLen;
            idx = nextIdx;
        }

        return cur;
    }

    void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Count < 2) return;
        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);
        for (int i = 0; i < waypoints.Count - 1; i++)
            Gizmos.DrawLine(waypoints[i] + Vector3.up * 0.5f, waypoints[i + 1] + Vector3.up * 0.5f);
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
        foreach (var w in waypoints)
            Gizmos.DrawSphere(w + Vector3.up * 0.5f, 0.25f);
    }
}
