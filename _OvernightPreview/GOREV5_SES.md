# Görev 5 — Ses: Çift Kopya Temizliği + Ortam Ambiyansı

## A) Çift ses kopyasının teke indirilmesi

Önce grep ile tüm yükleme yolları çıkarıldı:

```
Resources.Load<AudioClip>("Audio/…")  →  Assets/Resources/Audio/…   (tek yol)
```

- `ProceduralGameAudio.cs`: 10 klip (`fall-2, jump, checkp, idare, coin, starter,
  level12final, big-jump, hii, cartoon-hammer`)
- `WaterSplashPrefabBuilder.cs`: `Audio/fall-2`

`Assets/Audio/` klasöründeki 9 dosyanın **tamamı** `Assets/Resources/Audio/` kopyalarıyla
byte-identical (MD5 karşılaştırması: hepsi "AYNI") ve **hiçbir sahne/prefab/asset GUID
referansı yok** (9 GUID tarandı, refs = 0). Bu yüzden ikinci klasör kaldırıldı:

- Silinen: `Assets/Audio/` (9 dosya + .meta)
- Kalan (tek kaynak): `Assets/Resources/Audio/` (10 dosya — `fall-2.mp3` zaten yalnızca burada)
- `Assets/Scripts/Editor/AudioResourceSync.cs` içindeki "Assets/Audio → Resources/Audio
  kopyala" adımı kaldırıldı (kaynak klasör artık yok). Dosyanın **import ayarları** kısmı
  korundu (Vorbis, müzikte CompressedInMemory).

**Hiçbir ses dosyası kaybolmadı** — silinenler yalnızca birebir kopyalardı.

Doğrulama (Play Mode, Level1): 10/10 klip `Resources.Load` ile yüklendi, hepsi `Loaded`,
süreler doğru (0.45–13.80 s).

## B) Ortam ambiyansı (yeni)

Projede sürekli ortam sesi yoktu; yalnızca olay sesleri (zıplama, düşme, checkpoint) vardı.
Deniz/dağ temalı bölümler sessiz kalıyordu.

**CC0 indirme denemesi:** OpenGameArt ve Kenney erişilebilir (HTTP 200), ancak ambiyans
döngüsü dosyası doğrudan indirilemedi (`/sites/default/files/...` → **HTTP 403**).
Engel raporda: döngü sesi için gerçek CC0 dosya indirilemedi.

**Uygulanan çözüm:** `ProceduralGameAudio` içinde prosedürel ambiyans üretimi (lisanssız,
deterministik, depoya byte eklemiyor):

| Klip | Süre | Üretim |
|---|---|---|
| `Proc_WaterAmbience` | 7.36 s | 3 kademeli alçak geçiren gürültü + yavaş kabarma (3 ve 7 döngü/dk) |
| `Proc_WindAmbience` | 8.28 s | alçak uğultu + bant geçiren esinti + 2 ve 5 döngülük gust |

**Dikişsiz döngü:** dairesel çapraz geçiş (circular crossfade) — döngü noktası tamponun içine
taşınır. Ölçüm: su dikiş farkı **0.00013** (komşu örnek ortalaması 0.00327 → 0.04×, duyulmaz);
rüzgar dikişi **0.104** vs yerel komşu ortalaması 0.091 → **1.14×**, yani sıradan bir örnek
adımı kadar (tık yok). İlk uygulamada dikiş 0.263 idi, düzeltildi.

`Assets/Scripts/AmbientSoundscape.cs` (yeni)
- `DontDestroyOnLoad` tek örnek; sahne yüklenince su yüzeyini yeniden bulur.
- Karışım `ComputeTargets(dinleyici)` ile deterministik: su sesi dikey mesafeye
  (4 m tam, 26 m sessiz) ve yatay kaplama alanına bağlı; rüzgar yükseklikle artar.
- Ses seviyesi `GameFeelSettings.EffectiveSfxGain` üzerinden → Ayar > SFX ve sessize alma
  çalışır. Geçişler üstel yumuşatma (2.2/s), ani kesilme yok.

### Ölçülen karışım (Level1, su y = −12.0)

| Dinleyici | su hedefi | rüzgar hedefi | su vol | rüzgar vol |
|---|---|---|---|---|
| Su kenarı (0.5 m) | 1.000 | 0.361 | 0.550 | 0.149 |
| 6 m yukarıda | 0.909 | 0.480 | 0.500 | 0.198 |
| 30 m yukarıda | 0.000 | 1.000 | 0.000 | 0.413 |
| Yatay olarak çok dışarıda | 0.000 | 0.458 | 0.000 | 0.189 |
| Gerçek başlangıç kamerası | 0.514 | 0.669 | 0.283 | 0.276 |

SFX = 0 → su kaynağı hacmi **0.000** (ölçüldü), geri açınca **0.282**'ye döndü.

## C) Bulunan ve düzeltilen gerçek hata

Ambiyans eklendikten sonra **sahne değişiminde sesler kayboldu**. Kök neden:

- Çalışma zamanında `AudioClip.Create` ile üretilen klipler sahne yüklenirken
  `Resources.UnloadUnusedAssets` tarafından yok ediliyor (yalnız static alandan referans
  olduğu için "kullanılmayan" sayılıyor).
- Static alanda **yok edilmiş** bir C# referansı kalıyor. `cache ??= Build()` yalnızca gerçek
  `null`'a baktığı için yok edilmiş klibi "dolu" sanıp döndürüyordu → sessizlik.
  Konsolda bunu `MissingReferenceException: The object of type 'UnityEngine.AudioClip' has
  been destroyed` olarak yakaladım.

Düzeltme: `Keep(ref cache, build)` yardımcısı — Unity'nin `!= null` operatörü yok edilmiş
nesneyi de null saydığı için yeniden üretir, ayrıca `hideFlags = DontUnloadUnusedAsset`
verir. Bu yardımcı **tüm** prosedürel kliplere uygulandı (önceden de aynı riskle maluldü;
`??=` kullanan 11 getter değişti).

Doğrulama: `SceneManager.LoadScene("Level2")` sonrası klip `Proc_WaterAmbience 7.36 s`,
tek `AmbientSoundscape` örneği, su yüzeyi yeniden bulundu, konsolda hata yok.

## Ölçümler

| | Değer |
|---|---|
| Derleme hatası | 0 |
| Runtime hata (Level1 → Level2 → Tutorial geçişi) | 0 |
| `Resources.Load` başarısı | 10/10 |
| Ambiyans örneği (sahne geçişi sonrası) | 1 (kopya yok) |
| Su döngüsü dikişi | 0.04× komşu adım (duyulmaz) |
| Rüzgar döngüsü dikişi | 1.14× komşu adım (tık yok) |
| Ses dosyası sayısı | 19 → 10 (9 kopya kaldırıldı, hiçbiri kaybolmadı) |

## Sınırlama / engeller

- **CC0 ambiyans döngüsü indirilemedi** (OpenGameArt doğrudan dosya isteği HTTP 403).
  Bu yüzden prosedürel üretime geçildi. Engelin çözümü: lisanslı bir döngü `.ogg` dosyası
  `Assets/Resources/Audio/` altına konursa `ProceduralGameAudio`'daki iki getter
  `Resources.Load` ile değiştirilebilir (tek satır).
- Ambiyans prosedürel olduğu için "gerçek kayıt" dokusu yok; kulakla doğrulama yapılmadı,
  yalnızca dalga formu/seviye ölçümleri ve dikiş analizi yapıldı.
- Ambiyans SFX kanalından geçiyor (müzik kanalı değil); SFX kısılınca ambiyans da kısılır.

## Geri alma

- Ambiyansı kapatmak: sahnede/sahnelerde `AmbientSoundscape` bileşenini kaldır, ya da
  `masterLevel = 0`. `AmbientSoundscape.cs` silinirse `RuntimeInitializeOnLoadMethod`
  kendini oluşturmaz.
- Eski klasör yapısına dönmek: `git checkout <onceki> -- Assets/Audio` (dosyalar birebir
  kopyaydı) ve `AudioResourceSync.cs`'in senkron adımını geri al.
