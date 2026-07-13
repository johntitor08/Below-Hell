# Hayvan Arenası → Platformer: Proje Özeti

## Üretim (ComfyUI, Juggernaut XL Ragnarok, seed ailesi 4200+)
- 20 karakterlik kart seti: `roster/NN-isim.png` (832×1216, dark fantasy bestiary stili)
- 20 yandan görünüm sprite: `sprites/NN-isim.png` (1024×1024, şeffaf, sağa bakar)
- İnsansı/silahlı çıkan karakterler iki turda düzeltildi:
  1. Negatife silah/zırh/insansı/kitap-sayfası terimleri eklendi
  2. 10 karakterin pozitif tanımındaki metaforlar ("sniper", "assassin", "fortress") gerçek hayvan anatomisi tanımlarıyla değiştirildi
- Sola bakan 4 sprite (kurbağa, kirpi, kurt, ayı) aynalandı

## Script'ler
| Dosya | İş |
|---|---|
| `roster_gen.py` | Kart üretimi — `python roster_gen.py [NN ...]`, `sheet` |
| `roster_sprites.py` | Yandan sprite üretimi — aynı komut yapısı |
| `roster_cutout.py` | Mevcut kartlardan şeffaf cutout (UI/bestiary için) |

Ortak ayarlar: 32 steps, CFG 6.5, DPM++ 2M Karras, BASE_SEED 4200 + i×7.
Not: komutlar `C:\Users\Gaming\ComfyUI-Installs` içinden, ComfyUI açıkken çalıştırılır.

## Unity (`Unity/`)
- `PlayerController2D.cs` — koşu (ivmeli), coyote time, jump buffer, değişken zıplama
- `PlatformerAnimator.cs` — tek sprite'tan prosedürel animasyon: yürüme bob, zıplama stretch, iniş squash, otomatik flip, saldırı/hasar/ölüm
- `CreatureAnimator.cs` — sabit sahne/arena versiyonu (idle bob + tween)
- `README-unity.md` — import ayarları, kurulum, karakter tipine göre his ayarları

## Bekleyen
- Kart setinin son 10 düzeltmesi: `python roster_gen.py 03 05 08 10 11 12 14 15 17 19` + `python roster_gen.py sheet`

## Oyun sistemi kararı
Bölüm içi dönüşüm: Öz topla, Öz harcayarak karaktere dönüş (Kademe I böcek 1-2 Öz → Kademe IV ejderha 10 Öz). Stat ve tasarım detayı: `TASARIM.md` + `Unity/creatures.json`.
