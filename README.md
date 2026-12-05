# Haydi Zirveye!

Dev boyutlu gündelik eşyaların üstünden gökyüzüne tırmanılan 3B platform oyunu.
Yatak odasından başlayıp çalışma masası, mutfak, sokak ve binaların üstünden geçerek bulutlardaki kupaya ulaş.
Tek bir hatalı zıplama seni aşağı düşürebilir!

*Oyun Tasarımı ve Programlama dersi dönem projesi.*

## Oynamak

- **Tarayıcıda (WebGL):** https://hafiz-01.itch.io/haydi-zirveye (masaüstü tarayıcı; klavye ve fare gerekir)
- **Unity'de:** Unity **6000.6.12f1** ile projeyi aç, `Assets/Scenes/AnaMenu.unity` sahnesinden ▶ Play.

## Kontroller

| Tuş | İş |
|---|---|
| W A S D / ok tuşları | Yürü (havada da yön verilir) |
| Shift | Koş |
| Boşluk | Zıpla (basılı tutarsan daha yükseğe) |
| Fare / tekerlek | Kamera / yakınlaştır |
| R | Son kontrol noktası (Normal zorluk) |
| Esc | Duraklat |

## Özellikler

- 2 sahne: **Ana Menü** ve **Parkur** (6 bölüm: Yatak Odası, Çalışma Masası, Mutfak, Sokak, Binalar, Gökyüzü)
- 10+ platform türü: hareketli, dönen, trambolin, kaygan, çöken, yanıp sönen, basılan klavye tuşları, yürüyen bant, rüzgâr, sarkaç
- Süre sistemi: anlık süre, **Rekor Süre** (Normal/Zor), **Son Oynanan Süre**
- Yükseldikçe değişen gökyüzü teması ve artan zorluk
- Animasyonlu karakter, menü ve oyun müziği, kodla sentezlenen efekt sesleri
- Otomatik test botu (parkurun baştan sona oynanabilirliğini doğrular)

## Proje yapısı

```
Assets/Scripts/
  Oyuncu/        Karakter hareketi, kamera, animasyon, girdi (IOyuncuGirdisi)
  Platformlar/   Platform türleri (Yuzey temel sınıfı, IZiplatici ...)
  Oyun/          Oyun akışı, arayüz, ses, süre kaydı, tema, bölüm duyurusu
  Arayuzler/     ISesServisi, IOyunArayuzu, ISureKaydi
  Menu/          Ana menü sahnesi bileşenleri
  Editor/        Parkur kurucusu, WebGL derleyici, otomatik test
  Test/          Otomatik test botu
```

Parkur, Unity menüsünden **Haydi Zirveye → Parkuru Oluştur** ile yeniden üretilebilir; WebGL için **Haydi Zirveye → WebGL Derle**.
Ayrıntılı tasarım belgesi: [OYUN_TASARIMI.md](OYUN_TASARIMI.md)

## Ekip

| Üye | Rol |
|---|---|
| Abdullah Karataşlıoğlu | Yazılımcı — karakter kontrolcüsü, süre takip sistemi |
| Murat Abay | Bölüm Tasarımcısı — 3B çevre, sahneler, platform dizilimi |
| Ahmet Soyyiğit | UI/UX & Ses — ana menü, süre/skor arayüzü, müzikler |

## Kaynaklar ve lisanslar

- 3B modeller ve dokular: [Poly Haven](https://polyhaven.com) — CC0
- Karakter ve animasyonları: Quaternius, [Animated Human](https://opengameart.org/content/animated-human-low-poly) — CC0
- Müzik: Cleyton Kauffman, [Adventure Theme](https://opengameart.org/content/adventure-theme) — CC0; TinyWorlds, [Happy Adventure Loop](https://opengameart.org/content/happy-adventure-loop) — CC0
- Yazı tipleri: Baloo 2 ve Nunito (Google Fonts) — SIL Open Font License
