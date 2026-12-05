using UnityEngine;

/// <summary>
/// Müzik (menü / oyun arasında yumuşak geçiş) ve efekt sesleri.
/// Efekt sesleri dosyadan değil, kodla sentezlenir (lisans derdi yok, öğretici).
/// </summary>
public class SesYoneticisi : MonoBehaviour, ISesServisi
{
    public static SesYoneticisi Ornek { get; private set; }

    public AudioClip menuMuzigi;
    public AudioClip oyunMuzigi;

    AudioSource muzikA, muzikB, efekt;
    AudioSource aktifMuzik;
    float gecis = 1f;

    AudioClip ziplama, inis, yaylanma, kontrol, tik, dusus, bitis, adim;
    OyuncuKontrol oyuncu;
    float adimSayac;

    void Awake()
    {
        Ornek = this;
        muzikA = YeniKaynak(true);
        muzikB = YeniKaynak(true);
        efekt = YeniKaynak(false);
        aktifMuzik = muzikA;

        ziplama = Uret("Ziplama", 0.18f, t => Sin(Mathf.Lerp(320f, 720f, t / 0.18f), t) * Zarf(t, 0.005f, 14f) * 0.5f);
        inis = Uret("Inis", 0.16f, t => Gurultu() * Zarf(t, 0.002f, 35f) * 0.6f, filtre: 0.12f);
        yaylanma = Uret("Yaylanma", 0.5f, t => Sin(170f + 260f * t + 40f * Mathf.Sin(t * 70f), t) * Zarf(t, 0.005f, 6f) * 0.55f);
        kontrol = Uret("Kontrol", 0.55f, t => Arpej(t, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f) * 0.4f);
        bitis = Uret("Bitis", 1.4f, t => Arpej(t, new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1568f }, 0.13f, 3f) * 0.4f);
        tik = Uret("Tik", 0.05f, t => Sin(1400f, t) * Zarf(t, 0.001f, 80f) * 0.35f);
        dusus = Uret("Dusus", 0.7f, t => Sin(Mathf.Lerp(520f, 160f, t / 0.7f), t) * Zarf(t, 0.02f, 3f) * 0.35f);
        adim = Uret("Adim", 0.07f, t => Gurultu() * Zarf(t, 0.002f, 60f) * 0.25f, filtre: 0.25f);
    }

    void Start()
    {
        Ayarlar.Degisti += SesleriGuncelle;
        SesleriGuncelle();
        var oy = OyunYoneticisi.Ornek;
        if (oy)
        {
            // Gözlemci deseni: yönetici sesi çağırmaz; ses yöneticinin olaylarını dinler.
            oy.OyunBasladi += OyunMuzigi;
            oy.KontrolNoktasiAlindi += KontrolNoktasi;
            oy.Dustu += _ => Dusus();
            oy.Bitti += _ => Bitis();
            if (oy.oyuncu) OyunculaBagla(oy.oyuncu);
            if (oy.Su == OyunYoneticisi.Durum.Oyun) OyunMuzigi(); // oyun bizden önce başladıysa
        }
    }

    void OyunculaBagla(OyuncuKontrol o)
    {
        oyuncu = o;
        oyuncu.Zipladi += () => Cal(ziplama, 0.9f, 1.1f);
        oyuncu.Indi += hiz => { if (hiz > 4f) Cal(inis, 0.9f, 1.1f, Mathf.Clamp01(hiz / 20f) + 0.3f); };
        oyuncu.Firlatildi += () => Cal(yaylanma, 0.95f, 1.05f);
    }

    void OnDestroy() => Ayarlar.Degisti -= SesleriGuncelle;

    void Update()
    {
        // Müzik geçişi
        if (gecis < 1f)
        {
            gecis = Mathf.MoveTowards(gecis, 1f, Time.unscaledDeltaTime / 1.5f);
            var diger = aktifMuzik == muzikA ? muzikB : muzikA;
            aktifMuzik.volume = Ayarlar.MuzikSesi * 0.5f * gecis;
            diger.volume = Ayarlar.MuzikSesi * 0.5f * (1f - gecis);
            if (gecis >= 1f) diger.Stop();
        }

        // Ayak sesleri
        if (oyuncu && oyuncu.Yerde && oyuncu.KontrolAktif)
        {
            float hiz = new Vector2(oyuncu.Hiz.x - oyuncu.YuzeyHizi.x, oyuncu.Hiz.z - oyuncu.YuzeyHizi.z).magnitude;
            if (hiz > 1f)
            {
                adimSayac -= Time.deltaTime * hiz;
                if (adimSayac <= 0f)
                {
                    Cal(adim, 0.8f, 1.2f, 0.6f);
                    adimSayac = 2.4f;
                }
            }
        }
    }

    public void MenuMuzigi() => MuzikDegistir(menuMuzigi);
    public void OyunMuzigi() => MuzikDegistir(oyunMuzigi);
    public void Tik() => Cal(tik, 1f, 1f);
    public void KontrolNoktasi() => Cal(kontrol, 1f, 1f);
    public void Dusus() => Cal(dusus, 0.95f, 1.05f);
    public void Bitis() => Cal(bitis, 1f, 1f);

    void MuzikDegistir(AudioClip c)
    {
        if (!c || aktifMuzik.clip == c) return;
        aktifMuzik = aktifMuzik == muzikA ? muzikB : muzikA;
        aktifMuzik.clip = c;
        aktifMuzik.volume = 0f;
        aktifMuzik.Play();
        gecis = 0f;
    }

    void Cal(AudioClip c, float minPitch, float maxPitch, float hacim = 1f)
    {
        efekt.pitch = Random.Range(minPitch, maxPitch);
        efekt.PlayOneShot(c, hacim);
    }

    void SesleriGuncelle()
    {
        efekt.volume = Ayarlar.EfektSesi;
        if (gecis >= 1f) aktifMuzik.volume = Ayarlar.MuzikSesi * 0.5f;
    }

    AudioSource YeniKaynak(bool dongu)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = dongu;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        return s;
    }

    // ---------------- Basit ses sentezi ----------------
    const int Ornekleme = 44100;

    static float Sin(float frekans, float t) => Mathf.Sin(2f * Mathf.PI * frekans * t);
    static float Gurultu() => Random.value * 2f - 1f;
    static float Zarf(float t, float atak, float sonum) => Mathf.Clamp01(t / atak) * Mathf.Exp(-t * sonum);

    static float Arpej(float t, float[] notalar, float aralik, float sonum = 7f)
    {
        float toplam = 0f;
        for (int i = 0; i < notalar.Length; i++)
        {
            float b = t - i * aralik;
            if (b < 0f) continue;
            float dalga = Mathf.PingPong(notalar[i] * b * 4f, 2f) - 1f; // üçgen dalga
            toplam += dalga * Zarf(b, 0.004f, sonum);
        }
        return toplam / 2f;
    }

    static AudioClip Uret(string ad, float sure, System.Func<float, float> f, float filtre = 1f)
    {
        int n = Mathf.CeilToInt(sure * Ornekleme);
        var veri = new float[n];
        float onceki = 0f;
        for (int i = 0; i < n; i++)
        {
            float x = f(i / (float)Ornekleme);
            onceki += (x - onceki) * filtre; // tek kutuplu alçak geçiren süzgeç (yumuşatma)
            veri[i] = onceki;
        }
        var c = AudioClip.Create(ad, n, 1, Ornekleme, false);
        c.SetData(veri, 0);
        return c;
    }
}
