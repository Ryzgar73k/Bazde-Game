# Görev 6 — Çevre: Yer Foliyeji + Canlı Kuş Sürüsü

## Kural uyumu (önemli)

- **Kaya/foliyaj için prosedürel mesh YOK.** Bu görevdeki tüm yer dekoru meshleri projede
  zaten var olan BOXOPHOBIC low-poly paketinden alındı
  (`Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Meshes/LowPoly - Grass A/B.FBX`,
  `FirTree A`, `Rock A`) ve Unity `Mesh` varlıklarına kopyalandı. Yeni geometri üretilmedi.
- **Kuş modeli için C# prosedürel mesh serbest** olduğu için kuş gövdesi/kanatları koddan
  üretildi.
- Ücretli `generate_3d` / `generate_image` / `generate_video` **kullanılmadı**. Blender MCP
  gerekmedi (paket meshleri yeterliydi).

## A) Yer foliyajı (yeni)

`Assets/Scripts/Environment/NatureFoliageScatter.cs` (yeni)

Sahnedeki mevcut dekoru tarar ve çevresine çim tutamı / fidan / küçük taş serper:

- **Çapa noktaları:** `FirTree_*` (yarıçap 4.5 m) ve `ValleyRock_*` (3.4 m) etrafına küme
  şeklinde tutamlar → doğal, düzenli olmayan kümelenme.
- **Ada kenarları:** `StartIsland`, `CheckpointN_Island`, `VictorySummitArena` çevresine
  halka boyunca tutamlar.
- **Zemin yüksekliği:** dağların collider'ı yok (yalnız görsel mesh), bu yüzden yükseklik
  önce `Physics.Raycast` ile, tutmazsa nesnenin kendi `Renderer.bounds.min.y` değeriyle
  belirlenir. Ada halkasında raycast **zorunlu** ve yalnızca ada collider'ı kabul edilir →
  çimen suya ya da parkur yolunun üstüne taşmaz.
- Örnekler hafif toprağa gömülür (−0.12 m), rastgele döndürme + ±8° eğim alır.
- Materyal `enableInstancing = true` → aynı mesh+materyal çifti GPU instancing ile birleşir.

**Önemli tasarım kararı (ölçülmüş):** İlk denemede `Graphics.DrawMeshInstanced` kullanıldı.
Gerçek oyunda çalıştı ama sahne görüntüsünde **hiç görünmedi** (editor önizleme karesinde
enjekte edilen çizim yok) ve frustum dışı culling / ışık almayı da kaybediyordu. Bu yüzden
gerçek `GameObject` + paylaşımlı mesh/materyal'e geçildi; instancing materyal seviyesinde
korunuyor. Görsel doğrulama ancak bu değişiklikten sonra mümkün oldu.

### Ölçüm (Level1 / Level2)

| | Level1 | Level2 |
|---|---|---|
| Toplam örnek | 426 | 472 |
| Çim | 370 | 410 |
| Fidan | 19 | 21 |
| Küçük taş | 37 | 41 |
| Zemin bulunamayıp atlanan | 3 | 5 |

FPS (Mobile renderer, editor, 1280×720):

| Durum | Ort. FPS | p50 | p95 | düşük |
|---|---|---|---|---|
| Foliage + kuş açık (Level2) | 242.8 | 244.9 | 268.5 | 188.3 |
| Foliage + kuş kapalı (Level2) | 330.0 | 329.7 | 391.3 | 203.6 |

→ Foliage + kuş maliyeti ≈ **%26** (≈0.37 ms/kare). Mutlak FPS hâlâ yüksek (243).
Mobilde otomatik olarak yoğunluk yarıya indirilir (`Application.isMobilePlatform`:
`clumpsPerAnchor / 2`, `shoreClumpsPerMeter × 0.5`, `maxInstances / 2`).

## B) Kuş sürüsü (yeni)

`Assets/Scripts/Environment/NatureBirdFlock.cs` (yeni)

- 6 kuş, parkur üst yüksekliğinin 11–20 m üstünde, 26–52 m yarıçaplı halkalarda süzülür.
- Her kuş **gövde + iki kanat** olarak 3 parça; kanatlar omuz pivotundan döner.
- Kanat çırpma: 7.5–11.5 Hz arası hız, 46° genlik; rüzgâr süzülmesi (glide) sırasında genlik
  azalır, kanatlar 8° taban V açısıyla düz kalır. Ölçülen sol kanat açısı 312°–4° arasında
  salınıyor (≈±26°), yani animasyon gerçekten çalışıyor.
- Yön: daireye teğet, `LookRotation` + 16° bank (dönüş eğimi) + hafif yalpa.
- Mesh: kuş başına **27 vertex / 60 üçgen / 3 parça** (gövde kapalı, kanat iki yüzlü).

## C) Bulunan ve düzeltilen gerçek hata

Editor'de Play Mode tekrarlarında `static instance` alanı önceki oturumdan kalıyordu
(domain reload kapalı). İlk tasarım `EnsureExists()` içinde `instance != null` kontrolü
yapıyor ve **hayalet** referansı döndürüyordu; yeni sahne için `Rebuild` hiç çağrılmıyor,
`Describe()` sahnedeki gerçek nesnelerden değil boş `spawned` listesinden okuyordu
(ölçüm: `ornek=467` ama `spawned=0`, `static instance == bulunan: False`).

Düzeltme: standart singleton deseni — `Awake()` içinde çift örnek yok edilir, `instance`
atanır; `EnsureExists()` önce sahnede canlı örnek arar. `Describe()` artık sahnedeki gerçek
çocuklardan sayar. Aynı desen `NatureBirdFlock`'a da uygulandı.

Doğrulama: `foliage=1 kus=1`, `Level1 → Level2` geçişinde yeni örnek sayıları (472 örnek,
6 kuş), tek ambiyans örneği, konsolda **0 hata**.

## Görseller

- `env_before_level1.png` — değişiklik öncesi
- `env_final_level1.png` — Level1 oyun içi (çim ada kenarında, yol temiz)
- `env_final_level2.png` — Level2 oyun içi
- `env_bird_close2.png` — kuş yakın (gövde + iki kanat)
- `env_birds_level2.png` — açık gökyüzünde sürü
- `env_foliage_close3.png` — çim tutamları yakın

## Ölçüm özeti

| | Değer |
|---|---|
| Derleme hatası | 0 |
| Runtime hata (Level1 → Level2, editör) | 0 |
| Prosedürel kaya/foliyaj mesh | 0 (paket meshleri kullanıldı) |
| Foliage örnek (Level1 / Level2) | 426 / 472 |
| Foliage FPS maliyeti | ≈%26 (0.37 ms) |
| Kuş sayısı / kuş başı poligon | 6 / 60 üçgen |
| Kanat animasyonu | ölçüldü, ±26° salınım |

## Sınırlamalar

- Foliage kuş bakışı yakın çekimde "tutam" gibi okunuyor; gerçek çim dokusu (alpha
  kart) yok. Paket meshleri düz yeşil poligon olduğu için yakından stilize görünüyor.
- Ada halkasında bazı noktalar ada collider'ına denk gelmediği için atlandı (Level1'de 3,
  Level2'de 5) — bu istenen davranış (suya taşmaması için).
- Foliage `Update`'te hiçbir iş yapmıyor; tamamen statik. Sahne geçişinde tamamen yeniden
  kurulur (yaklaşık 500 nesne).
- Kuşlar çarpışma yapmaz ve oyuncuyu etkilemez (dekoratif).

## Geri alma

- Foliage'ı kapat: `NatureFoliageScatter` bileşenini sahneden kaldır ya da script'i sil
  (bootstrap kendini oluşturmaz).
- Kuşları kapat: `NatureBirdFlock` aynı şekilde.
- `Assets/_Overnight/Env/` klasörünü ve iki script'i silmek yeterli; proje varlıklarına
  (BOXOPHOBIC paketi) hiç dokunulmadı.
