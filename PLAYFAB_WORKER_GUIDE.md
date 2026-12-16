# PlayFab & Cloudflare Worker Kurulum Rehberi

Bu rehber, yeni skor sisteminin (PlayFab Statistics + Cloudflare Worker + Bazde-Game Score Formula) uçtan uca kurulumunu ve oyuncu görünen adı (DisplayName) akışını açıklar.

> **Ön koşul:** PlayFab Title ID ve Secret Key elinizde olmalı. Secret Key **asla** istemci (Unity) tarafına konmaz — yalnızca Cloudflare Worker ortam değişkeni olarak tutulur.

---

## 1. PlayFab Game Manager — Statistics / Leaderboards

### 1.1 Zorunlu istatistik: `Overall_Time`

Genel (overall) sıralama artık skor değil, oyuncunun tüm 12 bölümü
tamamladığı en iyi **toplam cezalı süredir** (milisaniye). Daha düşük değer daha iyi sıralamadır.
Yalnızca tüm bölümler bitince gönderilir.

1. [PlayFab Game Manager](https://developer.playfab.com) → ilgili **Title**'ı seçin.
2. Sol menüden **Engage → Leaderboards** (yeni arayüzde *Statistics* sekmesi) bölümüne gidin.
3. **New Leaderboard / New Statistic** butonuna tıklayın.
4. Alanları şu şekilde doldurun:

| Alan | Değer |
|---|---|
| **Name** | `Overall_Time` |
| **Aggregation** | `Min` |
| **Reset** | `Manual` |
| **Entity Type** | `title_player_account` |

5. **Save** ile kaydedin.

> **Neden `Min` + `Manual`?** Süre yarışında düşük süre daha iyidir; PlayFab yalnızca daha iyi
> (küçük) toplam süreyi saklar. Reset manueldir, sezon kararı size kalır.

Ayrıca bölüm süre tabloları (`Level_01_Time` … `Level_12_Time`) da **Aggregation = Min**
olmalıdır. Gönderilen `Level_NN_Time` değeri eksik güneş cezası (+10 sn/güneş) uygulanmış süredir.

> Eski `Overall_Score` istatistiği kullanımdan kalktı; yeni sıralama `Overall_Time` üzerinden yürür.

### 1.2 Opsiyonel: `Level_01_Score` … `Level_12_Score`

Bölüm bazlı lider tabloları istiyorsanız aynı adımları 12 kez tekrarlayın:

| Alan | Değer |
|---|---|
| **Name** | `Level_01_Score`, `Level_02_Score`, … `Level_12_Score` |
| **Aggregation** | `Max` |
| **Reset** | `Manual` |
| **Entity Type** | `title_player_account` |

> İsimlendirme **birebir** bu formatta olmalı (iki haneli, alt çizgi ile ayrılmış). Worker ve istemci kodu bu isimleri string olarak bekler.

### 1.3 Doğrulama

- **Players → Statistics** ekranından bir test oyuncusunun `Overall_Time` değerini manuel olarak set edip Leaderboard'da göründüğünü kontrol edin.
- İstatistik adlarında büyük/küçük harf duyarlılığı vardır: `overall_time` ≠ `Overall_Time`.

---

## 2. Cloudflare Worker — `parkour-score-api`

### 2.1 Worker'ı oluşturma

1. [Cloudflare Dashboard](https://dash.cloudflare.com) → **Workers & Pages** → **Create** → **Worker**.
2. İsim: `parkour-score-api`.
3. **Deploy** ile boş worker'ı oluşturun.

### 2.2 Kodu yapıştırma

1. Worker → **Edit Code** (Quick Edit) ekranını açın.
2. `Tools/CloudflareWorker/worker_overall_score.js` dosyasının **tamamını** kopyalayın.
3. Editördeki varsayılan `export default { ... }` içeriğini tamamen silip yapıştırın.
4. **Save and Deploy**.

### 2.3 Ortam değişkenleri (Environment Variables)

Worker → **Settings → Variables and Secrets** bölümüne gidin ve iki değişken ekleyin:

| Değişken | Tür | Değer |
|---|---|---|
| `PLAYFAB_TITLE_ID` | Plaintext (veya Secret) | PlayFab Title ID (örn. `A1B2C`) |
| `PLAYFAB_SECRET_KEY` | **Secret (Encrypted)** | PlayFab Title Secret Key |

> `PLAYFAB_SECRET_KEY` **mutlaka Secret** olarak eklenmelidir; plaintext olarak eklenirse panelde ve loglarda görünür hale gelir.

### 2.4 Deploy sonrası kontrol listesi

- [ ] Worker URL'si çalışıyor (`https://parkour-score-api.<hesap>.workers.dev`).
- [ ] `PLAYFAB_TITLE_ID` ve `PLAYFAB_SECRET_KEY` **Production** ortamında tanımlı (Preview ortamı ayrıdır).
- [ ] Değişkenler eklendikten **sonra** yeniden deploy edildi (env değişiklikleri yeni sürümde aktif olur).
- [ ] Worker loglarında (`Workers → Logs`) 401/403 yok — varsa Secret Key yanlış veya süresi dolmuş.
- [ ] Unity tarafındaki `ScoreApiUrl` bu Worker URL'sine işaret ediyor.

---

## 3. Bazde-Game Score Formula (Dengeli Skor)

Skor, **hız** ile **toplama** arasında denge kurar: çok hızlı ama eksik toplamak, yavaş ama tam toplamakla rekabet edebilir.

### 3.1 Formül

**Eksik güneş cezası:** Toplanmayan her güneş için süreye **+10 saniye** eklenir
(`cezalı_süre = gerçek_süre + eksik_güneş × 10`). Hem skor hem de bölüm/genel liderlik
tabloları bu cezalı süreyi kullanır.

```
Score = 1000                                  (Base)
      + max(0, 2400 - 20 × cezalı_süre_saniye) (Hız bonusu, 0–2400)
      + 2400 × (toplanan_güneş / toplam_güneş) (Güneş bonusu, normalize)
      + 600  (tüm güneşler toplandıysa)        (All-Suns Bonus)
      + 250  (hiç ölmediyse)                   (No-Death Bonus)
      - ölüm_cezası                            (Death Penalty, cap'li)
```

**Death Penalty:** Her ölüm için sabit ceza uygulanır ve toplam ceza bir üst sınırla (cap) kırpılır — böylece kötü bir tur skoru negatife veya absürt düşük değerlere çekmez. *(Kesin ceza miktarı ve cap değeri `worker_overall_score.js` içindeki sabitlerle aynı olmalıdır.)*

### 3.2 Neden dengeli?

- **Hız tavanı:** 2400 puanlık hız bonusu 120 saniyede sıfırlanır; yani aşırı yavaş turlar hız avantajı elde edemez.
- **Güneş ağırlığı:** Tam toplama 2400 + 600 = **3000 puan** getirir; bu, hız bonusunun tamamından (2400) daha değerlidir. Yani "hızlı ama eksik" oynamak, "biraz yavaş ama tam" oynamaktan daha az kazandırır.
- **No-Death Bonus (250):** Küçük ama anlamlı bir teşvik; ölüm cezasından kaçınmayı ödüllendirir.

### 3.3 Sayısal örnekler

| Senaryo | Base | Hız | Güneş | All-Suns | No-Death | Ceza | **Toplam** |
|---|---|---|---|---|---|---|---|
| **30 sn, 0 güneş, ölümsüz** | 1000 | 2400 − 600 = **1800** | 0 | 0 | 250 | 0 | **3050** |
| **45 sn, tüm güneşler, ölümsüz** | 1000 | 2400 − 900 = **1500** | 2400 | 600 | 250 | 0 | **5750** |
| **38 sn, tüm güneşler, ölümsüz** | 1000 | 2400 − 760 = **1640** | 2400 | 600 | 250 | 0 | **5890** |

**Yorum:**
- 30 sn'lik boş bir tur (3050) ile 45 sn'lik kusursuz bir tur (5750) arasında **2700 puan** fark var — toplama belirgin şekilde ödüllendiriliyor.
- 38 sn'lik kusursuz tur (5890), 45 sn'lik kusursuz turdan **140 puan** daha yüksek. Yani 7 saniyelik hız farkı ≈ 140 puan; hız önemli ama tek başına belirleyici değil.
- 30 sn'de tüm güneşleri toplayan bir oyuncu teorik olarak **1000 + 1800 + 2400 + 600 + 250 = 6050** puana ulaşır — bu, mevcut örneklerin en yükseğidir ve "hızlı + tam" oynamanın ödülüdür.

---

## 4. Player DisplayName Akışı

Ham PlayFab **Entity ID (GUID)** hiçbir zaman oyuncuya gösterilmez. Görünen ad tamamen `DisplayName` üzerinden yönetilir.

### 4.1 İlk açılış (First-Launch Modal)

1. Oyuncu ilk kez oyunu açtığında, `DisplayName` boşsa **modal** açılır.
2. Oyuncu adını girer → **Onayla**.
3. İstemci, PlayFab `UpdateUserTitleDisplayName` çağrısını yapar.
4. Başarılı yanıtta ad yerel olarak cache'lenir ve modal bir daha gösterilmez.

> Modal **kapatılamaz** (dismiss edilemez) — oyuncu geçerli bir ad girmeden oyuna devam edemez. Bu, leaderboard'da "Player_1234" gibi anlamsız kayıtları önler.

### 4.2 Ana menüde düzenleme

- **MainMenu → Profil / Ayarlar** ekranında mevcut `DisplayName` gösterilir.
- **Düzenle** butonu aynı doğrulama kurallarıyla yeni adı alır ve tekrar `UpdateUserTitleDisplayName` çağırır.
- Başarılı güncelleme sonrası yerel cache ve UI anında yenilenir.

### 4.3 Kurallar ve doğrulama

| Kural | Değer |
|---|---|
| Uzunluk | 3–16 karakter |
| İzin verilen karakterler | Harf, rakam, `_` (boşluk ve özel karakter yok) |
| Boş / sadece boşluk | Reddedilir |
| Yasaklı içerik | Küfür/uygunsuz kelime filtresi (istemci + PlayFab tarafı) |

### 4.4 Hata durumları

- **`DisplayNameNotAllowed`** → kullanıcıya "Bu ad kullanılamaz" mesajı gösterilir, modal açık kalır.
- **`NameNotAvailable`** → "Bu ad zaten alınmış" mesajı.
- **Ağ hatası** → "Bağlantı hatası, tekrar deneyin" + retry butonu. Ad **yerel olarak kaydedilmez**; başarılı yanıt gelene kadar tekrar denenir.

### 4.5 Leaderboard gösterimi

- Leaderboard satırlarında **yalnızca `DisplayName`** gösterilir.
- `DisplayName` boş dönerse (nadir durum: PlayFab gecikmesi) satırda `"Oyuncu"` placeholder'ı gösterilir — **asla** Entity ID gösterilmez.
- Worker yanıtı `DisplayName` alanını döndürür; istemci bu alanı olduğu gibi kullanır.

---

## 5. Hızlı Kontrol Listesi

- [ ] `Overall_Time` istatistiği `Min` / `Manual` olarak oluşturuldu.
- [ ] `Level_01_Time` … `Level_12_Time` istatistikleri `Min` / `Manual` (cezalı süre gönderilir).
- [ ] Worker kodu güncellendi ve yeniden deploy edildi (`Overall_Time` + `overallTimeMs`).
- [ ] (Opsiyonel) `Level_01_Score` … `Level_12_Score` oluşturuldu.
- [ ] `parkour-score-api` Worker deploy edildi.
- [ ] `PLAYFAB_TITLE_ID` + `PLAYFAB_SECRET_KEY` (Secret) tanımlı ve yeniden deploy edildi.
- [ ] Worker loglarında auth hatası yok.
- [ ] Unity `WorkerUrl` doğru Worker URL'sine işaret ediyor.
- [ ] İlk açılışta DisplayName modal'ı çalışıyor, MainMenu'den düzenlenebiliyor.
- [ ] Leaderboard'da ham Entity GUID görünmüyor.

---

### Notlar / Doğrulanması Gerekenler

- **Death Penalty** miktarı ve cap değeri bu rehberde sembolik bırakılmıştır; kesin değerler `worker_overall_score.js` içindeki sabitlerle **birebir** eşleşmelidir. Kod ile rehber arasında fark varsa kod esas alınır.
- PlayFab arayüzü zaman zaman "Statistics" ve "Leaderboards" sekmelerini birleştirir; menü adı değişse de `Aggregation = Max`, `Reset = Manual` ayarları aynı yerdedir.