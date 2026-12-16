# Bazde-Game

Unity 6 (`6000.6.9f1`, URP) ile geliştirilen 3D mobil & PC parkur oyunu projesi (**Güncel Sürüm: `v0.7.3`**).

---

## Kurulum ve Projeyi Açma (Ekip İçin Adım Adım)

### 1. Gereksinimler
- **Unity Hub** (güncel sürüm)
- **Unity Editor `6000.6.9f1`** (Unity 6)
  > Başka bir Unity sürümüyle açılırsa paket veya sahne uyumluluk sorunları çıkabilir. Unity Hub üzerinden tam olarak `6000.6.9f1` sürümünü kurun.
- **Git** (veya GitHub Desktop / ZIP indirme)

### 2. Projeyi İndirme
```bash
git clone https://github.com/Ryzgar73k/Bazde-Game.git
```

### 3. Unity Hub'a Ekleme ve İlk Açılış
1. **Unity Hub**'ı açın ve **Add > Add project from disk** ile `Bazde-Game` klasörünü seçin.
2. Unity sürümü olarak **`6000.6.9f1`** seçili olduğundan emin olup projeyi açın.
3. `Library/` klasörü depoda tutulmadığı için ilk açılışta paket ve varlık derlemesi **2–5 dakika** sürebilir.
4. Başlangıç sahnesi: **`Assets/Scenes/MainMenu.unity`** *(Build Settings index 0)*.

---

## Kontroller

| Platform | Hareket / Koşma | Zıplama | Kamera |
|---|---|---|---|
| **PC (Klavye + Fare)** | `W A S D` + `Sol Shift` (koşma) | `Space` (kısa/uzun basış = değişken yükseklik) | Fare (`ESC`: imleci açar) |
| **Gamepad** | Sol Analog (`0..0.55` yürüme → `0.55..1.0` koşma) | Güney Tuşu (`A` / `X`) | Sağ Analog |
| **Mobil / Dokunmatik** | Sol alt **Dinamik** veya **Sabit** analog joystick (`ControlSettings`) | **Tek Zıplama Tuşu** (kısa/uzun basış) veya **İki Zıplama Tuşu** (Küçük + Büyük) | **Otomatik** (`CourseCameraRoute`) veya **Manuel** (sağ alan sürükleme) |

---

## Sahne ve Sistem Mimarisi (`v0.7.3`)

- **Tam Sahne Akışı (`Assets/Scenes/`):**
  - **`MainMenu.unity`:** Zagros kaya platosu üzerinde 3D `BazdeHero` vitrini, karaktere tıklayınca/dokununca tekrar el sallama (`Wave`), sis-bağımsız 21 ışınlı güneş (`SkySunUnlitNoFog`), karakteri takip eden oyuncu isim etiketi, uçan kuşlar ve çift dokunuşlu çıkış sekansı (1. basışta zemin + karakter senkron titremesi & `Panic`, 2. basışta `SweepFall` ile düşüş).
  - **`Tutorial.unity`:** Dümdüz `+Z` parkur akışı, stilize köpüklü URP su, kutusuz büyük yüksek kontrastlı 6 aşamalı öğretici, butonlarla uyumlu **tam dairesel SDF spotlight** (`TutorialCircleSpotlight.shader`), görüşü kapatmayan zemine yapışık 11 noktalı altın hedef halkası (`TutorialGroundRing`) ve gerçek girdi doğrulamalı aşama geçişleri.
  - **`Level1`–`Level12`:** Tamamı stilize köpüklü URP su (`Bazde/StylizedWaterVariants`) ile Zagros dağları biyomları, Ay kraterleri düşük yerçekimi bölümü (`Level9`, 11 sn köprü süresi) ve Newroz finali (`NewrozBoostGate` URP parçacıkları, 21 ışınlı güneş, `NewrozFireworksFinale`).
  - **`Sandbox.unity`:** Tüm engel türlerini ve respawn/ragdoll mekaniklerini hızlı test etmek için bağımsız test sahnesi.
- **Fizik, Etkileşim & Oyun Hissi ("Juice"):**
  - **Karakter & Ragdoll (`PlayerController`, `FootIK`):** 52 kemikli low-poly `BazdeHero`, `coyoteTime`, `jumpBuffer`, senkronize kenar tırmanma (`Auto Ledge Mantle` → `Locomotion` anlık geçiş), düşme/engel temasında ragdoll + garanti respawn failsafe, dönen silindir çarpma *pulse* efekti.
  - **Konveyör Bant (`ConveyorBelt` + `ConveyorMeshPalette`):** `CourseCameraRoute` üzerinden parkur yönüne göre ileri itenler kesin **yeşil**, geri itenler kesin **kırmızı** gövde; koyu kayan bant + beyaz oklar ve kenardan temiz düşüş için kırpılmış solid collider.
  - **Standart Boost Çemberleri (`NewrozBoostGate`):** Tüm dik ve eğimli (`hoop_*`, `hoop_angled_*`) çemberlere çalışma anında otomatik bağlanan 16 segmentli gövde collider, yalnızca iç delik tetikleyicisi ve URP kıvılcım patlaması.
  - **Zemin Engelleri & Halat Ağı:** `PressureButton`, `RotatingHazard` (testere), `TimedSpikeTrap` solid collider & `FootIK` desteği; `RopeNetPlatform` elastik görsel esneme; `ActivatedBridge` & `BlinkingPlatform` düşmeden/kaybolmadan önce uyarı titremesi; kararlı `Checkpoint` / `RespawnManager`.
- **Skor, Kayıt ve Liderlik Tablosu:**
  - `SaveManager` (JSON yerel kayıt: kilitli bölümler, en iyi süreler, toplanan güneşler, genel toplam süre) ve `ScoreCalculator` (eksik güneş başına +10 sn cezalı, süre + toplanan güneş dengeli puanlama formülü).
- **Android Build (`v0.7.3`):** `com.bazde.parkur`, `bundleVersion: 0.7.3`, `AndroidBundleVersionCode: 7`, `IL2CPP` + `ARM64`, `CompressWithLz4HC`, `ManagedStrippingLevel.Medium`, GitHub Releases (`v0.7.3` APK).

---

## Proje Rehberleri ve Ekip İş Bölümü

| Dosya | Kapsam | Durum / Sorumlu |
|---|---|---|
| [`AUDIO_ASSET_GUIDE.md`](AUDIO_ASSET_GUIDE.md) | Tüm SFX ve müzik dosyaları için detaylı süre, format ve çeşitlendirme listesi (`GameAudioManager` altyapısı hazır) | **Sıradaki Görev** — Ses varlıklarının hazırlanıp eklenmesi |
| [`PLAYFAB_WORKER_GUIDE.md`](PLAYFAB_WORKER_GUIDE.md) & [`Tools/CloudflareWorker/worker_overall_score.js`](Tools/CloudflareWorker/worker_overall_score.js) | PlayFab `Overall_Time` (toplam süre) & oyuncu adı liderlik tablosu Cloudflare Worker entegrasyonu | **Sıradaki Görev (Diğer ekip üyesi)** — Kurulum ve doğrulama |
| [`LEVEL_AUDIT_REPORT.md`](LEVEL_AUDIT_REPORT.md) | 13 sahnenin mantık ve yerleşim denetim raporu | **Tamamlandı** (`Level5` `Gunes_11` düzeltildi; 13/13 sahne temiz) |
| [`EVOLUTION_VIDEO_GUIDE.md`](EVOLUTION_VIDEO_GUIDE.md) | 9 GitHub kilometre taşından sabit açılı 1080p gelişim videosu & tüm bölümler tanıtım klibi | **Tamamlandı** (`EvolutionCaptureTool.cs` + `Tools/EvolutionVideo/`) |

---

## Yol Haritası

### Tamamlanan Fazlar
- [x] **Faz 1 (`v0.1.0`):** KayKit `Level1`–`Level4`, temel hareket/zıplama, Foot/Hand IK ve ilk Android APK (PR `#2`)
- [x] **Faz 2 (`v0.2.0`):** `BazdeHero` 52 kemikli karakter, `Level5`–`Level10`, 21 ışınlı güneş, 3 katmanlı su sıçraması ve `ThirdPersonCamera v3` (PR `#6`)
- [x] **Faz 3 (`v0.7.0`–`v0.7.3`):**
  - [x] **Ana Menü, Pause, Ayarlar & Seviye Seçimi:** 12 bölüm + Tutorial + Sandbox, Zagros 3D ana menü, karaktere tıklayınca el sallama, `Panic` + `SweepFall` çıkış sekansı, JSON kayıt (`SaveManager`)
  - [x] **Kürdistan Güneşi & Overall Score Formülü:** Tüm bölümlerde tek tür 21 ışınlı güneş, `Level5` `Gunes_11` yerleşim düzeltmesi, süre/güneş dengeli overall skor hesaplama ve uçuşlu HUD toplama animasyonu
  - [x] **Tutorial & UI Yenilemesi:** Dümdüz `+Z` Tutorial, büyük kutusuz başlıklar, dairesel SDF spotlight, 11 noktalı zemin hedef halkası
  - [x] **Fizik, Collider, Ragdoll, Mantle & Juice:** Konveyör bant yeşil/kırmızı yön renkleri + kenar düşüşü, standart boost halkaları + URP parçacıkları, düğme/testere/diken/halat ağı etkileşimleri, `Level9` Ay köprü süresi (11 sn), senkronize kenar tırmanma, ragdoll respawn garantisi ve checkpoint kararlılığı
  - [x] **Stilize URP Su & Gelişim Videoları:** Tüm 14 sulu sahnede (`MainMenu`, `Tutorial`, `Level1`–`Level12`) köpüklü stilize su, 9 kilometre taşı gelişim videosu ve tüm bölümler tanıtım klibi

### Sıradaki Görevler
- [ ] **Ses Efektleri ve Müzik Varlıkları (`AUDIO_ASSET_GUIDE.md`):** Hazır `GameAudioManager` altyapısına SFX ve müzik dosyalarının eklenmesi
- [ ] **PlayFab Overall Score Worker (`PLAYFAB_WORKER_GUIDE.md`):** Cloudflare Worker dağıtımı ve liderlik tablosu doğrulaması *(diğer ekip üyesi)*
