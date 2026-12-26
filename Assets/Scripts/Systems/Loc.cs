using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyun arayüzü yerelleştirme yardımcısı. Varsayılan dil Kürtçe (Kurmancî)'dir.
/// Türkçe kaynak metin anahtar olarak kullanılır; Kürtçe karşılığı sözlükten döner.
/// </summary>
public static class Loc
{
    public enum Language
    {
        Turkish = 0,
        Kurdish = 1
    }

    private const string LanguageKey = "Bazde_Language";

    public static Language CurrentLanguage
    {
        get
        {
            // Varsayılan: Kürtçe. Kullanıcı elle Türkçe seçmediyse Kürtçe döner.
            int saved = PlayerPrefs.GetInt(LanguageKey, (int)Language.Kurdish);
            return saved == (int)Language.Turkish ? Language.Turkish : Language.Kurdish;
        }
        set
        {
            Language next = value == Language.Turkish ? Language.Turkish : Language.Kurdish;
            bool changed = CurrentLanguage != next;
            PlayerPrefs.SetInt(LanguageKey, (int)next);
            PlayerPrefs.Save();
            if (changed) OnLanguageChanged?.Invoke();
        }
    }

    public static event Action OnLanguageChanged;

    public static bool IsKurdish => CurrentLanguage == Language.Kurdish;

    private static readonly Dictionary<string, string> ku = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // ---------------- Ana Menü & Navigasyon ----------------
        { "Oyna (Seviye 1)", "Bilîze (Asta 1)" },
        { "Devam Et (Seviye {0})", "Berdewam bike (Asta {0})" },
        { "Bölüm Seçimi", "Hilbijartina Beşan" },
        { "Eğitim", "Perwerde" },
        { "Liderlik", "Rêzgirtin" },
        { "Ayarlar", "Mîheng" },
        { "Çıkış", "Derketin" },
        { "Emin misin?", "Tu jê bawer î?" },
        { "{0}/{1} Bölüm    |    {2} Güneş    |    {3}", "{0}/{1} Beş    |    {2} Roj    |    {3}" },
        { "GENEL SÜRE: {0}", "DEMA GIŞTÎ: {0}" },
        { "GENEL: TÜM LEVELLERİ BİTİR", "GIŞTÎ: HEMÛ ASTAN BIXILÎSÎNE" },

        // ---------------- Karakter Seçimi ----------------
        { "KARAKTERİNİ SEÇ", "KARAKTERÊ XWE HILBIJÊRE" },
        { "Ryzgar veya Berfyn ile Zagros macerasına başla", "Bi Ryzgar an Berfyn re dest bi serpêhatiya Zagrosê bike" },
        { "Zagros Savaşçısı", "Şervanê Zagrosê" },
        { "Güneşin Kızı", "Keça Rojê" },
        { "SEÇİLİ", "HILBIJARTÎ" },
        { "SEÇ VE BAŞLA", "HILBIJÊRE Û DEST PÊ BIKE" },
        { "SEÇ", "HILBIJÊRE" },
        { "Karakter", "Karakter" },
        { "Hız  •  Zıplama  •  Yetenekler: Her iki karakterde tamamen aynı", "Lez  •  Bazdan  •  Şiyan: Li her du karakteran jî bi temamî wekhev" },

        // ---------------- Bölüm Seçimi ----------------
        { "Bir bölüm seç ve Zagros macerasına devam et", "Beşekê hilbijêre û serpêhatiya Zagrosê bidomîne" },
        { "Geri", "Paşve" },
        { "Açık", "Vekirî" },
        { "KİLİTLİ", "GIRTÎ" },
        { "TAMAMLANDI", "TEMAM BÛ" },
        { "EN İYİ: {0}", "YA HERÎ BAŞ: {0}" },
        { "EN İYİ: --:--.-", "YA HERÎ BAŞ: --:--.-" },
        { "GÜNEŞ {0}/{1}", "ROJ {0}/{1}" },
        { "GÜNEŞ -", "ROJ -" },
        { "SKOR {0}", "PUAN {0}" },
        { "SKOR -", "PUAN -" },
        { "GÜNEŞ -  •  SKOR -", "ROJ -  •  PUAN -" },

        // ---------------- Liderlik Tablosu ----------------
        { "Liderlik Tablosu", "Tabloya Lîderan" },
        { "★ Genel Sıralama", "★ Rêzkirina Giştî" },
        { "Bir bölüm seç ve ilk 10 oyuncuyu gör", "Beşekê hilbijêre û 10 lîstikvanên pêşîn bibîne" },
        { "SEVİYE {0:00}", "ASTA {0:00}" },
        { "SEVİYE {0}", "ASTA {0}" },
        { "SENİN DERECEN", "DERECEYA TE" },
        { "Sıralama: {0}   •   Süre: {1}", "Rêz: {0}   •   Dem: {1}" },
        { "Sıralama: -   •   Süre: --:--.--", "Rêz: -   •   Dem: --:--.--" },
        { "YENİLE", "NÛ BIKE" },
        { "HENÜZ BİRİNCİ YOK", "HÊ YEKEMÎN TÛNE YE" },
        { "Bütün levelleri bitir, sonra sıralamaya gir.", "Hemû astan bixilîsîne, piştre bikeve rêzê." },
        { "Bütün levelleri bitir, sonra sıralamaya gir!", "Hemû astan bixilîsîne, piştre bikeve rêzê!" },
        { "GENEL SIRALAMA (TOPLAM SÜRE)", "RÊZKIRINA GIŞTÎ (DEMA TEMAMÎ)" },
        { "TÜM BÖLÜMLER TOPLAM SÜRESİ  •  SENİN TOPLAM SÜREN: {0}", "DEMA TEMAMÎ YA HEMÛ BEŞAN  •  DEMA TE YA TEMAMÎ: {0}" },
        { "Liderlik tablosu yükleniyor...", "Tabloya lîderan tê barkirin..." },
        { "Liderlik tablosu alınamadı.", "Tabloya lîderan nehat wergirtin." },
        { "Bu bölümde henüz skor yok. İlk sen ol!", "Di vê beşê de hê pûan tune ye. Ya/Yê yekem tu be!" },
        { "İlk {0} oyuncu gösteriliyor.", "{0} lîstikvanên pêşîn tên nîşandan." },
        { "İlk 10 dışında", "Li derveyî 10'ên pêşîn" },
        { "Oyuncu", "Lîstikvan" },
        { "Geçersiz bölüm numarası.", "Hejmara beşê ya nederbasdar." },
        { "PlayFab girişi yapılamadı.", "Têketina PlayFabê bi ser neket." },
        { "Sunucu yanıtı okunamadı: {0}", "Bersiva rajekarê (server) nehat xwendin: {0}" },
        { "Bilinmeyen sunucu hatası.", "Çewtiya rajekarê ya nenas." },
        { "Sunucu yapılandırması eksik: Worker'da PLAYFAB_TITLE_ID / PLAYFAB_SECRET_KEY tanımlı değil.", "Veavakirina rajekarê kêm e: Di Worker'ê de PLAYFAB_TITLE_ID / PLAYFAB_SECRET_KEY nehatiye danasîn." },
        { "Sunucu istek limiti geçici olarak doldu. Birkaç saniye sonra Yenile'ye bas.", "Sînorê daxwazê yê rajekarê bo demekê tije bû. Piştî çend çirkeyan pêl 'Nû bike' bike." },
        { "Bağlantı hatası (HTTP {0})", "Çewtiya girêdanê (HTTP {0})" },
        { "Sunucu hatası (HTTP {0}): {1}", "Çewtiya rajekarê (HTTP {0}): {1}" },

        // ---------------- Duraklatma Menüsü ----------------
        { "Duraklatıldı", "Hat rawestandin" },
        { "Seviye {0}  |  {1}", "Asta {0}  |  {1}" },
        { "Oyun Duraklatıldı", "Lîstik Hat Rawestandin" },
        { "▶  Devam Et", "▶  Berdewam bike" },
        { "Yeniden Başlat", "Ji nû ve dest pê bike" },
        { "Ana Menü", "Menûya Sereke" },
        { "ESC / Geri: Devam Et", "ESC / Paşve: Berdewam bike" },

        // ---------------- Ayarlar ----------------
        { "Ses, kamera ve dokunmatik kontroller", "Kontrolên deng, kamera û destdanê" },
        { "Ses Ayarları", "Mîhengên Deng" },
        { "Kontrol Ayarları", "Mîhengên Kontrolê" },
        { "Ses Durumu", "Rewşa Deng" },
        { "Ses Açık", "Deng Vekirî" },
        { "Ses Kapalı", "Deng Girtî" },
        { "Genel Ses", "Dengê Giştî" },
        { "Efekt Sesi", "Dengê Efektê" },
        { "Müzik", "Muzîk" },
        { "Hassasiyet", "Hestiyarî" },
        { "Kamera Takibi", "Şopandina Kamerayê" },
        { "Otomatik", "Bixweber" },
        { "Manuel", "Destî" },
        { "Zıplama Modu", "Moda Bazdanê" },
        { "Tek Buton", "Bişkoka Yekane" },
        { "İki Buton", "Du Bişkok" },
        { "Joystick Modu", "Moda Joystickê" },
        { "Sabit", "Sabît" },
        { "Dinamik", "Dînamîk" },
        { "Dil", "Ziman" },
        { "Kürtçe", "Kurdî" },
        { "Türkçe", "Tirkî" },
        { "İlerlemeyi Sıfırla", "Pêşveçûnê Sifir bike" },
        { "Kapat", "Bigire" },
        { "İLERLEMEYİ SIFIRLA", "PÊŞVEÇÛNÊ SIFIR BIKE" },
        { "Tüm seviye kilitleri, en iyi süreler ve skorlar silinecek.\nEmin misin?", "Hemû kilîtên astan, demên herî baş û puan dê werin jêbirin.\nTu jê bawer î?" },
        { "EVET, SIFIRLA", "ERÊ, SIFIR BIKE" },
        { "VAZGEÇ", "DEV JÊ BERDE" },

        // ---------------- Oyuncu Adı Penceresi ----------------
        { "OYUNCU ADINI BELİRLE", "NAVÊ LÎSTIKVAN DIYAR BIKE" },
        { "Liderlik tablosunda bu isimle görüneceksin (3–16 karakter)", "Dê di tabloya lîderan de bi vî navî xuya bikî (3–16 tîp)" },
        { "Örn: ZagrosKartali", "Mînak: EyloyêZagrosê" },
        { "KAYDET", "TOMAR BIKE" },
        { "Kaydediliyor...", "Tê tomarkirin..." },
        { "İsim kaydedilemedi.", "Nav nehat tomarkirin." },
        { "Oyuncu adı en az {0} karakter olmalı.", "Divê navê lîstikvan herî kêm ji {0} tîpan pêk bê." },
        { "Oyuncu adı en fazla {0} karakter olabilir.", "Navê lîstikvan dikare herî zêde {0} tîp be." },
        { "Sadece harf, rakam, boşluk, '_' ve '-' kullanılabilir.", "Tenê tîp, reqem, valahî, '_' û '-' dikarin werin bikaranîn." },
        { "Bu isim başka bir oyuncu tarafından alınmış. Farklı bir ad dene.", "Ev nav ji aliyê lîstikvanekî din ve hatiye girtin. Navekî din biceribîne." },
        { "Lütfen uygun bir oyuncu adı seç.", "Ji kerema xwe navekî guncaw ê lîstikvan hilbijêre." },
        { "Geçersiz karakter veya uzunluk (3-16 karakter).", "Karakter an dirêjahiya nederbasdar (3-16 tîp)." },
        { "Sunucuya kaydedilemedi. Bağlantını kontrol edip tekrar dene.", "Li ser rajekarê nehat tomarkirin. Girêdana xwe kontrol bike û dîsa biceribîne." },
        { "İsim kaydedildi (çevrimiçi olunca eşitlenecek).", "Nav hat tomarkirin (dema serhêl bî dê were hevdengkirin)." },

        // ---------------- Bölüm İçi HUD / Bildirimler ----------------
        { "Checkpoint {0}", "Xala Kontrolê {0}" },
        { "Diken Tuzağı!", "Xefika Diriyan!" },
        { "KÖPRÜ AKTİF EDİLDİ!", "PIR HATE ÇALAKKIRIN!" },
        { "GÜVENLİ BÖLGEDE DOĞULDU (R)", "LI HERÊMA EWLE HAT AFIRANDIN (R)" },
        { "İSTASYON {0}", "ÎSTASYON {0}" },
        { "SANDBOX  •  [R] Yakın Güvenli Bölge  •  [1-6] İstasyonlara Işınlan", "SANDBOX  •  [R] Herêma Ewle ya Nêzîk  •  [1-6] Ber bi Îstasyonan ve Biterife" },
        { "Güneş Toplandı", "Roj Hat Berhevkirin" },
        { "LEVEL {0}", "ASTA {0}" },
        { "LEVEL {0} - LABİRENT", "ASTA {0} - LABÎRENT" },
        { "LEVEL {0} - KARANLIK LABİRENT", "ASTA {0} - LABÎRENTA TARÎ" },
        { "LEVEL {0} - NEWROZ FİNALİ", "ASTA {0} - FÎNALA NEWROZÊ" },
        { "LEVEL {0} - MOON", "ASTA {0} - HÎV" },
        { "SANDBOX ARENA", "ARENA SANDBOX" },

        // ---------------- Can / Oyun Sonu ----------------
        { "CANLARIN BİTTİ!", "GIYANÊN TE QEDIYAN!" },
        { "REKLAM İZLE (+2 CAN)\nSon checkpoint'ten devam", "REKLAMÊ TEMAŞE BIKE (+2 GIYAN)\nJi xala kontrolê ya dawîn bidomîne" },
        { "BÖLÜMÜ BAŞTAN OYNA", "BEŞÊ JI SERÎ VE BILÎZE" },
        { "Reklam izleyerek {0} can kazan ve son checkpoint'ten devam et\nya da bölümü baştan oyna.", "Bi temaşekirina reklamê {0} giyan qezenc bike û ji xala dawîn bidomîne\nan jî beşê ji serî ve bilîze." },
        { "Reklam şu an hazır değil. Daha sonra tekrar dene\nveya bölümü baştan oyna.", "Reklam niha ne amade ye. Piştre dîsa biceribîne\nan beşê ji serî ve bilîze." },
        { "Baştan Başla / Reklam İzle", "Ji Serî Dest Pê Bike / Reklamê Temaşe Bike" },

        // ---------------- Zafer Ekranı ----------------
        { "EĞİTİM TAMAMLANDI!", "PERWERDE TEMAM BÛ!" },
        { "BÜYÜK ZAFER! NEWROZ PÎROZ BE!", "SERKEFTINA MEZIN! NEWROZ PÎROZ BE!" },
        { "TEBRİKLER!", "PÎROZ BE!" },
        { "1. SEVİYE'YE BAŞLA", "DEST BI ASTA 1'AN BIKE" },
        { "BAŞA DÖN (SEVİYE 1)", "VEGERE SERÎ (ASTA 1)" },
        { "SONRAKİ SEVİYE (SEVİYE {0})", "ASTA DIN (ASTA {0})" },
        { "SONRAKİ SEVİYE", "ASTA DIN" },
        { "Artık oyunu biliyorsun!\nMacera 1. Seviyede başlıyor.", "Êdî tu lîstikê dizanî!\nSerpêhatî li Asta 1'an dest pê dike." },
        { "Hatasız!", "Bêkêmasî!" },
        { "Düşüş: {0}", "Ketina xwarê: {0}" },
        { "Güneş: {0}/{1}  •  ", "Roj: {0}/{1}  •  " },
        { "Tüm levelleri bitir!", "Hemû astan bixilîsîne!" },
        { "★ YENİ REKOR! ★", "★ REKORA NÛ! ★" },
        { "★ YENİ REKOR!", "★ REKORA NÛ!" },
        { "En İyi Süre: {0:00}:{1:00.00}", "Dema Herî Baş: {0:00}:{1:00.00}" },
        { "En İyi: --:--.--", "Ya Herî Baş: --:--.--" },
        { "SEVİYE BAŞARIYLA TAMAMLANDI", "AST BI SERKEFTÎ HAT TEMAMKIRIN" },
        { "TAMAMLANMA SÜRESİ", "DEMA TEMAMKIRINÊ" },
        { "TEKRAR OYNA", "DÎSA BILÎZE" },
        { "ANA MENÜ", "MENÛYA SEREKE" },
        { "PANELİ GİZLE", "PANELÊ VEŞÊRE" },
        { "PANELİ GÖSTER", "PANELÊ NÎŞAN BIDE" },
        { "★ SKOR: ", "★ PUAN: " },
        { "  •  GENEL SÜRE: {0}\n{1}{2}  •  {3}", "  •  DEMA GIŞTÎ: {0}\n{1}{2}  •  {3}" },

        // ---------------- Eğitim (Tutorial) ----------------
        { "EĞİTİM  •  AŞAMA {0}/6", "PERWERDE  •  QONAXA {0}/6" },
        { "Eğitimi Geç →", "Perwerdeyê Derbas Bike →" },
        { "1. HAREKET ETME", "1. TEVGERÎN" },
        { "Ekranın SOL yarısına dokunup sürükleyerek (veya WASD) ileri yürü.", "Destê xwe li nîveka ÇEPÊ ya ekranê bixe û bikişîne (an WASD) da ku bi pêş ve bimeşî." },
        { "Sol alttaki GÜNEŞ JOYSTICK'ini iterek (veya WASD) ileri yürü.", "JOYSTICKA ROJÊ ya li jêrê çepê bide alîkî (an WASD) da ku bi pêş ve bimeşî." },
        { "2. KAMERA KONTROLÜ", "2. KONTROLA KAMERAYÊ" },
        { "Kamera OTOMATİK modda yolu takip eder. Sağ ekrandan sürükleyerek etrafına bakabilir veya Ayarlar'dan Manuel moda geçebilirsin.", "Kamera di moda BIXWEBER de rê dişopîne. Bi kaşkirina li aliyê rastê yê ekranê dikarî li derdora xwe binêrî an ji Mîhengan derbasî moda Destî bibî." },
        { "Ekranın SAĞ yarısını sürükleyerek (veya fareyle) kamerayı çevir.", "Bi kaşkirina li nîveka RASTÊ ya ekranê (an bi mişkê) kamerayê bizivirîne." },
        { "3. KISA ZIPLAMA", "3. BAZDANA KIRT" },
        { "Tek Zıplama tuşuna KISA dokunarak (veya Space'e hafif basıp) alçak engelden atla!", "Bi destdana KIRT li ser bişkoka Yekane ya Bazdanê (an sivik pêlkirina Space'ê) di ser astengiya nizm re baz bide!" },
        { "KÜÇÜK ZIPLAMA tuşuna basarak alçak engelin üzerinden atla!", "Pêl bişkoka BAZDANA BIÇÛK bike û di ser astengiya nizm re baz bide!" },
        { "Çok uzun bastın — kısa zıplamak için sadece KISA dokunup bırak!", "Te pir dirêj pêl kir — ji bo bazdana kurt tenê KIRT dest pê bixe û berde!" },
        { "4. UZUN / YÜKSEK ZIPLAMA", "4. BAZDANA DIRÊJ / BILIND" },
        { "Zıplama tuşuna BASILI TUTARAK (veya Space basılı) geniş boşluğu aş!", "Bi GIRTINA ser bişkoka bazdanê (an pêgirtina Space'ê) valahiya fireh derbas bike!" },
        { "BÜYÜK ZIPLAMA tuşuna basarak yüksek ve geniş boşluğu aş!", "Pêl bişkoka BAZDANA MEZIN bike û valahiya bilind û fireh derbas bike!" },
        { "Daha uzağa zıplamak için tuşa biraz daha BASILI TUT!", "Ji bo ku dûrtir baz bidî hinekî din li ser bişkokê DESTÊ XWE BIGIRE!" },
        { "5. BAYRAK, DİKEN VE KÖPRÜ", "5. ALÂ, DIRÎ Û PIR" },
        { "Güneşleri topla, bayrağa dokun, dikenler inince geç ve YEŞİL DÜĞMEYE basıp köprüyü aç!", "Rojan berhev bike, dest bide alayê, gava dirî dakevin derbas bibe û pêl BIŞKOKA KESK bike da ku pirê vekî!" },
        { "6. ZİRVEYE ULAŞ!", "6. BIGIHÎJE LUTKEYÊ!" },
        { "Köprüden geç, son güneşi kap ve bitiş kapısından 1. Seviyeye başla!", "Di ser pirê re derbas bibe, roja dawîn bigire û ji deriyê dawîn dest bi Asta 1'an bike!" },

        // ---------------- Bölüm Temaları ----------------
        { "Bahar Yaylası (Sabah)", "Zozanê BiHaran (Sibeh)" },
        { "Kanyon Vadisi (Öğle)", "Geliya Kanyonê (Nîvro)" },
        { "Yüksek Dağ Geçidi (Gün Batımı)", "Derbasgeha Çiyayê Bilind (Ava Rojê)" },
        { "Karlı Zirveler", "Lûtkeyên Berfî" },
        { "Zagros Altın Şafak", "Şefaqa Zêrîn a Zagrosê" },
        { "Zagros Kızıl Şafak", "Şefaqa Sor a Zagrosê" },
        { "Zagros Alacakaranlık", "Alenga Zagrosê" },
        { "Zagros Bakır Kanyon", "Kanyona Mis a Zagrosê" },
        { "Ay Kraterleri (Uzay)", "Kraterên Heyvê (Feza)" },
        { "Zagros Antik Taş Labirenti", "Labîrenta Kevirî ya Qedîm a Zagrosê" },
        { "Karanlık Gölge Labirenti", "Labîrenta Sîk a Tarî" },
        { "Zagros Newroz Gecesi (Final)", "Şeva Newrozê ya Zagrosê (Fînal)" },
        { "Bilinmeyen Bölüm", "Beşa Nenas" },

        // ---------------- Skor Özeti ----------------
        { " + Tam Güneş {0}", " + Roja Temam {0}" },
        { " + Hatasız {0}", " + Bêçewtî {0}" },
        { " - Ölüm {0}", " - Mirin {0}" },
        { "  •  Eksik Güneş: +{0} sn", "  •  Roja Kêm: +{0} çr" },
        { "Taban {0} + Hız {1} + Güneş {2}{3}{4}{5}", "Bingeha {0} + Leza {1} + Roja {2}{3}{4}{5}" },
    };

    /// <summary>Metni aktif dile çevirir (Kürtçe varsayılan). Bilinmeyen anahtar aynen döner.</summary>
    public static string T(string turkish)
    {
        if (string.IsNullOrEmpty(turkish)) return turkish;
        if (!IsKurdish) return turkish;
        return ku.TryGetValue(turkish, out string value) ? value : turkish;
    }

    /// <summary>Biçimlendirmeli çeviri: "Anahtar {0}" gibi şablonları doldurur.</summary>
    public static string F(string turkishFormat, params object[] args)
    {
        return string.Format(T(turkishFormat), args);
    }

    /// <summary>Sahnelerde serialize edilmiş bölüm başlıklarını (ör. "LEVEL 4") çevirir.</summary>
    public static string LevelLabel(string raw)
    {
        if (string.IsNullOrEmpty(raw) || !IsKurdish) return raw;
        if (raw == "EĞİTİM") return "PERWERDE";
        if (raw == "SANDBOX ARENA") return "ARENA SANDBOX";
        if (raw == "LEVEL 9 - MOON") return "ASTA 9 - HÎV";
        if (raw == "LEVEL 10 - LABİRENT") return "ASTA 10 - LABÎRENT";
        if (raw == "LEVEL 11 - KARANLIK LABİRENT") return "ASTA 11 - LABÎRENTA TARÎ";
        if (raw == "LEVEL 12 - NEWROZ FİNALİ") return "ASTA 12 - FÎNALA NEWROZÊ";
        if (raw.StartsWith("LEVEL ", StringComparison.Ordinal))
            return "ASTA " + raw.Substring(6);
        return raw;
    }
}
