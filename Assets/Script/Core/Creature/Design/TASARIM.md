# Hayvan Arenası Platformer — Tasarım Özeti

## Çekirdek Döngü
Bölümü keşfet → düşmanlardan ve gizli alanlardan **Öz** topla → Öz harcayarak hayvana dönüş → o formun yeteneğiyle yeni yollar aç / savaş → çıkışa ulaş.

Dönüşüm kuralları:
- Dönüşüm tek seferlik Öz harcar; forma girince süre limiti yok.
- Form ölürse harcanan Öz kaybolur ve bir önceki ucuz forma düşersin (sinek her zaman bedava geri dönüş).
- Gönüllü form bırakma Öz'ün yarısını iade eder → "pahalı formu ne zaman bırakmalı" kararı stratejinin merkezi.
- Bölüm başı Öz taşıma limiti var (ilerledikçe artar) → ejderhayı her yerde açamazsın.

## Stat Tablosu (1-10 ölçek)
| # | Karakter | Öz | Can | Hasar | Hız | Zıplama | Özel Yetenek | Stratejik Rol |
|---|---|---|---|---|---|---|---|---|
| 01 | Sinek | 1 | 1 | 1 | 7 | uçuş | Serbest uçuş, dar deliklerden geçer | Bedava keşif/gözcü; ölümü ucuz |
| 02 | Örümcek | 2 | 3 | 3 | 5 | 6 | Duvara tırmanma + ağ köprü/tuzak | Dikey erişim, düşman yavaşlatma |
| 03 | P. Devesi | 2 | 3 | 6 | 5 | 5 | Parry: doğru zamanlama hasarı yansıtır | Beceri bazlı düellocu, az canla çok iş |
| 04 | K. Aslanı | 2 | 4 | 5 | 3 | 2 | Kuma/gevşek zemine kazılma, çukur tuzağı | Pusucu; devriye düşmanlarını eler |
| 05 | Akrep | 2 | 4 | 5 | 4 | 3 | Zehir iğnesi: hasar üstüne süreli hasar | Tank-kıran; kalın düşmanlara ekonomik cevap |
| 06 | Kurbağa | 3 | 4 | 3 | 4 | 9 | Dil kancası (grapple) + süper zıplama | Dikey/yatay traversal ustası |
| 07 | Kuş | 3 | 3 | 4 | 8 | uçuş | Dalış saldırısı: yükseklik = hasar | Hızlı harita geçişi + vurkaç |
| 08 | Yarasa | 3 | 3 | 3 | 7 | uçuş | Ekolokasyon: karanlık bölgeleri ve gizli geçitleri gösterir | Karanlık bölgelerin anahtarı |
| 09 | Aksolotl | 3 | 5 | 2 | 3 | 3 | Su solunumu + duran süre can yeniler | Su bölümleri + checkpoint arası şifa |
| 10 | Bukalemun | 3 | 3 | 4 | 4 | 4 | Kamuflaj (düşman görmez) + uzun dil ile eşya çekme | Sızma; savaşmadan geçiş |
| 11 | Kirpi | 3 | 5 | 4 | 3 | 3 | Diken zırh: temas eden hasar alır; top gibi yuvarlanma | Savunmacı; dar koridor temizliği |
| 12 | Slime | 3 | 4 | 2 | 2 | 2 | İkiye bölünme: klon düğmeye basar / feda edilir | Puzzle anahtarı; tek kullanımlık beden |
| 13 | Y. Balığı | 4 | 4 | 6 | 6* | 2 | Elektrik alanı: sudaki her şeye hasar; su altı hız (*suda 9) | Su savaşının kralı |
| 14 | Kedi | 4 | 4 | 5 | 7 | 7 | 9 can: ölümcül hasarda 1 canla dirilir (9 şarj) | Riskli platform bölümlerinin sigortası |
| 15 | Geyik | 5 | 6 | 6 | 6 | 5 | Boynuz şarjı: duvar kırar, düşman fırlatır | Kırılabilir engel + kalabalık dağıtma |
| 16 | Ahtapot | 5 | 5 | 4 | 4 | 3 | Şekil esnetme: dar borulardan geçer; mürekkep kör eder | Erişilmez alanlar + kaçış |
| 17 | Kurt | 6 | 6 | 7 | 8 | 6 | Sürü çağrısı: 2 hayalet kurt 10 sn savaşır | Sürekli savaş; DPS omurgası |
| 18 | Kartal | 8 | 6 | 7 | 9 | uçuş | Yüksek uçuş + nesne/düşman kapıp bırakma | Hava hakimiyeti; taşıma puzzle'ları |
| 19 | Ayı | 8 | 9 | 9 | 4 | 3 | Kükreyiş sersemletir; ağır engelleri parçalar | Yürüyen kale; boss dövücü |
| 20 | Ejderha | 10 | 10 | 10 | 6 | uçuş | Alev nefesi (alan hasarı) + tüm engel tiplerini aşar | Final formu; "kazandın" fantezisi |

## Stratejik Katmanlar
1. **Öz ekonomisi:** Bölümdeki toplam Öz sınırlı. Ejderha (10) mı, kurt+kurbağa (6+3) mı? Tek pahalı form vs esnek kombinasyon gerilimi her bölümde tekrarlanır.
2. **Traversal kapıları:** Her yol bir yetenek ister — su → 09/13/16, karanlık → 08, dar geçit → 01/16, kırılabilir duvar → 15/19/20, yükseklik → uçanlar. Aynı bölümde birden çok rota, farklı form bütçeleriyle açılır.
3. **Counter sistemi:** Zırhlı düşman → zehir (05), kalabalık → alan hasarı (17/20), tek güçlü boss → parry (03) veya tank (19). Ucuz formların geç oyunda bile counter değeri var — güç enflasyonu yok.
4. **Risk yönetimi:** Pahalı formla ölmek Öz'ü yakar; kedi (14) sigortası veya gönüllü bırakıp yarı iade almak riski dengeler. "Boss'a girmeden önce formu boz, Öz'ü cebe koy" gibi kararlar üst düzey oyun.
5. **Kademe kimliği:** I = harcanabilir araçlar, II = uzman aletler, III = savaş atları, IV = bölüm sonu güç fantezisi. Orijinal arena tasarımındaki Öz maliyetleri korunur.

## İlk Prototip Önerisi
3 formla dikey dilim: **Sinek (keşif) + Kurbağa (traversal) + Kirpi (savaş)** — üçü de ucuz, üç sistemi (uçuş, grapple, savunma) test eder. `Unity/creatures.json` hazır; `PlatformerAnimator` his ayarları README'deki tabloya göre.
