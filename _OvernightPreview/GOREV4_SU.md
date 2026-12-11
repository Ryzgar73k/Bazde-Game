# Görev 4 — Su Varyasyonları (5 adet)

## Yaklaşım

Tek shader (`Assets/_Overnight/Water/StylizedWaterVariants.shader`), beş davranış profili.
Biyom paleti (deep/shallow/foam/fresnel/spec renkleri) **korunur**, varyant ona göre modüle eder.
Eski `StylizedWavySea.shader` silinmedi (geri dönüş için yerinde duruyor).

### Varyantlar

| Varyant | Bölümler | Dalga | Köpük | Özel |
|---|---|---|---|---|
| **Var01 Sakin** | L1, L12 | amp 0.80, chop 0.05 | eşik 0.88, yoğunluk 0.55 | yüksek parıltı (1.20), yumuşak sinus |
| **Var02 Kıyı Köpüğü** | L2, L10 | amp 1.15, chop 0.20 | eşik 0.84, yoğunluk 1.15 | **depth**: kıyı/sütun dibinde köpük bandı |
| **Var03 Derin Lagün** | L5, L6, L8 | amp 0.60, chop 0.12 | eşik 0.93, yoğunluk 0.35 | **depth**: derinlik ton geçişi + sığ suda parıltı |
| **Var04 Fırtına** | L3, L4 | amp 1.55, chop 0.90 | eşik 0.64, yoğunluk 1.55 | dik tepeli trokoidal dalga, düşük spec (38) → geniş parlama |
| **Var05 Kristal** | L7, L9, L11 | amp 0.42, chop 0.02 | eşik 0.95, yoğunluk 0.15 | buzlu cam paleti, yüksek parıltı (2.60), dar spec (150) |

### Depth maliyeti (gereksinim)

- **Yalnızca Var02 ve Var03** `_WATER_DEPTH_FX` shader feature'ını açar.
- Var01, Var04, Var05'te depth kodu **derlenmez** (`#pragma shader_feature_local`).
- Ölçüldü: `L1/L3/L4/L7/L9/L11/L12 → depthKw=False`, `L2/L5/L6/L8/L10 → depthKw=True`.
- `Mobile_RPAsset` içinde `m_RequireDepthTexture` **0 → 1** yapıldı (mobilde depth kullanan
  sahneler var). PC zaten açıktı. Bu, mobilde tam ekran depth kopyası demek → maliyet raporda.

**Önemli teknik bulgu:** URP'de depth texture **opak geçişten sonra** kopyalanır. Su opak
kuyrukta çizilip kendi derinliğini yazınca `SampleSceneDepth` kendi derinliğini okur ve
`waterDepth ≈ 0` çıkar (ilk denemede köpük hiç görünmedi — ekran görüntüsüyle tespit edildi).
Çözüm: depth kullanan iki varyant **transparent kuyruğa (3000)** alındı ve `_ZWriteMode = 0`
yapıldı (materyal `[Enum]` property'si shader'da `ZWrite [_ZWriteMode]` olarak bağlı).
Diğer üç varyant opak (2000, ZWrite On) kalır.

## Kullanım

`Tools/Parkur/Su - Varyasyon Kurulumu` — bölüm→varyant eşlemesini uygular, palette dokunmadan
profilleri yazar, gerekliyse depth texture'ı açar.
`Tools/Parkur/Su - Varyasyonlari Dogrula` — her materyalin shader/kw/amp/chop/köpük değerlerini
ve her iki RP asset'inin depth durumunu loglar.

Bölüm→varyant eşlemesi kodda tek yerde (`LevelVariantMap`) — değiştirmek için sadece o sözlük.

## Ölçümler (Play Mode)

| | Değer |
|---|---|
| Su mesh vertex | 2401 (değişmedi — geometri aynı) |
| Level2 FPS (Editor, Mobile renderer) | 307 |
| Derleme hatası | 0 |
| Runtime hata (tüm 5 sahne) | 0 |
| Depth texture (mobile / PC) | True / True |

## Ayar paneli taşma düzeltmesi (settings_ui.png doğrulaması)

`settings_ui.png` ilk denemede **KAPAT butonunu ekranın altında kesiyordu** (4:3'e yakın
1087x404 oyun görünümünde kart 1060 birim yüksekliğiyle sığmıyordu). Çözüm:

`Assets/Scripts/UI/SettingsPanelFit.cs` (yeni) — kartı overlay'e sığdırmak için gerekirse
**eşit oranlı** küçültür (yalnız yükseklik yetmiyorsa). `SettingsPanelUI` bu bileşeni overlay'e
ekler. Yükseklik artırıldı ve KAMERA satırı eklendi; taşma artık yok.

Ölçülen (Dünya uzayı, tüm 20 yazı kart sınırı içinde = `True`):

| Ekran (birim) | Ölçek | Etkin kart | Sığar |
|---|---|---|---|
| 2362×878 (gerçek oyun görünümü) | 0.806 | 838×854 | ✔ |
| 1600×1200 | 1.000 | 1040×1060 | ✔ |
| 1000×1000 | 0.921 | 958×976 | ✔ |
| 900×1600 (dikey) | 0.842 | 876×893 | ✔ |
| 3840×1080 (ultra geniş) | 0.996 | 1036×1056 | ✔ |

## Görseller

| Dosya | İçerik |
|---|---|
| `_OvernightPreview/water_var01_calm.png` | Var01 sakin, geniş turkuaz düzlem |
| `_OvernightPreview/water_var02_shore.png` | Var02 kıyı köpüğü, sütun diplerinde beyaz bantlar |
| `_OvernightPreview/water_var03_lagoon.png` | Var03 derin lagün, doygun mavi |
| `_OvernightPreview/water_var04_storm.png` | Var04 fırtına, dik tepeli beyaz köpüklü dalgalar |
| `_OvernightPreview/water_var05_crystal.png` | Var05 kristal, buzlu soluk mavi |
| `_OvernightPreview/water_ingame_level2.png` | Level2 oyun içi, köpük sütun diplerinde |
| `_OvernightPreview/water_depth_probe.png` | Depth yolu testi (kopük zorlanmış) |

## Sınırlama / not

- Var02/Var03 transparent kuyrukta: su yüzeyi opak görünür (alpha 1) ama depth yazmaz.
  Sudaki diğer transparent nesneler (parçacık) suyun arkasında kalırsa sıralama değişebilir.
  Mevcut sahnelerde su üstünde transparent parçacık yok, sorun gözlenmedi.
- Mobilde depth texture açık olması tüm sahnelerde tam ekran depth kopyası maliyeti getirir
  (depth kullanmayan sahnelerde de). Alternatif: depth'i yalnızca L2/L5/L6/L8/L10 için açan
  ayrı bir kalite seviyesi. Bu, RP asset bölünmesi gerektirir; kapsam dışı bırakıldı.
- Var04'ün "dik tepeli" dalgası yüksek amplitüdde platformlara yakın yerde geometri
  kesişimi gösterebilir; `_WaveAmplitude` materyalden düşürülebilir.

## Geri alma

- Eski görünüm: materyale `Bazde/StylizedWavySea` shader'ını geri ata (eski shader dosyası duruyor),
  `_WATER_DEPTH_FX` kapat, queue'yu 2000 yap.
- Toplu geri alma: `git checkout <onceki> -- Assets/Environment/Generated/Materials/Biome_L*_Surface.mat`.
- Mobile depth texture'ı kapatmak: `Mobile_RPAsset` > `m_RequireDepthTexture = 0`
  (bu durumda Var02/Var03 kıyı köpüğü/derinlik tonu çalışmaz, düz renk gösterir).
