# Haydi Zirveye! — Oyun Tasarım Belgesi

## Fikir
Minicik bir karakter, dev boyutlu gündelik eşyaların üstünden gökyüzüne tırmanır.
Yatak odasından başlar; çalışma masası, mutfak, sokak ve binaların üstünden geçip bulutlardaki kupaya ulaşır.
Tür: 3B tırmanma platform oyunu (third-person). Hedef: zirveye en kısa sürede, en az düşüşle çıkmak.

## Kontroller
| Tuş | İş |
|---|---|
| W A S D / ok tuşları | Yürü (kameraya göre) |
| Shift | Koş (daha hızlı, daha uzun zıplama; görüş açısı genişler) |
| Boşluk | Zıpla (basılı tutarsan daha yükseğe) |
| Fare | Kamerayı çevir (önce oyun ekranına tıkla) |
| Tekerlek | Kamerayı yaklaştır / uzaklaştır |
| R | Son kontrol noktasına dön |
| Esc | Oyunu duraklat (devam / yeniden başla / ayarlar / ana menü) |
| Gamepad | Sol çubuk + A tuşu da çalışır |

## Menü ve arayüz
- **Ana menü:** kamera parkurun etrafında sinematik tur atar. Oyna, Zorluk (Normal/Zor), Ayarlar, Nasıl Oynanır, Çıkış. En iyi süreler kaydedilir.
- **Ayarlar:** fare hassasiyeti, ters fare, görüş açısı, müzik ve efekt sesi, grafik kalitesi, tam ekran (kalıcı olarak kaydedilir).
- **Oyun içi ekran:** yükseklik, hedef yükseklik, süre, düşüş sayısı, sağda ilerleme çubuğu (beyaz çizgi = rekor yükseklik), koşu göstergesi, bildirimler.
- **Bitiş ekranı:** süre, düşüş, en iyi süre, "Yeni rekor!" rozeti.
- **Ses:** menü ve oyun müziği arasında yumuşak geçiş; zıplama, iniş, yaylanma, adım, kontrol noktası, düşüş ve bitiş sesleri kodla sentezlenir.
- **Görüntü:** animasyonlu insan karakter, rüzgârda sallanan çimen ve çiçekli arazi, kayalar ve bitkiler, bulutlar, gökyüzü, bloom / ton eşleme / vinyet efektleri.

## Bölümler
1. **Yatak Odası:** kitaplar, valiz, komodin, çalar saat, **zıplatan yatak** (kitaplığın tepesine fırlatır), çöken not defterleri ve karton kutu, kayan klasör, dev silgi, **kalem köprüsü**, sandalye, okul sırası.
2. **Çalışma Masası:** **basınca çöken tuşlu klavye**, dönen oyun kolu, **yanıp sönen televizyonlar**, **dev hoparlörün rüzgârıyla** sallanan cetvel, dönen satranç tahtası, **kitap asansörü**, ofis masası.
3. **Mutfak:** masa, çay takımı, pasta, çöken kruvasan, elma, zıplatan limon, **buz gibi kaygan yağlı tahta ve tava**, dönen kase, **yürüyen bant**, kibrit kutusu, mikrodalga.
4. **Sokak:** **ileri geri giden araba**, dönen lastik, yangın musluğu, beton bariyer, çöp kutusu, **yuvarlanan varil**, kasalar, **dev topların sallandığı köprü**, elektrik kutusu.
5. **Binalar:** **balkonlardan tırmanılan, havada duran tuğla bina**, ahşap rampa, **kaygan rampa**, zıplatan kanepe ve lastik ördek.
6. **Gökyüzü:** dönen tavan vantilatörü, futbol topu, kayan sandık, son engeller, **zirve adası ve kupa**.

## Platform türleri (mekanikler)
| Tür | Davranış | Script |
|---|---|---|
| Sabit | Üstünde durulur | — |
| Hareketli | İki nokta arasında gider gelir (asansör dahil) | `HareketliPlatform` |
| Dönen | Ekseni etrafında döner, oyuncuyu taşır | `DonenPlatform` |
| Zıplatan | Oyuncuyu yukarı fırlatır | `ZiplatmaPlatformu` |
| Kaygan | Kontrol zor, rampada aşağı kaydırır | `BuzPlatform` |
| Çöken | Basınca titrer, düşer, sonra geri gelir | `CokenPlatform` |
| Yanıp sönen | Belli aralıklarla kaybolur | `YanipSonenPlatform` |
| Basılan tuş | Basınca çöker | `BasilanTus` |
| Yürüyen bant | Oyuncuyu bir yöne sürükler | `YuruyenBant` |
| Rüzgâr | Oyuncuyu yana iter, dalga dalga eser | `RuzgarAlani` |
| Sarkaç | Sallanır, çarptığı oyuncuyu savurur | `SarkacEngel` |
| Kontrol noktası | Dönüş noktasını kaydeder | `KontrolNoktasi` |

## Otomatik test (oyun botu)
Parkurun baştan sona oynanabilir olduğu bir botla test edilir. Bot her platformdan bir sonrakine koşup zıplar;
ulaşamadığı geçişleri, karakterin boyunu/görünürlüğünü ve ekran görüntülerini `Logs/OtoTest/` klasörüne yazar.
Çalıştırmak için (Unity kapalıyken):
```
~/Unity/Hub/Editor/6000.6.12f1/Editor/Unity -batchmode -projectPath "~/Haydi Zirveye" -executeMethod OtoTest.Calistir -otoTest -logFile test.log
```

## Zorluk ayarı
- Ana menüde **Zorluk: Zor** seçilirse kontrol noktası yoktur, düşen en başa döner. Her zorluğun rekoru ayrı tutulur.
- `Oyuncu > OyuncuKontrol` içinde hız, zıplama gücü ve yerçekimi Inspector'dan değiştirilebilir.
- Parkur `Assets/Scripts/Editor/ParkurOlusturucu.cs` içinde liste halinde tanımlıdır; bir satır değiştirip
  menüden yeniden oluşturmak yeterlidir.

## Kaynakça
- 3B modeller ve dokular: **Poly Haven** (https://polyhaven.com) — CC0
- Karakter ve animasyonları: **Quaternius**, "Animated Human" (https://opengameart.org/content/animated-human-low-poly) — CC0
- Menü müziği: **Cleyton Kauffman**, "Adventure Theme" (https://opengameart.org/content/adventure-theme) — CC0
- Oyun müziği: **TinyWorlds**, "Happy Adventure Loop" (https://opengameart.org/content/happy-adventure-loop) — CC0
- Yazı tipleri: **Baloo 2** ve **Nunito** (Google Fonts) — SIL Open Font License
- Efekt sesleri, çimen/çiçek dokuları ve arayüz görselleri bu proje için kodla üretilmiştir.
Klavye, kalem, cetvel, bant, bina ve rampalar Unity'nin temel şekilleriyle kodla üretilmiştir.
