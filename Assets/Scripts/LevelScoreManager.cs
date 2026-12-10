using UnityEngine;

/// <summary>
/// Eski skor bileşeni (artık kullanılmıyor).
///
/// Bu sınıf daha önce kendi kronometresini tutup bölüm bitişinde ayrı bir skor
/// gönderiyordu. Oyunun gerçek süre sistemi <see cref="LevelGoal"/> içindedir
/// (LevelElapsedTime) ve gönderim artık <see cref="LeaderboardService"/> üzerinden
/// yapılır. Sahnedeki referansı bozmamak için bu dosya yalnızca boş bir uyumluluk
/// bileşeni olarak bırakılmıştır; hiçbir süre ölçmez ve istek göndermez.
/// </summary>
public class LevelScoreManager : MonoBehaviour
{
}
