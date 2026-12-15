# Bazde-Game — GitHub Gelişim Videosu Planı, Araçları ve Alternatifler

GitHub geçmişindeki **72 commit** incelenerek görsel dönüşümün en net hissedildiği **9 ana kilometre taşı** seçildi. Aynı sabit kamera açısından her sürümde **3 saniyelik** çekim alıp FFmpeg ile birleştirdiğinde, oyunun ilk prototipten Zagros/Newroz final sürümüne evrimi sinematik şekilde ortaya çıkar.

---

## 1. Seçilen 9 Kilometre Taşı Commit'i

| Sıra | Klasör Adı (`EvolutionCaptures/...`) | Commit | Tarih | Görsel Değişim Özeti |
| :---: | :--- | :---: | :---: | :--- |
| 1 | `01_2026-11-14_Ilk_Prototip` | `b072841` | 14 Kas | İlk temel parkur prototipi ve Level 1 mekanikleri |
| 2 | `02_2026-11-21_KayKit_Yeniden_Kurulum` | `c97ee2d` | 21 Kas | KayKit platformlarına geçiş, animasyon ve mobil kontrol |
| 3 | `03_2026-11-25_Zagros_Daglari` | `0065fff` | 25 Kas | Zagros dağ siluetleri ve dağ bayraklarının eklenmesi |
| 4 | `04_2026-11-27_Stilize_Dalga_Deniz` | `50a07ff` | 27 Kas | Dalgalı stilize deniz ve dalgalanan bayraklar |
| 5 | `05_2026-11-29_21_Isinli_Gunes` | `926a1bc` | 29 Kas | Gökyüzünde 21 ışınlı altın güneş ve 3 katmanlı su sıçraması |
| 6 | `06_2026-12-01_BazdeHero_Karakteri` | `16a76e1` | 01 Ara | Özel düşük poligonlu Humanoid `BazdeHero` karakteri |
| 7 | `07_2026-12-03_Ana_Menu_ve_Gunesler` | `a9136db` | 03 Ara | Ana menü, seviye seçimi ve toplanabilir Kürdistan güneşi |
| 8 | `08_2026-12-12_LowPoly_Su_ve_Kayalar` | `99d2d2a` | 12 Ara | Blender MCP ile flat-shaded kayalar, bitki örtüsü, kuşlar ve köpüklü URP su |
| 9 | `09_2026-12-15_Final_UI_Ragdoll_Tutorial` | `HEAD` | 15 Ara | Zagros Low-Poly UI, aşamalı Spotlight Tutorial, Ragdoll ve silindir pulse |

---

## 2. Hazır Kurulan Araçlarla Nasıl Çekilir? (Adım Adım)

### Adım 1 — Geçici `git worktree` ile Ana Çalışma Alanını Bozmadan Eski Sürümleri Aç
Ana çalışma klasörünü kirletmeden eski commit'leri ayrı bir klasörde açabilirsin:
```powershell
git worktree add ../Bazde-Evo b072841
```
*(İşin bitince `git worktree remove ../Bazde-Evo` ile temizlersin.)*

### Adım 2 — Her Kilometre Taşında Aynı Sabit Açıdan 3 Saniye Yakala
Hazırladığım [EvolutionCaptureTool.cs](Assets/Scripts/Editor/EvolutionCaptureTool.cs) dosyasını eski worktree'deki `Assets/Scripts/Editor/` klasörüne kopyalayıp `Level1.unity` sahnesini aç ve şu menüye tıkla:
- **Unity Üst Menü:** `Tools → Parkur → Gelisim Videosu → Sabit Aci 3sn Kare Yakala`
- Çıktı: `EvolutionCaptures/<KlasorAdi>/frame_0001.png .. frame_0090.png` (1920×1080, 30 FPS, birebir aynı kamera konumu ve smoothstep kaydırma!).

### Adım 3 — FFmpeg ile Tek Komutta Montajla
Bilgisayarında FFmpeg `7.1.1` zaten kurulu. Tüm klasörleri `EvolutionCaptures/` altına topladıktan sonra şu komutu çalıştır:
```powershell
pwsh -File Tools/EvolutionVideo/build_evolution_video.ps1 -MusicFile "Assets/Resources/Audio/Music/bgm_gameplay.ogg"
```
Script her klibin altına tarih + başlık bandı ekler, `0.45 sn` yumuşak `xfade` geçişiyle birleştirir ve `EvolutionCaptures/BazdeGame_Evolution.mp4` dosyasını üretir.

---

## 3. Alternatif Yöntem Önerileri

1. **Bölünmüş Ekran (Split-Screen Before / After — En Viral Sosyal Medya Formatı):**
   - Sol yarıda `b072841` (14 Kas İlk Prototip), sağ yarıda `HEAD` (Final) aynı anda akar; ortada kayan altın bir ayırıcı çizgi ("wipe" geçişi) ile değişim 1 saniyede çarpıcı biçimde görülür. FFmpeg'de `xfade=transition=wipeleft` ile tek satırda yapılır.
2. **Aynı Parkurda Koşan Karakter (Replay / Ghost Run):**
   - `PlayerController` hareket kayıtlarını (pozisyon + rotasyon) JSON'a kaydedip 3–4 farklı sürümde aynı koşuyu oynatarak karakter koşarken arka planın (deniz, dağlar, kayalar, UI) anlık çağ atlamasını göstermek (devlog / YouTube Shorts için çok güçlü!).
3. **Sadece Ekran Görüntüsü + Ken Burns Zoom (En Hızlı — 15 Dakika):**
   - Video yerine her sürümde aynı açıdan tek bir 4K screenshot alıp FFmpeg `zoompan` filtresiyle 2.5 saniyelik yavaş yakınlaştırma + müzik vuruşuna senkronize kesmeler yapmak. Unity'yi eski sürümlerde uzun süre bekletmeden hızlı sonuç verir.
