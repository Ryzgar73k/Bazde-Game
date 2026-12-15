# 🎵 Bazde-Game — Ses Varlıkları Üretim Rehberi

> **Kapsam:** Bu rehber, Bazde-Game'in (Zagros / Newroz temalı low-poly 3D parkur oyunu) tüm müzik ve SFX varlıklarının **dosya adlandırma, klasör yapısı, format, süre, varyant sayısı ve Unity import ayarlarını** tanımlar. Kod tarafında zaten yapılan işlemler (pitch randomizasyonu, varyant seçimi, crossfade, 3D spatialization) burada açıkça belirtilmiştir — **böylece hangi durumda tek dosyanın yeterli olduğunu bilirsiniz.**

---

## 1. 📁 Klasör Yapısı

Tüm ses dosyaları **`Assets/Resources/`** altında olmalıdır; çünkü oyun `Resources.LoadAll<AudioClip>()` ile çalışır. Alt klasörler **zorunlu** değildir ama düzen için şiddetle önerilir.

```
Assets/
└── Resources/
    └── Audio/
        ├── Music/
        │   ├── bgm_menu.ogg
        │   ├── bgm_tutorial.ogg
        │   ├── bgm_gameplay.ogg
        │   └── bgm_finale.ogg
        │
        └── SFX/
            ├── sfx_footstep_01.wav
            ├── sfx_footstep_02.wav
            ├── sfx_footstep_03.wav
            ├── sfx_footstep_04.wav
            ├── sfx_jump_short_01.wav
            ├── sfx_jump_short_02.wav
            ├── sfx_jump_high_01.wav
            ├── sfx_jump_high_02.wav
            ├── sfx_land_soft_01.wav
            ├── sfx_land_soft_02.wav
            ├── sfx_land_hard.wav
            ├── sfx_trampoline_01.wav
            ├── sfx_trampoline_02.wav
            ├── sfx_button_press.wav
            ├── sfx_button_release.wav
            ├── sfx_bridge_extend.wav
            ├── sfx_bridge_retract.wav
            ├── sfx_cylinder_bounce_01.wav
            ├── sfx_cylinder_bounce_02.wav
            ├── sfx_spike_extend.wav
            ├── sfx_boost_gate.wav
            ├── sfx_sun_collect.wav
            ├── sfx_checkpoint.wav
            ├── sfx_level_start.wav
            ├── sfx_level_victory.wav
            ├── sfx_finale_victory.wav
            ├── sfx_fireworks_01.wav
            ├── sfx_fireworks_02.wav
            ├── sfx_fireworks_03.wav
            ├── sfx_fall_whoosh.wav
            ├── sfx_certain_fall.wav
            ├── sfx_water_splash_01.wav
            ├── sfx_water_splash_02.wav
            ├── sfx_spike_hit.wav
            ├── sfx_hazard_hit.wav
            ├── sfx_ragdoll_impact_01.wav
            ├── sfx_ragdoll_impact_02.wav
            ├── sfx_ragdoll_impact_03.wav
            ├── sfx_respawn.wav
            ├── sfx_gameover.wav
            ├── sfx_ui_click.wav
            ├── sfx_ui_confirm.wav
            ├── sfx_ui_back.wav
            ├── sfx_ui_toggle.wav
            ├── sfx_tutorial_step.wav
            └── sfx_tutorial_complete.wav
```

### ⚠️ Kritik Kurallar

| Kural | Açıklama |
|---|---|
| **Klasör adları büyük/küçük harf duyarlıdır** | `Music` ve `SFX` tam olarak bu şekilde yazılmalı. |
| **Dosya adları küçük harf + alt çizgi** | `sfx_jump_short_01.wav` ✅ / `SFX_JumpShort_01.wav` ❌ |
| **Varyant numarası iki haneli** | `_01`, `_02` … `_10` (sıralama bozulmasın diye). |
| **Uzantılar** | Müzik: `.ogg` (önerilen) veya `.mp3`. SFX: `.wav` (önerilen) veya `.ogg`. |
| **Boşluk / Türkçe karakter yok** | `sfx_çarpma.wav` ❌ → `sfx_hazard_hit.wav` ✅ |

---

## 2. 🔄 Unity Tek Dosya vs. Çoklu Varyant Yükleme Mantığı

`AudioManager` (veya `SoundLibrary`) `Resources.LoadAll<AudioClip>("Audio/SFX")` çağrısıyla **tüm SFX klasörünü** tarar ve dosya adlarını **prefix'e göre gruplar**.

### Tek dosya yükleme (varyant yok)

```
sfx_jump_short.wav   →  SoundId.JumpShort için TEK klip
```

Kod, `SoundId.JumpShort` istendiğinde bu tek dosyayı çalar. **Pitch randomizasyonu (±%5–10) kodda otomatik uygulanır**, bu yüzden tek dosya bile tekdüze duyulmaz.

### Çoklu varyant yükleme

```
sfx_jump_short_01.wav
sfx_jump_short_02.wav
sfx_jump_short_03.wav   →  SoundId.JumpShort için 3 varyant
```

Kod, `_01`, `_02`, `_03` soneklerini **otomatik olarak sıyırır** ve hepsini aynı `SoundId` altında toplar. Her çalma isteğinde:
1. **Rastgele bir varyant seçilir** (ardışık tekrar önlenir — "no-repeat" kuralı).
2. **Rastgele pitch** uygulanır (`0.95 – 1.05` arası, ayarlanabilir).
3. **Rastgele volume** uygulanır (`0.9 – 1.0` arası).

> 💡 **Kural:** Varyant sayısı arttıkça tekrar hissi azalır. Ama **1 varyant + pitch randomizasyonu** çoğu kısa SFX için yeterlidir. Aşağıdaki tabloda her satır için "kodda zaten halledilen" sütunu bunu netleştirir.

### Kodun otomatik yaptığı işlemler (özet)

| İşlem | Ne zaman devreye girer |
|---|---|
| Rastgele varyant seçimi | Birden fazla `_NN` dosyası varsa |
| Rastgele pitch (±%5–10) | Her SFX çalmasında |
| Rastgele volume (±%10) | Her SFX çalmasında |
| 3D spatialization | Dünya objeleri (kapı, buton, zıplama) |
| 2D playback | UI sesleri |
| Crossfade | Müzik geçişlerinde (2 sn) |
| Ducking | Victory / GameOver sırasında müzik -6 dB |
| Loop | Müzik klipleri (`loop = true`) |

---

## 3. 🎼 Müzik Tablosu

Tüm müzikler **loopable** olmalı ve **`.ogg`** formatında (Vorbis) kaydedilmelidir. Unity'de `Streaming` + `Loop` açık olacak.

| SoundId | Dosya Adı | Format | Süre | BPM | Mood / Enstrümantasyon | Kodda Otomatik |
|---|---|---|---|---|---|---|
| `bgm_menu` | `bgm_menu.ogg` | OGG Vorbis | **60–90 sn** (loop) | 70–85 | Sakin, mistik. Duduk/ney + yumuşak pad + hafif perküsyon. Zagros dağ atmosferi. | MainMenu sahnesinde otomatik başlar. Gameplay'e geçişte 2 sn crossfade. |
| `bgm_tutorial` | `bgm_tutorial.ogg` | OGG Vorbis | **60–90 sn** (loop) | 90–100 | Öğretici, pozitif, hafif. Kısa arpejler, temiz marimba/ud, minimal davul. | Tutorial sahnesinde otomatik. Adım tamamlanınca ducking yok, sadece `sfx_tutorial_step` üstüne biner. |
| `bgm_gameplay` | `bgm_gameplay.ogg` | OGG Vorbis | **90–120 sn** (loop) | 110–130 | Enerjik, tempolu. Davul + bas + santur/kanun melodileri. Parkur ritmi. | Gameplay sahnelerinde otomatik. Checkpoint'te volume +%5 (kod). Victory'de ducking. |
| `bgm_finale` | `bgm_finale.ogg` | OGG Vorbis | **90–120 sn** (loop) | 100–120 | Zafer, coşku. Yaylılar + koro pad + büyük davul. Newroz ateşi teması. | Finale sahnesinde otomatik. `sfx_finale_victory` ile senkron başlar. |

### 🔀 Crossfade & MainMenu Ayrımı — Kodda Nasıl Çalışır?

- **Sahne yüklendiğinde** `AudioManager` hangi sahnenin aktif olduğunu kontrol eder (`SceneManager.GetActiveScene().name`).
- **MainMenu sahnesi** → sadece `bgm_menu` çalar. Gameplay'e geçişte **2 saniyelik crossfade** ile `bgm_gameplay`'e geçilir.
- **Tutorial sahnesi** → `bgm_tutorial`. Gameplay'e geçişte crossfade.
- **Gameplay sahneleri** → `bgm_gameplay`. Finale sahnesine geçişte crossfade ile `bgm_finale`.
- **Aynı müzik zaten çalıyorsa** kod yeniden başlatmaz (sahne geçişlerinde kesilme olmaz).
- **Victory / GameOver anında** mevcut müzik **-6 dB ducking** ile kısılır, SFX öne çıkar.

> 💡 **İpucu:** Müzik dosyalarının başında ve sonunda **sessizlik olmasın** — loop noktası temiz olmalı. Audacity'de "Loop" işaretleyip dinleyerek kontrol edin.

---

## 4. 🔊 SFX Tablosu (Tüm SoundId'ler)

> **Sütun açıklamaları:**
> - **Varyant:** Önerilen dosya sayısı. `1` = tek dosya yeterli.
> - **Kodda Zaten:** Bu SFX için kodun otomatik yaptığı işlemler. **Burada "pitch ±%X" yazıyorsa, tek dosya bile yeterli olabilir.**
> - **İpucu:** Ses tasarımı önerisi.

### 🏃 Hareket & Parkur

| SoundId | Dosya(lar) | Süre | Varyant | Kodda Zaten | İpucu |
|---|---|---|---|---|---|
| `Footstep` | `sfx_footstep_01..04.wav` | 0.10–0.20 sn | **4** | Rastgele varyant + pitch ±%8 + volume ±%10. **Adım senkronu animasyon event'inden gelir.** | Yumuşak toprak/çakıl. 4 varyant şart — tekrar hissi en çok burada belli olur. |
| `JumpShort` | `sfx_jump_short_01..02.wav` | 0.15–0.25 sn | **2** | Rastgele varyant + pitch ±%6. | Kısa "hup" nefes + hafif kumaş hışırtısı. |
| `JumpHigh` | `sfx_jump_high_01..02.wav` | 0.25–0.40 sn | **2** | Rastgele varyant + pitch ±%5. | Daha uzun nefes, hafif rüzgar. Yüksek zıplamada "whoosh" katmanı. |
| `LandSoft` | `sfx_land_soft_01..02.wav` | 0.15–0.25 sn | **2** | Rastgele varyant + pitch ±%8. | Yumuşak iniş, hafif toprak. |
| `LandHard` | `sfx_land_hard.wav` | 0.30–0.45 sn | **1** | Pitch ±%5 + volume ±%10. | Sert iniş, tok darbe + kısa toz. Tek dosya yeterli (pitch randomizasyonu var). |
| `TrampolineBounce` | `sfx_trampoline_01..02.wav` | 0.25–0.40 sn | **2** | Rastgele varyant + pitch ±%6. | Yaylı "boing" + hafif metalik tın. |
| `CylinderBounce` | `sfx_cylinder_bounce_01..02.wav` | 0.20–0.35 sn | **2** | Rastgele varyant + pitch ±%8. | Silindirik yüzeyden sekme — tok, kısa, hafif metalik. |
| `FallWhoosh` | `sfx_fall_whoosh.wav` | 0.60–1.00 sn | **1** | Pitch ±%5. | Uzun düşüş rüzgarı. Loop değil, tek seferlik. |
| `CertainFallWarn` | `sfx_certain_fall.wav` | 0.40–0.60 sn | **1** | Pitch ±%3. | "Kesin düşeceksin" uyarısı — hafif ters whoosh + düşük ton. Oyuncuya tehlike hissi. |

### 🎯 Etkileşim & Mekanik

| SoundId | Dosya(lar) | Süre | Varyant | Kodda Zaten | İpucu |
|---|---|---|---|---|---|
| `PressureButtonPress` | `sfx_button_press.wav` | 0.10–0.20 sn | **1** | Pitch ±%5. | Tok "klik" — mekanik buton. |
| `PressureButtonRelease` | `sfx_button_release.wav` | 0.10–0.20 sn | **1** | Pitch ±%5. | Yay geri dönüşü, hafif metalik. |
| `BridgeExtend` | `sfx_bridge_extend.wav` | 0.50–0.80 sn | **1** | Pitch ±%3. | Taş/metal köprü açılma — sürtünme + tokluk. |
| `BridgeRetract` | `sfx_bridge_retract.wav` | 0.50–0.80 sn | **1** | Pitch ±%3. | Aynı ama ters yön, hafif daha kısa. |
| `SpikeExtend` | `sfx_spike_extend.wav` | 0.30–0.50 sn | **1** | Pitch ±%3. | Metalik "shing" + mekanik itiş. |
| `BoostGate` | `sfx_boost_gate.wav` | 0.40–0.60 sn | **1** | Pitch ±%5. | Enerji geçidi — parlak "vın" + hafif yükselen ton. |

### ✨ Toplama & İlerleme

| SoundId | Dosya(lar) | Süre | Varyant | Kodda Zaten | İpucu |
|---|---|---|---|---|---|
| `SunCollect` | `sfx_sun_collect.wav` | 0.20–0.35 sn | **1** | Pitch ±%8 + **combo sistemi**: ardışık toplamada pitch her seferinde +%2 artar (kod). | Parlak çan + ışıltı. Combo pitch artışı kodda — tek dosya yeterli! |
| `Checkpoint` | `sfx_checkpoint.wav` | 0.50–0.80 sn | **1** | Pitch ±%3. | Sıcak, umut veren akor. Kısa yankı. |
| `LevelStart` | `sfx_level_start.wav` | 0.80–1.20 sn | **1** | — | Kısa fanfar + "başla" hissi. |
| `LevelVictory` | `sfx_level_victory.wav` | 1.50–2.50 sn | **1** | Müzik -6 dB ducking (kod). | Kısa zafer melodisi, yükselen akor. |
| `FinaleVictory` | `sfx_finale_victory.wav` | 2.50–4.00 sn | **1** | Müzik -6 dB ducking + `bgm_finale` senkron başlar. | Büyük final — koro + davul + yükselen yaylılar. |

### 🎆 Kutlama

| SoundId | Dosya(lar) | Süre | Varyant | Kodda Zaten | İpucu |
|---|---|---|---|---|---|
| `FireworksPop` | `sfx_fireworks_01..03.wav` | 0.30–0.60 sn | **3** | Rastgele varyant + pitch ±%10 + **zamanlama randomizasyonu** (kod, 0.1–0.4 sn arası). | Havai fişek patlaması — 3 farklı ton. Kod zamanlamayı dağıtır, tek dosya bile olur ama 3 önerilir. |

### 💥 Hasar & Ölüm


| SoundId | Dosya(lar) | Süre | Varyant | Kodda Zaten | İpucu |
|---|---|---|---|---|---|
| `WaterSplash` | `sfx_water_splash_01..02.wav` | 0.45–0.85 sn | **2** | Rastgele varyant + pitch ±%8 + 0.20 sn cooldown. | Suya düşüş: ilk tok "plop" + köpük dağılması. |
| `SpikeHit` | `sfx_spike_hit.wav` | 0.25–0.40 sn | **1** | Pitch ±%6. | Keskin metalik darbe + kısa düşük frekanslı "thud". |
| `HazardHit` | `sfx_hazard_hit.wav` | 0.25–0.45 sn | **1** | Pitch ±%6. | Ağır çarpma/ezilme darbesi (dönen tuzaklar). |
| `RagdollImpact` | `sfx_ragdoll_impact_01..03.wav` | 0.12–0.28 sn | **3** | Rastgele varyant + pitch ±%14 + 0.12 sn anti-spam cooldown. | Karakterin taş/ahşap yüzeye yuvarlanıp çarpması — yumuşak tok darbe. |
| `RespawnChime` | `sfx_respawn.wav` | 0.40–0.65 sn | **1** | Pitch ±%3. | Ferah, hızlı yeniden doğuş tınısı (parlak yükselen arpej). |
| `GameOver` | `sfx_gameover.wav` | 1.50–2.50 sn | **1** | Müzik otomatik kısılır (`SetMusicDuck(true)`). | Kısa, hüzünlü ama tekrar denemeye davet eden iniş akoru. |

### 🖱️ Arayüz (UI) & Tutorial

| SoundId | Dosya(lar) | Süre | Varyant | Kodda Zaten | İpucu |
|---|---|---|---|---|---|
| `UiClick` | `sfx_ui_click.wav` | 0.05–0.12 sn | **1** | Pitch ±%5, Pause durumunda bile çalar (`ignoreListenerPause`). | Ahşap/taş hafif tık sesi. |
| `UiConfirm` | `sfx_ui_confirm.wav` | 0.15–0.25 sn | **1** | Pitch ±%3. | Başla / Onayla — sıcak altın tınılı tıklama. |
| `UiBack` | `sfx_ui_back.wav` | 0.10–0.18 sn | **1** | Pitch ±%4. | Geri / Kapat — hafif alçalan yumuşak ton. |
| `UiToggle` | `sfx_ui_toggle.wav` | 0.08–0.15 sn | **1** | Pitch ±%5. | Ayar seçeneği değişimi — net anahtar sesi. |
| `TutorialStep` | `sfx_tutorial_step.wav` | 0.25–0.45 sn | **1** | Pitch ±%3. | Yeni tutorial aşaması / spotlight açılışı — rehber çanı. |
| `TutorialComplete` | `sfx_tutorial_complete.wav` | 1.00–1.60 sn | **1** | — | Tutorial bitişi — kısa neşeli kutlama akoru. |

---

## 5. 👟 Ayak Sesi Senkronizasyonu ve Unity Import Ayarları

- **Ayak sesi senkronu:** `PlayerMovementEffects.cs` karakterin gerçek yatay hızına (`speed`) ve yerde olma durumuna (`IsGrounded`) göre adım aralığını otomatik ölçekler; `GameAudioManager.PlaySfx(SoundId.Footstep)` 4 varyant arasından art arda aynı sesi seçmeden ±%12 pitch çeşitliliğiyle çalar.
- **Önerilen Unity Import Ayarları (Mobil / Android):**
  - **Kısa SFX (< 2 sn):** `Force To Mono = ON`, `Load Type = Decompress On Load`, `Compression = Vorbis`, `Quality = 70%`.
  - **Müzikler (`bgm_*.ogg`):** `Force To Mono = OFF` (Stereo), `Load Type = Streaming`, `Compression = Vorbis`, `Quality = 70%`.
- **Nasıl eklenir?** Dosyaları doğrudan `Assets/Resources/Audio/Music/` veya `Assets/Resources/Audio/SFX/` klasörüne yukarıdaki tam dosya adlarıyla bırakman yeterli — ekstra kod veya Inspector bağlantısı gerekmez!
