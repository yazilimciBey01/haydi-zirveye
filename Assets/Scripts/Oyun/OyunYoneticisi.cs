using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Oyun sahnesinin akışı: Oyun ⇄ Duraklatıldı → Bitti (durum makinesi).
/// Normal modda kontrol noktaları vardır; Zor modda yoktur (proje önerisindeki "yüksek riskli tırmanış").
///
/// SOLID notları:
///  - S: Görsel tema (YukseklikTemasi) ve bölüm duyurusu (BolumDuyurucu) ayrı bileşenlerdir; burada yalnız oyun akışı var.
///  - D: Arayüze IOyunArayuzu, süre kaydına ISureKaydi üzerinden bağlıdır; somut sınıfları bilmez.
///  - Gözlemci (Observer): Ses gibi sistemler bu sınıfın olaylarını dinler; yönetici onları çağırmaz.
/// </summary>
public class OyunYoneticisi : MonoBehaviour
{
    public enum Durum { Giris, Oyun, Duraklatildi, Bitti }

    public const string MenuSahnesi = "AnaMenu";
    public const string OyunSahnesi = "Parkur";

    public static OyunYoneticisi Ornek { get; private set; }

    public OyuncuKontrol oyuncu;
    public KameraTakip kamera;
    [Tooltip("IOyunArayuzu uygulayan bileşen (Arayuz).")]
    public MonoBehaviour arayuzBileseni;
    public BolumDuyurucu bolumDuyurucu;
    [Tooltip("Oyuncu haritanın dışına bu yüksekliğin altına düşerse geri ışınlanır.")]
    public float dusmeSiniriY = -30f;

    // ---- Olaylar (dinleyenler: SesYoneticisi vb.) ----
    public event Action OyunBasladi;
    public event Action KontrolNoktasiAlindi;
    public event Action<float> Dustu;          // düşülen metre
    public event Action<OyunSonucu> Bitti;

    public Durum Su { get; private set; } = Durum.Giris;
    public bool ZorMod { get; private set; }
    public float Sure { get; private set; }
    public int DususSayisi { get; private set; }
    public float EnYuksek { get; private set; }
    public float ZirveY { get; private set; } = 1f;

    IOyunArayuzu arayuz;
    ISureKaydi sureKaydi;
    Vector3 baslangicNoktasi;
    float baslangicYonu;
    KontrolNoktasi sonNokta;
    bool fareKilitlendi; // tarayıcıda kilit bir kez alındı mı (kendiliğinden düşerse duraklat)

    // Proje "Enter Play Mode Options" ile domain reload'u kapattığı için statikleri elle sıfırla.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void StatikleriSifirla()
    {
        Ornek = null;
        Ayarlar.Sifirla();
    }

    void Awake()
    {
        Ornek = this;
        Time.timeScale = 1f;
        arayuz = arayuzBileseni as IOyunArayuzu;
        sureKaydi = PlayerPrefsSureKaydi.Varsayilan;
        if (bolumDuyurucu) bolumDuyurucu.BolumeGirildi += (no, ad) => Bildir($"{no + 1}. BÖLÜM — {ad}");
        oyuncu.YuksektenDustu += DusmeBildir;
    }

    void Start()
    {
        baslangicNoktasi = oyuncu.transform.position;
        baslangicYonu = oyuncu.transform.eulerAngles.y;
        if (Zirve.Ornek) ZirveY = Mathf.Max(1f, Zirve.Ornek.transform.position.y);
#if UNITY_WEBGL && !UNITY_EDITOR
        // Tarayıcıda daha hafif: çimen daha kısa mesafeye kadar çizilir.
        if (Terrain.activeTerrain) Terrain.activeTerrain.detailObjectDistance = 80f;
#endif
        OyunaBasla();
    }

    void OyunaBasla()
    {
        ZorMod = Ayarlar.ZorMod;
        Su = Durum.Oyun;
        Sure = 0f;
        DususSayisi = 0;
        EnYuksek = 0f;
        oyuncu.Isinla(baslangicNoktasi, baslangicYonu);
        oyuncu.KontrolAktif = true;
        if (kamera)
        {
            kamera.ArkayaGec();
            kamera.mod = KameraTakip.Mod.Takip; // açılış turundan oyuncunun arkasına yumuşak geçiş
        }
        FareKilidi(true);
        arayuz?.OyunGoster();
        OyunBasladi?.Invoke();
        Bildir(ZorMod ? "Zor mod: kontrol noktası yok, düştüğün yerden devam!" : "Zirveye tırman!  Shift ile koşabilirsin.");
    }

    void Update()
    {
        var k = Keyboard.current;
        var gp = Gamepad.current;
        bool menuTusu = (k != null && k.escapeKey.wasPressedThisFrame) || (gp != null && gp.startButton.wasPressedThisFrame);

        switch (Su)
        {
            case Durum.Oyun:
                Sure += Time.deltaTime;
                float y = oyuncu.transform.position.y;
                EnYuksek = Mathf.Max(EnYuksek, y);
                if (menuTusu) Duraklat();
                else if ((k != null && k.rKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame)) GeriDon();
                // Tarayıcıda Esc fare kilidini tarayıcı bırakır ve tuş oyuna ulaşmayabilir: kilit düşerse duraklat.
                if (Cursor.lockState == CursorLockMode.Locked) fareKilitlendi = true;
                else if (fareKilitlendi && Application.platform == RuntimePlatform.WebGLPlayer)
                {
                    fareKilitlendi = false;
                    Duraklat();
                    break;
                }
                // Alt-Tab sonrası (ya da tarayıcıda ilk tıklamada) fareyi yakala
                if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) FareKilidi(true);
                if (y < dusmeSiniriY) GeriDon();
                break;
            case Durum.Duraklatildi:
                if (menuTusu) Devam();
                break;
        }
    }

    // ---------------- Duraklatma / sahne geçişleri ----------------

    public void Duraklat()
    {
        if (Su != Durum.Oyun) return;
        Su = Durum.Duraklatildi;
        fareKilitlendi = false;
        Time.timeScale = 0f;
        oyuncu.KontrolAktif = false;
        FareKilidi(false);
        arayuz?.DuraklatGoster();
    }

    public void Devam()
    {
        if (Su != Durum.Duraklatildi) return;
        Su = Durum.Oyun;
        Time.timeScale = 1f;
        oyuncu.KontrolAktif = true;
        FareKilidi(true);
        arayuz?.OyunGoster();
    }

    public void YenidenBasla()
    {
        YaridaKaydet();
        Time.timeScale = 1f;
        SceneManager.LoadScene(OyunSahnesi);
    }

    public void AnaMenu()
    {
        YaridaKaydet();
        Time.timeScale = 1f;
        SceneManager.LoadScene(MenuSahnesi);
    }

    void OnApplicationQuit() => YaridaKaydet();

    /// <summary>Bitirmeden çıkılırsa "son oynanan süre" yine kaydedilir (tamamlanmadı olarak).</summary>
    void YaridaKaydet()
    {
        if ((Su == Durum.Oyun || Su == Durum.Duraklatildi) && Sure > 1f)
        {
            sureKaydi.DenemeKaydet(Sure, false, ZorMod);
            Su = Durum.Bitti;
        }
    }

    // ---------------- Oyun içi olaylar ----------------

    /// <summary>R tuşu: Normal modda son kontrol noktasına, Zor modda başlangıca döner.</summary>
    void GeriDon()
    {
        if (!ZorMod && sonNokta) oyuncu.Isinla(sonNokta.DonusNoktasi, sonNokta.transform.eulerAngles.y);
        else oyuncu.Isinla(baslangicNoktasi, baslangicYonu);
    }

    public void KontrolNoktasiAl(KontrolNoktasi kn)
    {
        if (Su != Durum.Oyun || ZorMod || kn == sonNokta) return;
        sonNokta = kn;
        kn.Aktiflestir();
        Bildir("Kontrol noktası kaydedildi");
        KontrolNoktasiAlindi?.Invoke();
    }

    /// <summary>Oyuncu yüksekten düşüp yere indiğinde (OyuncuKontrol.YuksektenDustu olayı).</summary>
    void DusmeBildir(float metre)
    {
        if (Su != Durum.Oyun) return;
        DususSayisi++;
        Dustu?.Invoke(metre);
    }

    public void Bitir()
    {
        if (Su != Durum.Oyun) return;
        Su = Durum.Bitti;
        oyuncu.KontrolAktif = false;
        bool rekor = sureKaydi.DenemeKaydet(Sure, true, ZorMod);
        FareKilidi(false);
        var sonuc = new OyunSonucu(Sure, DususSayisi, rekor, sureKaydi.RekorSure(ZorMod), ZorMod);
        arayuz?.BitisGoster(sonuc);
        Bitti?.Invoke(sonuc);
    }

    public void Bildir(string m) => arayuz?.Bildirim(m);

    static void FareKilidi(bool kilitli)
    {
        Cursor.lockState = kilitli ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !kilitli;
    }
}
