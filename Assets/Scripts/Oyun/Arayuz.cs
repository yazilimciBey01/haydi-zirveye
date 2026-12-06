using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// İki sahnede de kullanılan arayüz (görünüm: Assets/UI/Arayuz.uxml + Arayuz.uss).
///  - Ana Menü sahnesi (menuSahnesi = true): Oyuna Başla, Kontroller, Ayarlar, Çıkış; Rekor Süre ve Son Oynanan Süre.
///  - Oyun sahnesi: anlık süre sayacı ve yükseklik (HUD), duraklatma menüsü, bitiş ekranı.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class Arayuz : MonoBehaviour, IOyunArayuzu
{
    [Tooltip("Ana menü sahnesinde işaretli; oyun sahnesinde kapalı.")]
    public bool menuSahnesi;

    VisualElement menu, hud, duraklat, ayarlar, kontroller, bitis, perde;
    VisualElement ilerlemeDolu, ilerlemeRekor;
    Label hudYukseklik, hudHedef, hudSure, hudDusus, bildirim, kosu;
    Label rekorNormal, rekorZor, sonSure, sonNot, bitisSure, bitisDusus, bitisRekor, bitisRozet;
    Button btnZorluk;
    VisualElement ayarlarDonus; // Ayarlar kapanınca hangi ekrana dönülecek
    IVisualElementScheduledItem bildirimZamanlayici;
    bool hazir;

    OyunYoneticisi Oy => OyunYoneticisi.Ornek;
    static ISesServisi Ses => SesYoneticisi.Ornek;
    static ISureKaydi Kayit => PlayerPrefsSureKaydi.Varsayilan;

    void OnEnable() => Kur();

    void Start()
    {
        Kur();
        if (!menuSahnesi) return;
        Time.timeScale = 1f;
        UnityEngine.Cursor.lockState = CursorLockMode.None; // oyundan dönünce fare serbest kalsın
        UnityEngine.Cursor.visible = true;
        MenuGoster();
        Ses?.MenuMuzigi();
    }

    void Kur()
    {
        if (hazir) return;
        var kok = GetComponent<UIDocument>().rootVisualElement;
        if (kok == null || kok.Q("menu") == null) return; // belge henüz kurulmadı; Start tekrar dener

        menu = kok.Q("menu");
        hud = kok.Q("hud");
        duraklat = kok.Q("duraklat");
        ayarlar = kok.Q("ayarlar");
        kontroller = kok.Q("kontroller");
        bitis = kok.Q("bitis");
        perde = kok.Q("perde");
        ilerlemeDolu = kok.Q("ilerlemeDolu");
        ilerlemeRekor = kok.Q("ilerlemeRekor");
        hudYukseklik = kok.Q<Label>("hudYukseklik");
        hudHedef = kok.Q<Label>("hudHedef");
        hudSure = kok.Q<Label>("hudSure");
        hudDusus = kok.Q<Label>("hudDusus");
        bildirim = kok.Q<Label>("bildirim");
        kosu = kok.Q<Label>("kosu");
        rekorNormal = kok.Q<Label>("rekorNormal");
        rekorZor = kok.Q<Label>("rekorZor");
        btnZorluk = kok.Q<Button>("btnZorluk");
        sonSure = kok.Q<Label>("sonSure");
        sonNot = kok.Q<Label>("sonNot");
        bitisSure = kok.Q<Label>("bitisSure");
        bitisDusus = kok.Q<Label>("bitisDusus");
        bitisRekor = kok.Q<Label>("bitisRekor");
        bitisRozet = kok.Q<Label>("bitisRozet");

        // Ana menü
        Bagla(kok, "btnBasla", () => SceneManager.LoadScene(OyunYoneticisi.OyunSahnesi));
        Bagla(kok, "btnZorluk", () => { Ayarlar.ZorMod = !Ayarlar.ZorMod; ZorlukYazisi(); });
        Bagla(kok, "btnKontroller", () => Tek(kontroller));
        Bagla(kok, "btnAyarlar", () => AyarlariAc(menu));
        Bagla(kok, "btnCikis", Cikis);
        // Duraklatma
        Bagla(kok, "btnDevam", () => Oy?.Devam());
        Bagla(kok, "btnYeniden", () => Oy?.YenidenBasla());
        Bagla(kok, "btnAyarlar2", () => AyarlariAc(duraklat));
        Bagla(kok, "btnAnaMenu", () => Oy?.AnaMenu());
        // Ayarlar / kontroller
        Bagla(kok, "btnGeri", () => Tek(ayarlarDonus ?? menu, ayarlarDonus == duraklat));
        Bagla(kok, "btnGeri2", () => Tek(menu));
        // Bitiş
        Bagla(kok, "btnTekrar", () => Oy?.YenidenBasla());
        Bagla(kok, "btnAnaMenu2", () => Oy?.AnaMenu());

        // Tıklama sesi
        kok.Query<Button>().ForEach(b => b.clicked += () => Ses?.Tik());

        AyarlariBagla(kok);
        ZorlukYazisi();
#if UNITY_WEBGL && !UNITY_EDITOR
        // Tarayıcıda "Çıkış" butonu işe yaramaz: gizle.
        var cikis = kok.Q<Button>("btnCikis");
        if (cikis != null) cikis.style.display = DisplayStyle.None;
#endif
        Tek(null);
        hazir = true;

        // Açılışta siyahtan aç
        perde.schedule.Execute(() => perde.RemoveFromClassList("kapali")).StartingIn(100);
    }

    void Bagla(VisualElement kok, string ad, System.Action is_)
    {
        var b = kok.Q<Button>(ad);
        if (b != null) b.clicked += is_;
        else Debug.LogWarning("Arayüzde buton yok: " + ad);
    }

    static void Cikis()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------ Ekran geçişleri

    /// <summary>Yalnız verilen ekranı (ve istenirse HUD'u) gösterir.</summary>
    void Tek(VisualElement ekran, bool hudAcik = false)
    {
        foreach (var e in new[] { menu, duraklat, ayarlar, kontroller, bitis })
            if (e != ekran) e.style.display = DisplayStyle.None;
        hud.style.display = hudAcik ? DisplayStyle.Flex : DisplayStyle.None;
        if (ekran != null) Goster(ekran);
    }

    static void Goster(VisualElement e)
    {
        e.style.display = DisplayStyle.Flex;
        e.AddToClassList("giris");
        e.schedule.Execute(() => e.RemoveFromClassList("giris")).StartingIn(16);
        e.Q<Button>()?.Focus();
    }

    public void MenuGoster()
    {
        Kur();
        if (!hazir) return;
        rekorNormal.text = Ayarlar.SureYazi(Kayit.RekorSure(false));
        rekorZor.text = Ayarlar.SureYazi(Kayit.RekorSure(true));
        sonSure.text = Ayarlar.SureYazi(Kayit.SonSure);
        sonNot.text = Kayit.SonSure < 0f ? "" :
            $"{(Kayit.SonZor ? "Zor" : "Normal")} · {(Kayit.SonTamamlandi ? "tamamlandı" : "yarıda kaldı")}";
        Tek(menu);
    }

    public void OyunGoster()
    {
        Kur();
        if (!hazir) return;
        Tek(null, true);
        Goster(hud);
    }

    public void DuraklatGoster() => Tek(duraklat, true);

    void AyarlariAc(VisualElement donus)
    {
        ayarlarDonus = donus;
        Tek(ayarlar, donus == duraklat);
    }

    public void BitisGoster(OyunSonucu sonuc)
    {
        bitisSure.text = Ayarlar.SureYazi(sonuc.Sure);
        bitisDusus.text = sonuc.Dusus.ToString();
        bitisRekor.text = Ayarlar.SureYazi(sonuc.RekorSure);
        bitisRozet.text = sonuc.YeniRekor ? "YENİ REKOR!" : (sonuc.ZorMod ? "ZOR MOD" : "TEBRİKLER");
        Tek(bitis);
    }

    public void Bildirim(string mesaj)
    {
        if (bildirim == null) return;
        bildirim.text = mesaj;
        bildirim.AddToClassList("gorunur");
        bildirimZamanlayici?.Pause();
        bildirimZamanlayici = bildirim.schedule.Execute(() => bildirim.RemoveFromClassList("gorunur")).StartingIn(2600);
    }

    // ------------------------------------------------ HUD güncelleme

    void Update()
    {
        if (!hazir || menuSahnesi || Oy == null) return;
        float y = Mathf.Max(0f, Oy.oyuncu.transform.position.y);
        hudYukseklik.text = $"{y:0}";
        hudHedef.text = $"/ {Oy.ZirveY:0} m";
        hudSure.text = Ayarlar.SureYazi(Oy.Sure);
        hudDusus.text = $"Düşüş: {Oy.DususSayisi}";
        ilerlemeDolu.style.height = Length.Percent(Mathf.Clamp01(y / Oy.ZirveY) * 100f);
        ilerlemeRekor.style.bottom = Length.Percent(Mathf.Clamp01(Oy.EnYuksek / Oy.ZirveY) * 100f);
        kosu.EnableInClassList("acik", Oy.oyuncu.Kosuyor);
    }

    // ------------------------------------------------ Ayarlar

    void ZorlukYazisi()
    {
        if (btnZorluk != null) btnZorluk.text = Ayarlar.ZorMod ? "ZORLUK: ZOR" : "ZORLUK: NORMAL";
    }

    void AyarlariBagla(VisualElement kok)
    {
        var hassasiyet = kok.Q<Slider>("ayHassasiyet");
        hassasiyet.value = Ayarlar.FareHassasiyeti;
        hassasiyet.RegisterValueChangedCallback(e => Ayarlar.FareHassasiyeti = e.newValue);

        var tersY = kok.Q<Toggle>("ayTersY");
        tersY.value = Ayarlar.TersY;
        tersY.RegisterValueChangedCallback(e => Ayarlar.TersY = e.newValue);

        var fov = kok.Q<Slider>("ayFov");
        fov.value = Ayarlar.GorusAcisi;
        fov.RegisterValueChangedCallback(e => Ayarlar.GorusAcisi = e.newValue);

        var muzik = kok.Q<Slider>("ayMuzik");
        muzik.value = Ayarlar.MuzikSesi;
        muzik.RegisterValueChangedCallback(e => Ayarlar.MuzikSesi = e.newValue);

        var efekt = kok.Q<Slider>("ayEfekt");
        efekt.value = Ayarlar.EfektSesi;
        efekt.RegisterValueChangedCallback(e => Ayarlar.EfektSesi = e.newValue);

        var kalite = kok.Q<DropdownField>("ayKalite");
        kalite.choices = QualitySettings.names.ToList();
        kalite.index = QualitySettings.GetQualityLevel();
        kalite.RegisterValueChangedCallback(_ => QualitySettings.SetQualityLevel(kalite.index, true));

        var tamEkran = kok.Q<Toggle>("ayTamEkran");
        tamEkran.value = Screen.fullScreen;
        tamEkran.RegisterValueChangedCallback(e => Screen.fullScreen = e.newValue);
    }
}
