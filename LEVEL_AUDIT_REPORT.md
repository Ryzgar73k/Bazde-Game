# Bazde-Game — Tüm Bölümler Mantık ve Yerleşim Denetim Raporu

> **Salt-okunur tarama:** `Level1..Level12` sahnelerine **hiç dokunulmamıştır**; yalnızca tespit edilen mantık/yerleşim sorunları raporlanmıştır.

## 1. Genel Özet Tablosu

| Sahne | Güneş | CP | Buton/Köprü | Diken | Trambolin | Silindir | Kritik Hata | Uyarı |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Tutorial** | 2 | 1 | 1/2 | 1 | 0 | 0 | **0** | 0 |
| **Level1** | 8 | 3 | 0/0 | 0 | 1 | 1 | **0** | 0 |
| **Level2** | 8 | 3 | 0/0 | 1 | 1 | 0 | **0** | 0 |
| **Level3** | 11 | 4 | 0/0 | 1 | 2 | 2 | **0** | 0 |
| **Level4** | 11 | 4 | 1/3 | 2 | 2 | 0 | **0** | 0 |
| **Level5** | 11 | 4 | 1/3 | 2 | 1 | 1 | **1** | 0 |
| **Level6** | 11 | 4 | 1/3 | 2 | 1 | 2 | **0** | 0 |
| **Level7** | 11 | 4 | 0/0 | 1 | 0 | 0 | **0** | 0 |
| **Level8** | 11 | 4 | 1/3 | 1 | 1 | 2 | **0** | 0 |
| **Level9** | 11 | 4 | 1/3 | 1 | 1 | 1 | **0** | 0 |
| **Level10** | 10 | 3 | 1/2 | 1 | 1 | 1 | **0** | 0 |
| **Level11** | 10 | 3 | 2/3 | 1 | 1 | 1 | **0** | 0 |
| **Level12** | 16 | 5 | 1/3 | 0 | 2 | 1 | **0** | 0 |

## 2. Sahne Bazlı Bulgular ve Bitişe Yakın Güneş Kontrolü

### Tutorial
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_2` (0.0, 3.1, 79.5, Goal'a 10.3m, yön=-2.8m)

### Level1
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_8` (-23.0, 11.8, -6.2, Goal'a 6.2m, yön=-0.5m); `Gunes_7` (-16.8, 8.6, 9.4, Goal'a 16.1m, yön=-16.1m)

### Level2
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.

### Level3
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_27` (4.8, 23.6, 199.3, Goal'a 15.0m, yön=-14.2m)

### Level4
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_11` (-6.0, 23.1, 120.5, Goal'a 9.0m, yön=-7.5m)

### Level5
- 🔴 **HATA:** **Güneş bitişin (`LevelGoal`) arkasında kalıyor!** `Gunes_11` pos=(26.5, 31.0, 109.8) | Goal=(34.0, 31.7, 110.3) | Son CP→Goal ekseninde Goal'un **3.6m arkasında** (3D mesafe 7.5m)
- *Bitişe en yakın güneşler:* `Gunes_11` (26.5, 31.0, 109.8, Goal'a 7.5m, yön=+3.6m)

### Level6
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_11` (44.0, 27.3, 112.3, Goal'a 10.9m, yön=-4.5m)

### Level7
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_11` (5.2, 14.0, 121.6, Goal'a 10.9m, yön=-10.9m)

### Level8
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_8` (-18.2, 20.0, 131.2, Goal'a 20.0m, yön=-19.9m)

### Level9
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.

### Level10
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
- *Bitişe en yakın güneşler:* `Gunes_10` (-8.0, 14.2, 92.9, Goal'a 10.4m, yön=-5.0m); `Gunes_9` (7.2, 7.6, 97.4, Goal'a 16.3m, yön=-16.2m)

### Level11
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.

### Level12
- ✅ Kritik mantık/yerleşim hatası tespit edilmedi.
