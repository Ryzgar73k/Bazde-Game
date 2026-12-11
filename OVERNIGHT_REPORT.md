# Gece Otonom Geliştirme Raporu — Bazde-Game

Tarih: 2026-12-11
Dal: `overnight/deepseek-run` (başlangıç `dc00e8e`, etiket `backup/pre-overnight`)
`main` dalına dokunulmadı, `git push` yapılmadı. Tüm commit'ler lokal.

## Özet

| # | Görev | Durum | Commit |
|---|---|---|---|
| 1 | Zıplama modları (tek buton / iki buton) | BAŞARILI | `0464821` |
| 2 | Joystick modları (sabit / dinamik) | BAŞARILI | `8015597` |
| 3 | Kamera rotası + duvar arkası görünürlük | BAŞARILI | `47d8c28` |
| 4 | Su varyasyonları (5 profil) + ayar paneli taşması | BAŞARILI | `22f7655` |
| 5 | Ses çift kopya temizliği + ortam ambiyansı | BAŞARILI | `1b3ce39` |
| 6 | Çevre: yer foliyajı + canlı kuş sürüsü | BAŞARILI | `0e0af42` |

Her görev ayrı ayrı doğrulama kapısından geçti: **0 derleme hatası**, Play Mode'da **0 yeni
runtime hata**, görsel görevlerde ekran görüntüsü + vision + sayısal kontrol.

---

## Görev 1 — Zıplama modları

- Tek buton: basınca anında kalkış, erken bırakmada dikey hız `jumpCutHeightRatio`
  eşiğine kırpılır (charge yok).
- İki buton: ayrı kısa/tam zıplama tuşları.
- Seçim `ControlSettings` + PlayerPrefs ile kalıcı; ayar panelinden değiştirilebilir.
- Doğrulama: Play Mode'da iki mod da kalkış yüksekliği/zaman ölçümüyle test edildi, 0 hata.

## Görev 2 — Joystick modları

- Sabit joystick **varsayılan**, dinamik (dokunduğun yerde doğan) **opsiyonel**.
- Aynı `ControlSettings`/PlayerPrefs yolu; UI geçişi anında etkin.
- Görsel: `controls_ui.png`, `controls_single_button.png`.

## Görev 3 — Kamera rotası + duvar arkası görünürlük

- `LevelCameraRoute.cs`: bölüm akışından waypoint listesi + oyuncunun gerçek yürüyüşünden
  256 noktalık rota; yaw'ı ±6 m penceresiyle örnekler.
- `ThirdPersonCamera.cs`: hız > 0.8 iken yaw rotaya yumuşak hizalanır; elle bakışta 2 s
  manuel öncelik, sonra dönüş. Fall-watch / victory orbit / trauma shake / duvar çarpışması korundu.
- Duvar arkası: fullscreen pass **yazılmadı**. Render Objects `ZTest Greater` siluet
  (Mod 1) + dither/stipple `clip()` varyantı (Mod 2), ikisi de PC ve Mobile renderer'da.
- 13 sahnede ayarlandı. Görseller: `camera_route_ingame.png`, `camera_seethrough.png`,
  `camera_seethrough_dither.png`.

## Görev 4 — Su varyasyonları

Tek shader (`StylizedWaterVariants.shader`) + 5 materyal profili; biyom paleti korundu,
eski `StylizedWavySea.shader` silinmedi.

| Varyant | Bölümler | Not |
|---|---|---|
| Var01 Sakin | L1, L12 | depth yok |
| Var02 Kıyı Köpüğü | L2, L10 | depth: kıyı köpük bandı |
| Var03 Derin Lagün | L5, L6, L8 | depth: derinlik ton geçişi |
| Var04 Fırtına | L3, L4 | depth yok, trokoidal dalga |
| Var05 Kristal | L7, L9, L11 | depth yok, buzlu cam |

- **Depth yalnız Var02/Var03** (`shader_feature_local`); Var01/Var04/Var05'te depth kodu
  derlenmez. Doğrulandı: depthKw yalnız L2/L5/L6/L8/L10'da True.
- Depth kullanan iki varyant transparent kuyruğa (3000) alındı, `_ZWriteMode=0`; URP depth
  kopyası opak geçişten sonra geldiği için ilk denemede köpük görünmüyordu, bu düzeltildi.
- Mobilde `Mobile_RPAsset.m_RequireDepthTexture = 1` (maliyet: tam ekran depth kopyası,
  yalnız depth kullanan sahnelerde).
- Ayrıca `SettingsPanelUI` taşma düzeltmesi (`SettingsPanelFit`, yükseklik artırıldı):
  `settings_ui.png` ile vision doğrulandı.
- Görseller: `water_var01..05.png`, `water_ingame_level2.png`, `water_depth_probe.png`.

## Görev 5 — Ses

- Kaynak `Assets/Resources/Audio/` (10 klip). `Assets/Audio/` (9 birebir kopya, MD5 aynı,
  0 GUID referansı) silindi. Hiçbir ses kaybolmadı.
- Tüm `Resources.Load` yolları grep ile çıkarıldı; `ProceduralGameAudio` 10 klip,
  `WaterSplashPrefabBuilder` `Audio/fall-2` doğrulandı.
- Ambiyans: gerçek CC0 döngü dosyası indirilemedi (OpenGameArt/Kenney erişilebilir ama
  döngü dosyası HTTP 403). Bu yüzden `ProceduralGameAudio` içinde prosedürel ambiyans
  üretildi; **eski sesler silinmedi**.
- Sahne geçişinde klip yok olma hatası bulundu ve düzeltildi
  (`Keep(ref cache, build)` + `DontUnloadUnusedAsset`). 10/10 klip yüklendi, 0 hata.
- Görsel/ölçüm: `GOREV5_SES.md`.

## Görev 6 — Çevre: foliyaj + kuşlar

- `NatureFoliageScatter.cs`: mevcut dekor etrafına (FirTree, ValleyRock) ve ada halkalarına
  çim tutamı / fidan / küçük taş serper. Zemin yüksekliği raycast; collider yoksa
  `Renderer.bounds.min.y`. Ada halkasında raycast zorunlu + yalnız ada collider'ı → çim
  suya/yola taşmaz, hafif toprağa gömülür, rastgele dönüş + ±8° eğim.
- **Kural uyumu:** kaya/foliyaj için prosedürel mesh YOK. Meshler projede var olan
  BOXOPHOBIC low-poly paketinden (Grass A/B, FirTree A, Rock A) `Mesh` varlığına kopyalandı
  (Z-up düzeltmesi bir kez). Materyallerde `enableInstancing = true`.
- `NatureBirdFlock.cs`: 6 kuş, parkur üstünden 11–20 m, 26–52 m halka, gövde + 2 kanat
  (omuz pivotu), 7.5–11.5 Hz çırpma, 46° genlik, süzülürken genlik düşer, 8° dihedral.
  Kuş başı 27 vertex / 60 üçgen. (Kuş prosedürel mesh'i kural gereği serbest.)
- **Ölçülmüş bulgu:** `Graphics.DrawMeshInstanced` / `RenderMesh` gerçek zamanda çizildi ama
  capture'da görünmedi, frustum culling/ışık kaybı vardı → gerçek GameObject + paylaşımlı
  mesh/materyal'e geçildi, instancing materyalde korundu.
- **Gerçek hata:** domain reload kapalıyken statik `instance` sahneyle uyuşmuyor, çift
  bootstrap oluyordu (`ornek=467` ama `spawned=0`). İki script standart singleton'a geçti;
  `Describe()` sahnedeki gerçek çocuklardan sayar.
- Ölçüm (Level1 / Level2): 426 / 472 örnek (370/410 çim, 19/21 fidan, 37/41 taş, 3/5 atlanan).
  FPS 1280×720 Mobile: foliyaj+kuş açık 242.8, kapalı 330.0 → maliyet ≈ %26 (≈0.37 ms/kare).
  Mobilde yoğunluk otomatik yarıya iner.
- Sahne geçişi Level1 → Level2: tek foliyaj / tek kuş / tek ambiyans örneği, 0 hata.
- **Blender MCP / CC0 paket kullanılmadı** (mevcut paket meshleri yeterliydi). Ücretli
  `generate_3d` / `generate_image` / `generate_video` kullanılmadı.
- Görseller: `env_final_level1.png`, `env_final_level2.png`, `env_foliage_close3.png`,
  `env_bird_close2.png`, `env_birds_level2.png`, `env_before_level1.png`.

---

## Doğrulama kapıları

| Görev | Derleme | Runtime hata | Görsel |
|---|---|---|---|
| 1–2 | 0 | 0 | `controls_ui.png`, `controls_single_button.png` |
| 3 | 0 | 0 | 3 görsel + vision |
| 4 | 0 | 0 | 6 su + `settings_ui.png` |
| 5 | 0 | 0 | `GOREV5_SES.md` (10/10 klip) |
| 6 | 0 | 0 | 6 görsel + vision |

## Bilinen sınırlamalar / sapmalar

- **Caveat — CC0 ses:** gerçek CC0 ambiyans döngüsü indirilemedi (403); prosedürel ambiyans
  kullanıldı, eski sesler silinmedi.
- **Caveat — foliyaj:** paket meshleri düz yeşil poligon; yakın çekimde "tutam" gibi okunur,
  gerçek alpha-kart çim dokusu yok.
- **Caveat — kuş:** dekoratif, çarpışma/oyuncu etkisi yok; uzaktan kanat düzlemi yatay
  olduğu için ince görünebilir (fiziksel olarak doğru).
- **Caveat — `DrawMeshInstanced`:** editor capture'ında çizilmediği için terk edildi; bu bir
  araç sınırı, oyun içinde GameObject sürümü doğru çalışıyor.
- **Denenmemiş:** gerçek cihazda (Android/iOS) performans ölçümü yapılmadı; yalnız editor
  Mobile renderer sayıları var.

## Görsel / rapor envanteri

`Bazde-Game/_OvernightPreview/`:
- `GOREV3_KAMERA.md`, `GOREV4_SU.md`, `GOREV5_SES.md`, `GOREV6_CEVRE.md`
- 6 kamera/su/ayar görseli + 6 çevre görseli (yukarıda listelendi)

## Geri alma

Tüm değişiklikler tek tek commit'lendi; herhangi bir görevi geri almak için ilgili commit'i
`git revert <hash>` ile döndürmek yeterli. Varlıklar yeni klasörlerde
(`Assets/_Overnight/...`), proje varlıklarına (BOXOPHOBIC, eski shader, eski sesler)
dokunulmadı; silinen tek klasör birebir kopya olan `Assets/Audio/` (Commit `1b3ce39`).
Sahne bazlı kapatma: `NatureFoliageScatter` / `NatureBirdFlock` bileşenini kaldırmak yeterli.
