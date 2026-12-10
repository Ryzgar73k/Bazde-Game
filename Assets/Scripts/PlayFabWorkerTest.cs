
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class PlayFabWorkerTest : MonoBehaviour
{
    private const string WorkerUrl =
        "https://parkour-score-api.usaykk73.workers.dev";

    private IEnumerator Start()
    {
        // PlayFab girişinin tamamlanmasını bekle.
        while (!PlayFabLoginManager.IsLoggedIn)
        {
            yield return new WaitForSeconds(0.5f);
        }

        if (string.IsNullOrEmpty(PlayFabLoginManager.EntityToken))
        {
            Debug.LogError("PlayFab EntityToken bulunamadı!");
            yield break;
        }

        // Test için 1. bölüme 33.540 ms skor gönder.
        yield return SubmitTestScore(1, 33540);
    }

    private IEnumerator SubmitTestScore(int level, int timeMs)
    {
        string url = WorkerUrl + "/submit?level=" + level;

        string json = JsonUtility.ToJson(new ScoreData
        {
            timeMs = timeMs
        });

        using (UnityWebRequest request =
               new UnityWebRequest(url, "POST"))
        {
            byte[] body =
                System.Text.Encoding.UTF8.GetBytes(json);

            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json");

            request.SetRequestHeader(
                "X-EntityToken",
                PlayFabLoginManager.EntityToken);

            yield return request.SendWebRequest();

            Debug.Log("Skor gönderme HTTP: " + request.responseCode);
            Debug.Log("PlayFab cevabı: " +
                      request.downloadHandler.text);

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("TEST SKORU BAŞARIYLA GÖNDERİLDİ!");

                // Skor gönderildikten sonra liderlik tablosunu getir.
                yield return GetTestLeaderboard(level);
            }
            else
            {
                Debug.LogError("SKOR GÖNDERME HATASI: " +
                               request.downloadHandler.text);
            }
        }
    }

    private IEnumerator GetTestLeaderboard(int level)
    {
        string url = WorkerUrl + "/leaderboard?level=" + level;

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader(
                "X-EntityToken",
                PlayFabLoginManager.EntityToken);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("LİDERLİK TABLOSU BAŞARIYLA ALINDI!");
                Debug.Log("LİDERLİK TABLOSU JSON: " +
                          request.downloadHandler.text);
            }
            else
            {
                Debug.LogError("LİDERLİK TABLOSU ALINAMADI: " +
                               request.downloadHandler.text);
            }
        }
    }

    [System.Serializable]
    private class ScoreData
    {
        public int timeMs;
    }
}
