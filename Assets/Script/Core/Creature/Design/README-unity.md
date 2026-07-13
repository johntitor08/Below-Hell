# Hayvan Roster'ı — Unity Platformer Kılavuzu

## 1. Yandan sprite üret (ComfyUI açıkken)
```
python roster_sprites.py          # 20 karakter, yandan, şeffaf
python roster_sprites.py sheet    # sprites_preview.png kontrol grid'i
```
Çıktı: `sprites/NN-isim.png` (1024×1024 RGBA, sağa bakar). Kartlar (roster/) menü/bestiary UI'ında kullanılır.

## 2. Import ayarları
`sprites/` içeriğini `Assets/Sprites/Creatures/` altına kopyala. Hepsini seç:
Texture Type **Sprite (2D and UI)** · Pixels Per Unit **512** (~2 unit boy) · Filter **Bilinear** · Compression **None**. Apply.

## 3. Oynanabilir karakter kurulumu
1. Boş GameObject `Player` → **Rigidbody2D** (Gravity 3, Freeze Rotation Z) + **CapsuleCollider2D**.
2. Child GameObject `Visual` → **SpriteRenderer** → sprite'ı ata.
3. `Player`'a **PlayerController2D** + **PlatformerAnimator** ekle (`spriteTransform` = Visual).
4. Zemin objelerini `Ground` layer'ına al, controller'da `groundLayer` seç.

Hazır gelenler: ivmeli koşu, coyote time, jump buffer, değişken zıplama, hızlı düşüş; görselde otomatik yön çevirme, yürüme bob'u, zıplamada stretch, inişte şiddete göre squash, havada eğim, Fire1 ile saldırı lunge.

Kendi kontrolcünü kullanacaksan sadece şunları çağır:
```csharp
anim.Feed(rb.linearVelocity, isGrounded);  // her frame
anim.OnJump();  anim.OnLand(rb.linearVelocity.y);
anim.PlayAttack();  anim.PlayHit();  anim.PlayDeath(() => Respawn());
```
Not: Unity 6 öncesinde `rb.linearVelocity` yerine `rb.velocity` yaz.

## 4. Karakter hissi farklılaştırma (Öz kademelerine göre)
| Karakter tipi | Ayar önerisi |
|---|---|
| Böcekler (hafif) | `walkBobRate` 14, `jumpStretch` 1.25, `moveSpeed` 8+ |
| Uçanlar (sinek/kuş/yarasa/kartal) | `walkBobAmount` yerine sürekli hover: `grounded=false` beslenirse havada eğim zaten çalışır; yerçekimini düşür |
| Slime | `landSquash` 0.5, `squashRecover` 6 — sünger hissi |
| Ağırlar (ayı/geyik/ejderha) | `walkBobRate` 6, `landSquash` 0.85, `moveSpeed` 4-5, inişte kamera shake |

## 5. Ucuz cila
- Ayak altına yarı saydam oval gölge sprite; zıplayınca küçült.
- İnişte toz particle + tek kare beyaz flash saldırı temasında.
- Parallax: parşömen tonlu 2-3 katman arka plan MASTER paletiyle uyumlu olur.

## Neden kare kare animasyon değil?
AI her karede deseni/anatomiyi değiştirir → titrek sonuç. Tek onaylı sprite + squash-stretch, prototip ve jam kalitesi için standart. Belirli bir karaktere gerçek yürüme döngüsü gerekirse (ör. ana karakter) o zaman IPAdapter + AnimateDiff/ControlNet'li ayrı bir workflow kurarız.
