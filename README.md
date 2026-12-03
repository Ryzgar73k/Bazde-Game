# Bazde-Game

Unity 6 (URP) ile geliştirilen 3D parkur oyunu projesi.

---

## Kurulum ve Projeyi Açma (Ekip İçin Adım Adım)

### 1. Gereksinimler
- **Unity Hub** (güncel sürüm)
- **Unity Editor `6000.6.9f1`** (Unity 6)  
  > Başka bir Unity sürümüyle açılırsa paket veya sahne uyumluluk sorunları çıkabilir. Unity Hub üzerinden mümkünse tam olarak `6000.6.9f1` sürümünü kurun.
- **Git** (veya GitHub Desktop / ZIP indirme)

### 2. Projeyi İndirme
Terminal üzerinden klonlamak için:
```bash
git clone https://github.com/Ryzgar73k/Bazde-Game.git
```
Alternatif olarak GitHub sayfasından **Code > Download ZIP** ile indirip klasöre çıkarabilirsiniz.

### 3. Unity Hub'a Ekleme ve İlk Açılış
1. **Unity Hub**'ı açın.
2. **Add > Add project from disk** seçeneğine tıklayın ve indirdiğiniz `Bazde-Game` klasörünü seçin.
3. Unity sürümü olarak **`6000.6.9f1`** seçili olduğundan emin olup projeyi açın.
4. `Library/` klasörü depoda tutulmadığı için ilk açılışta Unity varlıkları ve paketleri yeniden derleyecektir (**2–5 dakika** sürebilir, normaldir).

### 4. Doğru Sahneyi Açma ve KayKit 10-Level Yapısı
Proje açıldığında boş bir sahne gelirse **Project** penceresinden şu sahneyi açın:
- **`Assets/Scenes/Level1.unity`** *(1. bölüm — `Level1..Level10` sahnelerinin tamamı KayKit - Platformer Pack standardında kuruludur ve Build Settings'e kayıtlıdır)*

Üst menüden standart bölümleri ve çevreleri yeniden üretebilirsiniz:
- **`Tools > Parkur > Tum KayKit Levellerini Olustur (1-4)`**
- **`Tools > Parkur > Level 5–10 Sahnesini Olustur`** (ilgili builder menüleri)
- **`Tools > Parkur > Cevreyi Yenile (Tum Leveller 1-10)`**

---

## Kontroller

| Platform | Hareket / Koşma | Zıplama | Kamera | İmleç |
|---|---|---|---|---|
| **PC (Klavye + Fare)** | `W A S D` + `Sol Shift` (basılı tut) | `Space` (kısa/uzun basış = değişken yükseklik) | Fare hareketi | `ESC`: İmleci açar, `Sol Tık`: UI dışı alanda imleci kilitler |
| **Gamepad** | Sol Analog (`0..0.55` Yürüme -> `0.55..1.0` Koşma) | Güney Tuşu (`A` / `X`) | Sağ Analog | - |
| **Mobil / Dokunmatik** | Sol alt tek analog joystick (`0..0.55` Yürüme, `0.55..1.0` Koşma; ayrı `KOŞ` butonu yoktur) | Sağ alt tek büyük `ZIPLA` butonu | Ekranın sağ %60'ı (`LookArea` / `LookPad`, çoklu dokunuş) | UI butonlarına tıklandığında imleç kilitlenmez |

---

## Temel Mekanik ve Sahne Yapısı

- **10 Bölümlü Sahne Akışı (`Assets/Scenes/`):**
  - `Level1` -> `Level2` -> `Level3` -> `Level4` -> `Level5` -> `Level6` -> `Level7` -> `Level8` -> `Level9` -> `Level10` -> `Level1` döngüsü kuruludur.
  - **Level 1–8:** Zagros dağları ve dalgalı deniz biyomları (sabah, öğle, gün batımı, karlı zirveler, altın/kızıl şafak, alacakaranlık, bakır kanyon).
  - **Level 9 (Ay Kraterleri):** Düşük Ay yerçekimi (`gravity = -11.5`, yüksek sıçrayış) ve karanlık krater atmosferi.
  - **Level 10 (Büyük Newroz Finali):** Karanlık gece atmosferinde Kürdistan bayrağı renkli ışıklandırmalar, `NewrozBoostGate` hız çemberleri, üç renkli bayrak köprüsü, 21 ışınlı dev altın güneş anıtı ve `NewrozFireworksFinale` havai fişek gösterisi.
  - **Kurucular & Çevre:** `KayKitLevelKit.cs`, `KayKitLevelsBuilder.cs`, `Level4Builder.cs`–`Level10Builder.cs` ve `KurdistanEnvironmentBuilder.cs` (`L1–L10` biyom prefabları, `SkySun21Rays` 21 ışınlı altın güneş, `HoistableFlag` yakınlık bazlı bayrak çekme).
- **Yeni Parkur & Görsel/Ses Sistemleri:**
  - `BlinkingPlatform.cs` (görünür → yanıp sönme uyarısı → gizli döngülü platform), `ConveyorBelt.cs` (ileri/yana iten konveyör bant), `NewrozBoostGate.cs`, `NewrozFireworksFinale.cs`.
  - **Su Sıçraması & Ölüm Geri Bildirimi:** `DeathFeedbackController.cs` ve `WaterSplashEffect.prefab` (3 katmanlı stilize damlacık/halka/köpük su sıçrama efekti) + `fall-2.mp3` su/boşluk düşme sesi.
- **Karakter (`BazdeHero`) ve Kamera (`PlayerController` v10 / `ThirdPersonCamera` v3):**
  - **BazdeHero (`Assets/Characters/BazdeHero/`):** Mobil optimize low-poly (`6.6K tris`) karakter, 52 kemikli Humanoid rig, gerçek T-pose, parmak rigi ve `FootIK` (`BazdeHeroSetupTool.cs`).
  - **PlayerController.cs:** Alçak kenar ışınlanması temizliği, respawn sırasında yere oturtma ve `Locomotion/Idle` pozu sıfırlama, takla ayak terslenmesi ve kenar zıplaması düşme takılması düzeltmeleri, konveyör entegrasyonu, `coyoteTime` / `jumpBuffer` ve otomatik kenar tırmanma (`Auto Ledge Mantle` + el IK).
  - **ThirdPersonCamera.cs (v3):** Yakın ve dinamik takip (`distance = 2.4`, `height = 0.9`), DPI ölçekli bakış hassasiyeti (`0.135` yatay / `0.105` dikey) ve duvar çarpışma önleme.
- **Diğer Çekirdek Bileşenler:** `Checkpoint`, `RespawnManager`, `MovingPlatform`, `KillZone`, `LevelGoal`, `VictoryUI`, `LevelHUD`, `PressureButton`, `ActivatedBridge`, `TimedSpikeTrap`, `RotatingHazard`, `TrampolinePad`, `ContinuousRotator`, `RotatingCylinderObstacle`, `MobileControlsUI`, `ProceduralGameAudio`.
- **Android / Release (`v0.2.0`):** `com.bazde.parkur`, `bundleVersion: 0.2.0`, `AndroidBundleVersionCode: 2`, yatay (*Landscape*) kilitli, `IL2CPP` + `ARM64`, Android API 26+, `Mobile_RPAsset`, GitHub Releases (`v0.2.0` APK).

---

## Animasyon Seti (`BazdeHero` + `HumanM` + `Mixamo`)

`PlayerAnimatorController.controller` 9 durumlu (`Locomotion`, `JumpUp`, `RunJump`, `InAir`, `FallLoop`, `Bounce`, `BounceTwist`, `Land`, `Mantle`) yapıda kuruludur; `AnimationSetupTool.cs` ve `BazdeHeroSetupTool.cs` klipleri ve 52 kemikli Humanoid rigi otomatik bağlar.

- [x] **Locomotion (`HumanM` BlendTree):** `Idle01` (`0`) -> `Walk01_Forward` -> `Run01_Forward` -> `Sprint01_Forward`
- [x] **`JumpUp` & `RunJump` (`BM_JumpAir_Clean.anim`):** Kırpılmış temiz zıplama klibi
- [x] **`Land` (`BM_JumpLand_Clean.anim`):** Kırpılmış temiz iniş klibi
- [x] **`InAir` (`HumanM@Fall01`) & `FallLoop` (`Anim_FallLoop`):** Gerçek boşluk düşüşlerinde devreye girer
- [x] **`Bounce` & `BounceTwist` (`Anim_Bounce_1` / `Anim_Bounce_2`):** Trambolinde %50/%50 rastgele takla; dinamik `BounceSpeed`
- [x] **`Mantle` (`Anim_Mantle`):** Braced Hang To Crouch + `FootIK` el tutunması

---

## Yol Haritası

### Tamamlanan Fazlar
- [x] **Faz 1 — KayKit 4-Level, Kontrol, Animasyon & İlk Mobil APK (`v0.1.0`):** `Level1`–`Level4` KayKit kurulumu, temel mekanikler, animasyon & Foot/Hand IK, Android URP/Vulkan düzeltmeleri (PR `#2` & Release `v0.1.0`)
- [x] **Faz 2 — BazdeHero, Level 5–10 & Newroz Finali (`v0.2.0`):** 52 kemikli low-poly `BazdeHero` karakteri, hareket/mantle/respawn düzeltmeleri, `Level5`–`Level10` (Ay yerçekimi & Newroz finali), 21 ışınlı güneş, 3 katmanlı su sıçraması & `fall-2.mp3`, `ThirdPersonCamera v3` (PR `#6` & Release `v0.2.0`)

### Yüksek Öncelik
- [x] **Ana Menü, Duraklatma (Pause), Ayarlar Menüleri ve Seviye Seçimi:** `MainMenu.unity` (index 0), 1–10 seviye seçimi, `PauseMenuUI`, ortak `SettingsPanelUI` ve JSON kalıcı kayıt (`SaveManager` — kilit açma, en iyi süre, toplanan güneşler ve skor kaydı) eklendi
- [x] **Yıldız ve Elmas Yerine Kürdistan Güneşi:** Tüm seviyelerdeki eski KayKit yıldız/elmas toplanabilirleri tek tür Kürdistan güneşi (`Assets/Art/Collectibles/YildizCollectible.prefab`) ile değiştirildi; HUD ve kayıt sistemi tek güneş sayacı kullanıyor (Overall Skor hesabı sırada)
- [ ] **Overall Score:** Oyunun finaline kadar toplamda kaç güneş toplandığının takibi; levellerin tamamlanma süresi ve toplanan güneş sayısına göre overall skor hesaplama
- [ ] **Ses Efektleri ve Arkaplan Müzikleri:** Zıplama, ayak sesi, trambolin, güneş toplama, checkpoint, ortam sesleri ve seviye/menü müzikleri

### Orta Öncelik
- [ ] **Su Shader & Mesh Yenilemesi:** Daha hafif mesh (`64×64` + 3 dalga) + keskin stilize köpük, kenar köpüğü ve daha canlı gökyüzü yansıması
- [ ] **Oyun Hissi ("Juice") & Fizik Tepkileri:** Güneş/buton/trambolin *pulse* parlaması, çarpma/iniş *camera shake*, eğimde gövde uyumu + engellere çarpınca veya suya düşünce yeniden doğmadan öncesine kadar basit Euphoria tarzı sendeleme (*stagger*) / *ragdoll* düşüşü

### Düşük Öncelik
- [ ] **Uzay (Level 9) ve Newroz (Level 10) Ambiyansı & Skybox:** Level 9 için gerçek yıldızlı derin uzay skybox'ı, Level 10 için anlamlı Newroz gecesi skybox'ı ve atmosfer geliştirmesi
- [ ] **Birbirine Çok Benzeyen Levellerin Düzenlenmesi:** Özellikle Level 2 ve Level 4'ün görsel/yapısal ayrışması ve her levelde en az 1 yeni mekanik/engel bulunacak şekilde çeşitlendirilmesi
- [ ] **Sahne Yerleşim Düzeltmeleri:** Levellerdeki yatay/havada duran ağaçlar (örn. Level 5) ve alakasız çevre yerleşimlerinin düzeltilmesi
- [ ] **Dağlardaki Testeremsi Kar Sınırı & Silindir Duvar Görünümü** *(ileride ihtiyaç olursa)*

### Teknik Bakım & Optimizasyon
- [ ] **Büyük Scriptlerin Sadeleştirilmesi:** `PlayerController.cs`, `DeathFeedbackController.cs`, `FootIK.cs` modülerleştirilmesi
- [ ] **Efekt Havuzlama (Object Pooling):** `NewrozFireworksFinale`, `NewrozBoostGate` ve `DeathFeedbackController` içindeki çalışma anı efekt üretimlerinin havuza alınması
- [ ] **Repo & Kod Temizliği:** Kullanılmayan `Assets/TextMesh Pro/Examples & Extras` klasörünün silinmesi ve `VictoryUI.cs` içindeki eski `Level1–Level4` sabit geçiş fallback kodunun temizlenmesi
