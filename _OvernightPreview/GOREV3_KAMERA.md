# Görev 3 — Kamera: Otomatik Rota + Duvar Arkası Görünürlük

## A) Otomatik rota takibi

`Assets/_Overnight/Camera/LevelCameraRoute.cs` (yeni)
- Bölüm akışından üretilen sabit waypoint listesi + oyuncunun gerçek yürüyüşünün
  çalışma zamanı kaydı (256 nokta, 1.5 m aralık).
- `TryGetYaw(dünyaNoktası)` → en yakın segmentin ileri yönünü ±6 m penceresiyle örnekleyip
  yaw döndürür. Rota 18 m'den uzaksa `false` (kamera o zaman gerçek hareket yönünü kullanır).

`ThirdPersonCamera.cs` (değişti)
- Yeni alanlar: `autoFollowRoute`, `routeAlignSpeed = 2.2`, `manualOverrideHold = 2.0`,
  `routeMinMoveSpeed = 0.8`, `route` referansı, `visibilityMode`.
- `LateUpdate` içinde: oyuncu `routeMinMoveSpeed` üstünde hareket ediyorsa kamera yaw'ı rota
  teğetine üstel yumuşatmayla hizalanır.
- Elle bakış girdisi geldiğinde `manualOverrideTimer = 2.0` → o süre boyunca rota hizalaması
  devre dışı, sonra yumuşakça geri döner (oyuncu kontrolü her zaman öncelikli).
- `ControlSettings.CameraMode` (`AutoFollow` / `Manual`) ayar panelinden seçilebilir, kalıcı.
- Fall-watch, victory orbit, trauma shake, duvar çarpışması (`SphereCastNonAlloc`) **aynı kaldı**.

`Assets/_Overnight/Camera/Editor/BazdeCameraSetup.cs` (yeni)
- `Tools/Parkur/Kamera - Rota ve Duvar Arkası Kurulumu`
- 13 sahneye `LevelCameraRoute` ekler, waypoint'leri `defaultSpawnPoint → checkpoint
  (checkpointIndex sırası) → LevelGoal` zincirinden üretir, 1.5 m'den yakın noktaları birleştirir.
- Ölçülen: Tutorial 3, Level1 5, Level2 5, Level3–9 altışar, Level10/11 5, Level12 7 nokta.

Ölçüm (Level1, Play Mode):

| Test | Sonuç |
|---|---|
| `TryGetYaw(nokta0)` | 0.0° (beklenen 0.0°) |
| `TryGetYaw(orta)` | 0.0° |
| p0→p1 sonrası kamera yaw | -0.4° (hedef 0°) |
| p1→p2 sonrası `targetYaw` | **-92.0°** (rota -92.7°) |
| `Manual` modda p1→p2 | `targetYaw` 0.0° — rota devre dışı, doğrulandı |
| Elle bakış → `manualTimer` | 1.99 sn, 1.5 sn sonra 1.75, 3.3 sn sonra 1.46 (düşüyor) |

## B) Duvar arkası görünürlük

**Yaklaşım:** Fullscreen pass **yok**. İki adet URP `Render Objects` feature'ı,
`ZTest Greater` siluet shader'ıyla. Yalnızca duvarla örtüşen pikseller çizilir.

`Assets/_Overnight/Camera/PlayerSilhouette.shader`
- URP/HLSL, `"RenderPipeline" = "UniversalPipeline"`, `Core.hlsl`.
- `ZTest Greater`, `ZWrite Off`, `Cull Back`, `Offset -1,-1`.
- Rim aydınlatmalı düz renk (`_Color` varsayılan altın) → low-poly oyunun paletine uyar.
- `_Dither = 1` → 4x4 Bayer siparişli tarama; `_DitherCoverage` (varsayılan 0.72) yoğunluk.
- 3 katman: düz siluet (Var01), tarama silueti (Var02).

`Assets/_Overnight/Camera/PlayerVisibilityController.cs`
- İki `RenderObjects` feature'ını çalışma anında bulup açar/kapatır.
- `Apply(mode, occluded)` — **occluded=false ise tamamen kapatır.** Bu kritik: aksi hâlde
  karakter kendi gövdesinin arkasında kalan kolu "duvar arkası" sayılıp altın çizgi oluyordu.
  İlk denemede tam bu hata görüldü ve görselle tespit edildi, sonra düzeltildi.

`ThirdPersonCamera.DetectPlayerOcclusion`
- Kameradan oyuncu pivotuna `SphereCastNonAlloc` (kamera yarıçapı × 0.9).
- Oyuncunun kendi collider'ları, trigger'lar ve kamera kendisi atlanır.

**Modlar** (`visibilityMode`): `Off` / `Silhouette` / `Dither` / `Both`
- `Both` seçilince yalnızca düz siluet çizilir (aynı pikselleri iki kez çizmemek için).
- `Silhouette` varsayılan.

**Katman:** Yeni `PlayerSilhouette` katmanı (index 6). 13 sahnede 13 oyuncu renderer'ı
bu katmana taşındı. Render feature'lar yalnızca bu katmanı filtreliyor.

**Renderer'lar:** İki feature (`Bazde Player Silhouette`, `Bazde Player Silhouette Dither`)
**hem `PC_Renderer.asset` hem `Mobile_Renderer.asset`** içine eklendi. Depth Texture
gerektirmiyorlar (siluet shader'ı depth buffer'ı yalnızca test için kullanıyor).

## Görseller

| Dosya | İçerik |
|---|---|
| `_OvernightPreview/camera_route_ingame.png` | Rota kamerası, açık alanda normal oyun karesi (siluet yok — doğru) |
| `_OvernightPreview/camera_seethrough.png` | Duvar arkasında altın siluet (Mod 1) |
| `_OvernightPreview/camera_seethrough_dither.png` | Duvar arkasında 4x4 tarama silueti (Mod 2) |
| `_OvernightPreview/settings_ui.png` | Ayar paneli — ZIPLAMA / JOYSTICK / KAMERA satırları sığıyor |

## Sınırlama / not

- Bu görevde oyuncu kendi bacağını siluet olarak çizme hatası **bulundu ve düzeltildi**
  (occlusion testi). Fotoğrafta rapor edilenden farklı bir durum: mod açıkken bile siluet
  yalnızca engel varken çiziliyor, normal oyunda hiç görünmüyor.
- Siluet tek renk olduğu için karakterin kıyafet detayı görünmez. Amaç "nerede olduğunu gör",
  bu yüzden bilinçli tercih.
- Dither modu 1 piksel desenli; 720p'de okunaklı, çok küçük ekranlarda ince kalabilir.
  `_DitherScale` materyalden büyütülebilir.

## Geri alma

- Modu kapatmak: kamera Inspector'ında `visibilityMode = Off`.
- Rota takibini kapatmak: `autoFollowRoute = false` veya Ayar > KAMERA > MANUEL.
- Feature'ları tamamen kaldırmak: `PC_Renderer.asset` / `Mobile_Renderer.asset` içinden
  "Bazde Player Silhouette*" feature'larını sil (elle) — kod bunları bulamazsa sessizce atlar.
- Katmanı geri almak: oyuncu renderer'larını `Default` katmanına al, feature'ları sil.
