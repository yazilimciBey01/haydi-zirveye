using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

/// <summary>
/// Menü: Haydi Zirveye > Parkuru Oluştur
/// Gündelik eşyalardan (Poly Haven modelleri) oluşan, gökyüzüne uzanan tırmanma parkurunu
/// sıfırdan kurar ve Assets/Scenes/Parkur.unity olarak kaydeder.
///
/// Nasıl çalışır: Bir "yürüyücü" (konum + yön) parkur boyunca ilerler. Her adımda bir eşya
/// istenen boyuta ölçeklenir, önceki eşyadan "bosluk" metre ileri ve "yukselis" metre yukarı konur.
/// Eşyanın üst yüzeyi ışın atılarak bulunur; böylece masa, yatak, araba gibi düzensiz şekillerde
/// bile oyuncunun basacağı yer tam istenen yüksekliğe gelir.
/// Zıplama menzili (varsayılan ayarlarla): ~2.2 m yükseklik, düz zeminde ~5 m uzunluk.
/// </summary>
public static class ParkurOlusturucu
{
    const string SahneYolu = "Assets/Scenes/Parkur.unity";
    const string MenuSahneYolu = "Assets/Scenes/AnaMenu.unity";

    // Bölümler (görünen ad, zorluk çarpanı: yükseldikçe boşluklar büyür)
    static readonly string[] bolumGorunenAdlari = { "YATAK ODASI", "ÇALIŞMA MASASI", "MUTFAK", "SOKAK", "BİNALAR", "GÖKYÜZÜ" };
    static readonly float[] bolumZorluklari = { 1.0f, 1.05f, 1.1f, 1.15f, 1.2f, 1.25f };
    static readonly List<int> bolumIlkAdimlari = new List<int>();
    static float zorlukCarpani = 1f;
    static VolumeProfile gorunumProfili;
    const string ModelKlasoru = "Assets/Modeller/PolyHaven";
    const string DokuKlasoru = "Assets/Dokular/PolyHaven";
    const string MalzemeKlasoru = "Assets/Malzemeler";

    enum Ust { Merkez, EnYuksek, EnAlcak }
    // Mesh : modelin gerçek şekli (sabit / kinematik eşyalar)
    // Kutu : modelin dış kabuğu (convex) — fizikle düşen eşyalar için; kutudan çok daha sıkı
    // Sinir: eksenlere hizalı tek kutu (tetikleyiciler için)
    enum Carpisma { Mesh, Kutu, Sinir }

    static Transform kok, bolum;
    static Vector3 konum;     // son platformun basılacak noktası
    static float yon;         // ilerleme yönü (derece)
    static float sonYari;     // son platformun ilerleme yönündeki yarı uzunluğu
    static int knSayac;
    static readonly Dictionary<string, Material> malzemeler = new Dictionary<string, Material>();
    static readonly List<string> uyarilar = new List<string>();

    // Gerçek boşluk ölçümü için önceki platform
    static Collider[] oncekiCollar;
    static Vector3 oncekiNokta;
    static readonly List<Vector3> rota = new List<Vector3>();
    static readonly List<string> boslukRaporu = new List<string>();

    const string KarakterYolu = "Assets/Karakter/Insan.fbx";

    static Quaternion Yonelim => Quaternion.Euler(0f, yon, 0f);
    static Vector3 Ileri => Yonelim * Vector3.forward;
    static Vector3 Sag => Yonelim * Vector3.right;

    // ------------------------------------------------------------------ ANA AKIŞ

    [MenuItem("Haydi Zirveye/Parkuru Oluştur")]
    public static void Olustur()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Haydi Zirveye", "Önce Play modundan çık (▶ tuşuna tekrar bas), sonra parkuru oluştur.", "Tamam");
            return;
        }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var sahne = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        bool eskiArkaYuz = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        malzemeler.Clear();
        uyarilar.Clear();
        knSayac = 0;
        gorunumProfili = null;
        bolumIlkAdimlari.Clear();
        zorlukCarpani = 1f;
        PlayerSettings.productName = "Haydi Zirveye";
        KlasorHazirla(MalzemeKlasoru);

        try
        {
            AssetDatabase.StartAssetEditing();
            NormalHaritalariniAyarla();
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        Ortam();
        var oyuncu = OyuncuOlustur(new Vector3(0f, 1.1f, -6f));
        var kamera = KameraKur(oyuncu.transform);
        var yonetici = new GameObject("OyunYoneticisi").AddComponent<OyunYoneticisi>();
        yonetici.oyuncu = oyuncu;
        yonetici.kamera = kamera;
        yonetici.arayuzBileseni = ArayuzKur(false);
        var tema = yonetici.gameObject.AddComponent<YukseklikTemasi>();
        tema.oyuncu = oyuncu.transform;
        var duyurucu = yonetici.gameObject.AddComponent<BolumDuyurucu>();
        duyurucu.oyuncu = oyuncu;
        yonetici.bolumDuyurucu = duyurucu;
        SesKur();

        kok = new GameObject("Parkur").transform;
        konum = Vector3.zero;
        yon = 0f;
        sonYari = 2f;
        oncekiCollar = null;
        rota.Clear();
        adimKaydi.Clear();
        boslukRaporu.Clear();

        YatakOdasi();
        CalismaMasasi();
        Mutfak();
        Sokak();
        Binalar();
        Gokyuzu();
        ArkaPlanBinalari();

        // Menü kamerası parkurun ortasının etrafında dönsün
        Vector3 merkez = Vector3.zero;
        foreach (var p in rota) merkez += new Vector3(p.x, 0f, p.z);
        merkez /= Mathf.Max(1, rota.Count);
        float yaricap = rota.Count > 0 ? rota.Max(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(merkez.x, merkez.z))) : 50f;
        kamera.menuMerkez = merkez;
        kamera.menuYaricap = yaricap + 45f;
        kamera.menuYukseklik = konum.y * 0.55f;
        kamera.menuBakisYuksekligi = konum.y * 0.45f;

        var veri = kok.gameObject.AddComponent<ParkurVerisi>();
        veri.adimlar = adimKaydi.Select(a => a.t).ToArray();
        veri.yerelNoktalar = adimKaydi.Select(a => a.t ? a.t.InverseTransformPoint(a.nokta) : a.nokta).ToArray();
        veri.dunyaNoktalari = adimKaydi.Select(a => a.nokta).ToArray();
        veri.bolumAdlari = bolumGorunenAdlari.Take(bolumIlkAdimlari.Count).ToArray();
        veri.bolumIlkAdim = bolumIlkAdimlari.Select(i => Mathf.Min(i, adimKaydi.Count - 1)).ToArray();
        duyurucu.parkur = veri;

        Arazi(merkez);
        Bulutlar(merkez, konum.y);

        CarpismasizGorselDenetimi();
        int nesneSayisi = kok.GetComponentsInChildren<Transform>().Length;
        float zirveY = konum.y;
        EditorSceneManager.SaveScene(sahne, SahneYolu);
        MenuSahnesiOlustur();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuSahneYolu, true), // açılış: ana menü
            new EditorBuildSettingsScene(SahneYolu, true)
        };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(MenuSahneYolu); // editörde Play'e basınca menüden başlasın

        Physics.queriesHitBackfaces = eskiArkaYuz;
        foreach (var u in uyarilar) Debug.LogWarning("[Parkur] " + u);
        Debug.Log("[Parkur] Boşluk raporu (gerçek kenar arası mesafe / yükseliş):\n" + string.Join("\n", boslukRaporu));
        Debug.Log($"[Parkur] Hazır! {nesneSayisi} nesne, {knSayac} kontrol noktası, zirve yüksekliği {zirveY:0} m. " +
                  $"Sahneler: {MenuSahneYolu}, {SahneYolu}");
    }

    // ------------------------------------------------------------------ BÖLÜMLER

    static void YatakOdasi()
    {
        Bolum("1 - Yatak Odasi");
        M("decorative_book_set_01", 6f, 1.5f, 1.0f, 0f);
        M("vintage_suitcase", 7f, 2.0f, 1.0f);
        M("ClassicNightstand_01", 8f, 2.2f, 1.0f);
        M("alarm_clock_01", 4.5f, 2.0f, 0.9f);

        var yatak = M("GothicBed_01", 24f, 2.2f, 0.5f, ekYaw: 90f);       // yatak = trambolin
        yatak.go.AddComponent<ZiplatmaPlatformu>().guc = 23f;   // ≈9.5 m
        var yastiklar = Dekor("throw_pillows_01", 5f, yatak.nokta - Sag * 5f, yon + 90f, tur: Carpisma.Kutu);
        yastiklar.AddComponent<ZiplatmaPlatformu>().guc = 23f; // yatağın üstünde: onlar da zıplatır
        M("wooden_bookshelf_worn", 16f, 3.5f, 5.5f);

        M("office_notepads", 4.5f, 2.4f, 0.6f, c: Carpisma.Kutu).go.AddComponent<CokenPlatform>();
        M("cardboard_box_01", 5f, 2.4f, 0.6f, c: Carpisma.Kutu).go.AddComponent<CokenPlatform>();

        var defter = M("binder_notebook", 6f, 2.6f, 0.6f);
        var h = defter.go.AddComponent<HareketliPlatform>();
        h.hareket = Sag * 3f;
        h.periyot = 4f;

        Yerlestir(Silgi(), 2.2f, 0.6f, 14f);                                // dev silgi
        Yerlestir(Kalem(14f), 2.2f, 0.4f, 8f);                              // kalem köprüsü
        M("WoodenChair_01", 11f, 2.2f, 0.5f);
        var masa = M("SchoolDesk_01", 16f, 2.2f, 0.6f);
        KN(masa.nokta);
        Dekor("stationery_supplies", 4f, masa.nokta + Sag * 4f, yon + 30f);
    }

    static void CalismaMasasi()
    {
        Bolum("2 - Calisma Masasi");
        var klavye = Yerlestir(Klavye(), 2.2f, 0.4f, 10f, Ust.EnYuksek, ekYaw: 90f);
        Dekor("classic_laptop", 10f, klavye + Sag * 12f + Vector3.down * 1.5f, yon - 90f);

        var kol = M("gamepad", 6f, 2.4f, 0.6f);
        kol.go.AddComponent<DonenPlatform>().hiz = 35f;

        for (int i = 0; i < 3; i++)
        {
            var tv = M("Television_01", 6f, 2.4f, 0.6f, donus: 10f);
            var ys = tv.go.AddComponent<YanipSonenPlatform>();
            ys.acikSure = 2.6f;
            ys.kapaliSure = 1.0f;
            ys.faz = i * 0.3f;
        }

        // Rüzgârlı cetvel: yandaki dev hoparlör oyuncuyu iter.
        var cetvel = Kutu("Cetvel", new Vector3(2.6f, 0.3f, 13f), Renk("Cetvel", new Color(0.95f, 0.85f, 0.45f), 0.5f));
        Yerlestir(cetvel, 2.2f, 0.5f, 12f);
        RuzgarKoy(konum, 13f, 2.8f);
        Dekor("boombox", 8f, konum - Sag * 9f + Vector3.down * 3f, yon + 90f);

        var satranc = M("chess_set", 9f, 2.2f, 0.6f);
        satranc.go.AddComponent<DonenPlatform>().hiz = -30f;

        // Kitap asansörü: 10 metre aşağı yukarı gider.
        var asansor = M("decorative_book_set_01", 6f, 2.2f, 0f);
        asansor.go.name = "Kitap Asansoru";
        asansor.go.transform.position += Vector3.up * 5f;
        adimKaydi[adimKaydi.Count - 1] = (asansor.go.transform, asansor.nokta + Vector3.up * 5f);
        var ah = asansor.go.AddComponent<HareketliPlatform>();
        ah.hareket = Vector3.up * 5f;
        ah.periyot = 7f;
        ah.faz = 0.75f; // en altta başlar
        konum.y += 10f;
        oncekiCollar = null; // asansör hareket ettiği için boşluk ölçülmez

        var masa = M("metal_office_desk", 16f, 2.0f, 0.3f);
        KN(masa.nokta);
    }

    static void Mutfak()
    {
        Bolum("3 - Mutfak");
        var masa = M("WoodenTable_01", 16f, 2.2f, 0.8f);
        Dekor("jug_01", 4f, masa.nokta + Sag * 5f, yon);
        M("tea_set_01", 8f, 2.2f, 0.8f);
        M("carrot_cake", 6f, 2.2f, 0.7f);
        M("croissant", 5f, 2.3f, 0.4f, c: Carpisma.Kutu).go.AddComponent<CokenPlatform>();
        M("food_apple_01", 6.5f, 2.2f, 0.6f);
        M("lemon", 6f, 2.2f, 0.4f).go.AddComponent<ZiplatmaPlatformu>().guc = 21f;

        // Yağlı kesme tahtası ve tava: buz gibi kaygan.
        var tahta = M("wooden_cutting_board", 10f, 3.5f, 4.0f);
        tahta.go.AddComponent<BuzPlatform>().tutunma = 0.06f;
        Dekor("WetFloorSign_01", 3f, tahta.nokta + Sag * 3f, yon + 20f, tur: Carpisma.Kutu);
        M("brass_pan_01", 11f, 2.4f, 0.6f, c: Carpisma.Kutu).go.AddComponent<BuzPlatform>().tutunma = 0.2f;

        M("wooden_bowl_01", 6f, 2.3f, 0.5f).go.AddComponent<DonenPlatform>().hiz = 40f;

        var bant = Kutu("Yuruyen Bant", new Vector3(3f, 0.5f, 12f), Renk("Bant", new Color(0.12f, 0.12f, 0.13f), 0.2f));
        bant.AddComponent<YuruyenBant>().hiz = 3f;
        Yerlestir(bant, 2.2f, 0.5f, 10f);

        Yerlestir(KibritKutusu(), 2.2f, 0.6f, 12f);
        var mikro = M("vintage_microwave", 8f, 2.2f, 0.8f);
        KN(mikro.nokta);
    }

    static void Sokak()
    {
        Bolum("4 - Sokak");
        var araba = M("covered_car", 13f, 2.5f, 0.5f, ekYaw: 90f);
        var ah = araba.go.AddComponent<HareketliPlatform>();
        ah.hareket = Sag * 5f;
        ah.periyot = 7f;

        M("old_tyre", 6f, 2.4f, 0.5f).go.AddComponent<DonenPlatform>().hiz = 50f;
        M("fire_hydrant", 4.5f, 2.3f, 0.7f);
        M("concrete_road_barrier", 9f, 2.2f, 0.5f);
        M("metal_trash_can", 6.5f, 2.3f, 0.6f, c: Carpisma.Kutu); // üstü açık: dış kabukla kapalı gibi

        // Yatık, kendi ekseninde dönen varil: üstünde yürürken seni yana atar.
        var varil = M("Barrel_01", 8f, 2.3f, 0.4f, ekEuler: new Vector3(90f, 0f, 0f));
        var vd = varil.go.AddComponent<DonenPlatform>();
        vd.eksen = Ileri;
        vd.hiz = 35f;

        M("wooden_crate_01", 5f, 2.3f, 0.5f);
        M("plastic_crate_01", 5f, 2.3f, 0.5f, c: Carpisma.Kutu).go.AddComponent<CokenPlatform>();

        SarkacKoprusu(18f);

        var kutu = M("utility_box_01", 6f, 2.2f, 0.6f);
        KN(kutu.nokta);
    }

    static void Binalar()
    {
        Bolum("5 - Binalar");
        Bina(10);
        Rampa(14f, 18f, 3.5f, 2.2f, 10f, 1f, DokuMalzeme("brown_planks_03", new Vector2(1f, 4f)));
        Rampa(12f, 28f, 3.5f, 2.0f, 0f, 0.35f, Renk("Kaygan Rampa", new Color(0.55f, 0.8f, 0.95f), 0.9f));
        M("Sofa_01", 14f, 2.2f, 0.5f).go.AddComponent<ZiplatmaPlatformu>().guc = 23f;
        M("rubber_duck_toy", 8f, 3.5f, 5.0f).go.AddComponent<ZiplatmaPlatformu>().guc = 23f;
    }

    static void Gokyuzu()
    {
        Bolum("6 - Gokyuzu");
        M("ceiling_fan", 16f, 3.5f, 4.8f, ust: Ust.EnAlcak).go.AddComponent<DonenPlatform>().hiz = 25f;
        M("football", 6f, 2.6f, 0.8f);
        var sandik = M("wooden_crate_01", 4f, 2.8f, 0.9f);
        var sh = sandik.go.AddComponent<HareketliPlatform>();
        sh.hareket = Sag * 3f;
        sh.periyot = 3.5f;
        M("office_notepads", 4f, 2.8f, 0.9f, c: Carpisma.Kutu).go.AddComponent<CokenPlatform>();
        M("Television_01", 5f, 2.8f, 0.9f).go.AddComponent<YanipSonenPlatform>();
        M("alarm_clock_01", 4f, 2.6f, 0.9f);

        // Zirve adası + kupa
        var ada = Kutu("Zirve Adasi", new Vector3(14f, 2f, 14f), DokuMalzeme("grass_ground", new Vector2(3f, 3f)));
        var n = Yerlestir(ada, 2.5f, 0.8f, 10f);
        var kupa = ModelYukle("brass_goblets", "Zirve Kupasi");
        CarpismaEkle(kupa, Carpisma.Sinir);
        var kupaKutu = kupa.GetComponent<BoxCollider>();
        kupaKutu.isTrigger = true;
        kupaKutu.size *= 1.6f;
        Olcekle(kupa, 3f);
        kupa.transform.SetParent(bolum, true);
        ZemineKoy(kupa, n + Ileri * 2f);
        kupa.AddComponent<Zirve>();
        var isik = new GameObject("Kupa Isigi").AddComponent<Light>();
        isik.type = LightType.Point;
        isik.color = new Color(1f, 0.8f, 0.4f);
        isik.range = 12f;
        isik.intensity = 4f;
        isik.transform.SetParent(bolum, true);
        isik.transform.position = n + Ileri * 2f + Vector3.up * 3f;
        Dekor("garden_gnome", 3f, n - Sag * 4f, yon + 180f);
    }

    // ------------------------------------------------------------------ YERLEŞTİRME

    static void Bolum(string ad, bool parkurBolumu = true)
    {
        bolum = new GameObject(ad).transform;
        bolum.SetParent(kok, false);
        if (!parkurBolumu) return;
        int no = bolumIlkAdimlari.Count;
        bolumIlkAdimlari.Add(adimKaydi.Count);           // bu bölümün ilk adımı bir sonraki kayıt
        zorlukCarpani = bolumZorluklari[Mathf.Min(no, bolumZorluklari.Length - 1)];
    }

    /// <summary>Model adımı: yükle, ölçekle, yürüyücünün önüne yerleştir.</summary>
    static (GameObject go, Vector3 nokta) M(string ad, float boyut, float bosluk, float yukselis, float donus = 14f,
        Ust ust = Ust.Merkez, Carpisma c = Carpisma.Mesh, float ekYaw = 0f, Vector3 ekEuler = default)
    {
        var go = ModelYukle(ad);
        CarpismaEkle(go, c);
        Olcekle(go, boyut);

        // Yön denemesi: varsayılan yönde, gelen oyuncunun önünde basılacak yerden yüksek bir engel
        // (kanepe arkalığı, sandalye sırtı...) varsa, 90° adımlarla en az engelli yönü seç.
        if (oncekiCollar != null)
        {
            var durum = (konum, yon, sonYari);
            float enIyiYaw = ekYaw, enAzEngel = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                float deneYaw = ekYaw + k * 90f;
                denemeModu = true;
                var dn = Yerlestir(go, bosluk, yukselis, donus, ust, deneYaw, ekEuler);
                denemeModu = false;
                float engel = OnundekiEngel(go, dn);
                (konum, yon, sonYari) = durum;
                if (engel < enAzEngel - 0.3f)
                {
                    enAzEngel = engel;
                    enIyiYaw = deneYaw;
                }
                if (k == 0 && engel < 1f) break; // varsayılan yön zaten temiz
            }
            ekYaw = enIyiYaw;
        }
        var n = Yerlestir(go, bosluk, yukselis, donus, ust, ekYaw, ekEuler);
        return (go, n);
    }

    static bool denemeModu;

    /// <summary>
    /// Parkur yolunun yakınında görünen ama içinden geçilebilen (çarpıştırıcısı olmayan) nesneleri bulur.
    /// Bitkiler, bulutlar, ipler, pencereler gibi bilerek geçilebilir bırakılanlar hariç.
    /// </summary>
    static void CarpismasizGorselDenetimi()
    {
        Physics.SyncTransforms();
        string[] haric = { "Doga", "Bulutlar", "Arka Plan" };
        string[] haricMalzeme = { "Ip", "Pencere", "Direk", "Bayrak", "Bulut", "Kibrit Etiket", "Kibrit Surtunme" };
        int sayi = 0;
        foreach (var r in kok.GetComponentsInChildren<Renderer>())
        {
            if (haric.Any(h => r.transform.GetComponentsInParent<Transform>().Any(t => t.name == h))) continue;
            if (r.sharedMaterial && haricMalzeme.Any(m => r.sharedMaterial.name.StartsWith(m))) continue;
            if (r.GetComponentInParent<Collider>() || r.GetComponent<Collider>()) continue;
            Bounds b = r.bounds;
            if (!rota.Any(p => Vector3.Distance(b.ClosestPoint(p), p) < 4f)) continue; // yolun yakınında değil
            // Görselin çekirdeği başka bir çarpıştırıcının içindeyse (etiket, çıkartma) sorun değil
            if (Physics.CheckBox(b.center, b.extents * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
            uyarilar.Add($"ÇARPIŞTIRICISIZ: {r.transform.root.name}/{r.name} (yolun 4 m yakınında, içinden geçilir)");
            sayi++;
        }
        Debug.Log($"[Parkur] Çarpıştırıcısız görsel denetimi: {sayi} sorun.");
    }

    /// <summary>Önceki noktadan yeni noktaya giden yolun son %70'inde, basılacak yüzeyin ne kadar üstünde engel var.</summary>
    static float OnundekiEngel(GameObject go, Vector3 nokta)
    {
        Physics.SyncTransforms();
        var collar = go.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();
        float enYuksek = 0f;
        for (float t = 0.3f; t <= 1f; t += 0.05f)
        {
            Vector3 p = Vector3.Lerp(oncekiNokta, nokta, t);
            var isin = new Ray(new Vector3(p.x, nokta.y + 30f, p.z), Vector3.down);
            if (IsinAt(collar, isin, 60f, out RaycastHit h)) enYuksek = Mathf.Max(enYuksek, h.point.y - nokta.y);
        }
        return enYuksek;
    }

    /// <summary>
    /// Nesneyi yürüyücünün "bosluk" metre ilerisine koyar, üst yüzeyini "yukselis" kadar yukarı hizalar.
    /// Basılacak noktayı döndürür.
    /// </summary>
    static Vector3 Yerlestir(GameObject go, float bosluk, float yukselis, float donus,
        Ust ust = Ust.Merkez, float ekYaw = 0f, Vector3 ekEuler = default)
    {
        bosluk *= zorlukCarpani; // yükseldikçe boşluklar biraz büyür (zorluk eğrisi)
        yon += donus;
        go.transform.SetParent(bolum, true);
        go.transform.rotation = Quaternion.Euler(0f, yon + ekYaw, 0f) * Quaternion.Euler(ekEuler);
        go.transform.position = Vector3.zero;

        Bounds b = DunyaSiniri(go);
        Vector3 f = Ileri;
        float yari = Mathf.Abs(f.x) * b.extents.x + Mathf.Abs(f.z) * b.extents.z;
        Vector3 hedef = konum + f * (sonYari + bosluk + yari);
        go.transform.position += new Vector3(hedef.x - b.center.x, 0f, hedef.z - b.center.z);

        float ustY = UstYuzey(go, ust, out Vector3 nokta);
        float hedefY = konum.y + yukselis;
        go.transform.position += Vector3.up * (hedefY - ustY);
        nokta.y = hedefY;

        // Gerçek boşluk düzeltmesi: dış kutuya göre değil, basılabilir kenarlar arası mesafe "bosluk" olsun.
        float olculen = float.NaN;
        for (int i = 0; i < 3 && oncekiCollar != null; i++)
        {
            olculen = GercekBosluk(go, nokta);
            if (float.IsNaN(olculen) || Mathf.Abs(bosluk - olculen) < 0.15f) break;
            Vector3 d = nokta - oncekiNokta;
            d.y = 0f;
            d.Normalize();
            Vector3 kayma = d * (bosluk - olculen);
            go.transform.position += kayma;
            hedef += kayma;
            ustY = UstYuzey(go, ust, out nokta);
            go.transform.position += Vector3.up * (hedefY - ustY);
            nokta.y = hedefY;
        }
        if (denemeModu) return nokta;
        boslukRaporu.Add($"{go.name,-28} istenen {bosluk:0.0} m → ölçülen {(float.IsNaN(olculen) ? "?" : olculen.ToString("0.0"))} m, yükseliş {yukselis:0.0} m");

        konum = new Vector3(hedef.x, hedefY, hedef.z);
        sonYari = yari;
        OncekiAyarla(go, nokta);
        return nokta;
    }

    static void OncekiAyarla(GameObject go, Vector3 nokta)
    {
        oncekiCollar = go ? go.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray() : null;
        oncekiNokta = nokta;
        Kaydet(go, nokta);
    }

    static readonly List<(Transform t, Vector3 nokta)> adimKaydi = new List<(Transform, Vector3)>();

    /// <summary>Parkurun adım listesine ekler (test botu ve menü kamerası kullanır).</summary>
    static void Kaydet(GameObject go, Vector3 nokta)
    {
        // Çakışma kontrolü: yeni adım, kendinden 3 adım önceki eşyaların içine giriyor mu?
        if (go)
        {
            Bounds yeni = DunyaSiniri(go);
            yeni.Expand(-0.5f);
            for (int k = 0; k < adimKaydi.Count - 3; k++)
            {
                var t = adimKaydi[k].t;
                if (t && t != go.transform && DunyaSiniri(t.gameObject).Intersects(yeni))
                    uyarilar.Add($"ÇAKIŞMA: {go.name} (adım {adimKaydi.Count}) ↔ {t.name} (adım {k})");
            }
        }
        rota.Add(nokta);
        adimKaydi.Add((go ? go.transform : null, nokta));
    }

    /// <summary>
    /// Önceki platformun basılabilir son noktası ile yeni platformun basılabilir ilk noktası arasındaki
    /// yatay mesafe. Ölçülemezse NaN.
    /// </summary>
    static float GercekBosluk(GameObject yeni, Vector3 yeniNokta)
    {
        Physics.SyncTransforms();
        Vector3 a = oncekiNokta, b = yeniNokta;
        Vector3 d = b - a;
        d.y = 0f;
        float L = d.magnitude;
        if (L < 0.5f) return float.NaN;
        d /= L;
        var yeniCollar = yeni.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();

        float s1 = KenarBul(oncekiCollar, a, d, a.y, L);
        float s2 = KenarBul(yeniCollar, b, -d, b.y, L);
        if (s1 < 0f || s2 < 0f) return float.NaN;
        return L - s1 - s2;
    }

    // Başlangıçtan verilen yöne yürür; basılabilir yüzeyin bittiği son mesafeyi döndürür (0.6 m'den küçük delikleri atlar).
    static float KenarBul(Collider[] collar, Vector3 bas, Vector3 yon, float y, float maks)
    {
        float son = -1f;
        for (float s = 0f; s <= maks; s += 0.2f)
        {
            if (Basilabilir(collar, bas + yon * s, y)) son = s;
            else if (son >= 0f && s > son + 0.6f) break;
        }
        return son;
    }

    static bool Basilabilir(Collider[] collar, Vector3 p, float y)
    {
        var isin = new Ray(new Vector3(p.x, y + 2.5f, p.z), Vector3.down);
        if (!IsinAt(collar, isin, 6f, out RaycastHit h)) return false;
        return h.normal.y > 0.6f && Mathf.Abs(h.point.y - y) < 0.9f;
    }

    /// <summary>Yukarıdan ışın atarak nesnenin basılabilir üst yüzeyini bulur.</summary>
    static float UstYuzey(GameObject go, Ust ust, out Vector3 nokta)
    {
        Physics.SyncTransforms();
        var collar = go.GetComponentsInChildren<Collider>();
        Bounds b = DunyaSiniri(go);
        float bas = b.max.y + 5f, uzunluk = b.size.y + 10f;
        nokta = new Vector3(b.center.x, b.max.y, b.center.z);

        // 9x9 ızgarada yukarıdan ışın at; basılabilir (düz) noktaları topla.
        var isabetler = new List<(Vector3 p, int i, int j)>();
        for (int i = -4; i <= 4; i++)
        for (int j = -4; j <= 4; j++)
        {
            var isin = new Ray(new Vector3(b.center.x + b.extents.x * 0.11f * i, bas, b.center.z + b.extents.z * 0.11f * j), Vector3.down);
            if (IsinAt(collar, isin, uzunluk, out RaycastHit h) && h.normal.y > 0.75f) isabetler.Add((h.point, i, j));
        }
        if (isabetler.Count == 0)
        {
            uyarilar.Add($"{go.name}: basılacak düz yüzey bulunamadı, kutu tepesi kullanıldı.");
            return b.max.y;
        }

        float Skor((Vector3 p, int i, int j) x)
        {
            if (ust == Ust.EnYuksek) return x.p.y;
            if (ust == Ust.EnAlcak) return -x.p.y;
            // Merkez: aynı düzlükte (±0.3 m) ve yakınında (2 hücre) kaç nokta var → en geniş düz alan; eşitse merkeze yakın olan.
            int komsu = isabetler.Count(o => Mathf.Abs(o.p.y - x.p.y) < 0.3f && Mathf.Abs(o.i - x.i) <= 2 && Mathf.Abs(o.j - x.j) <= 2);
            return komsu * 10f - (x.i * x.i + x.j * x.j) * 0.1f;
        }
        var en = isabetler.OrderByDescending(Skor).First();
        nokta = en.p;
        return en.p.y;
    }

    static bool IsinAt(Collider[] collar, Ray isin, float uzunluk, out RaycastHit enYakin)
    {
        enYakin = default;
        float d = float.MaxValue;
        bool var = false;
        foreach (var c in collar)
        {
            if (c.isTrigger) continue;
            if (c.Raycast(isin, out RaycastHit h, uzunluk) && h.distance < d)
            {
                d = h.distance;
                enYakin = h;
                var = true;
            }
        }
        return var;
    }

    static Bounds DunyaSiniri(GameObject go)
    {
        var rendler = go.GetComponentsInChildren<Renderer>();
        if (rendler.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rendler[0].bounds;
        foreach (var r in rendler) b.Encapsulate(r.bounds);
        return b;
    }

    static void Olcekle(GameObject go, float boyut)
    {
        Bounds b = DunyaSiniri(go);
        float m = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (m > 1e-4f) go.transform.localScale *= boyut / m;
    }

    /// <summary>Nesneyi tabanı verilen noktaya oturacak şekilde koyar.</summary>
    static void ZemineKoy(GameObject go, Vector3 zemin)
    {
        go.transform.position = zemin;
        Bounds b = DunyaSiniri(go);
        go.transform.position += new Vector3(zemin.x - b.center.x, zemin.y - b.min.y, zemin.z - b.center.z);
    }

    static GameObject Dekor(string ad, float boyut, Vector3 zemin, float yaw, bool carpisma = true, Carpisma tur = Carpisma.Mesh)
    {
        var go = ModelYukle(ad);
        if (carpisma) CarpismaEkle(go, tur);
        Olcekle(go, boyut);
        go.transform.SetParent(bolum, true);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        ZemineKoy(go, zemin);
        return go;
    }

    static void KN(Vector3 nokta)
    {
        knSayac++;
        var g = new GameObject("KontrolNoktasi " + knSayac);
        g.transform.SetParent(bolum, false);
        g.transform.SetPositionAndRotation(nokta, Yonelim);
        var bc = g.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(5f, 3f, 5f);
        bc.center = new Vector3(0f, 1.5f, 0f);

        var direk = Parca(PrimitiveType.Cylinder, g.transform, new Vector3(1.5f, 1.25f, 0f), new Vector3(0.12f, 1.25f, 0.12f), Renk("Direk", new Color(0.8f, 0.8f, 0.8f)));
        var bayrakMat = Renk("Bayrak", Color.white);
        bayrakMat.EnableKeyword("_EMISSION");
        bayrakMat.SetColor("_EmissionColor", Color.black);
        var bayrak = Parca(PrimitiveType.Cube, g.transform, new Vector3(1.95f, 2.2f, 0f), new Vector3(0.9f, 0.55f, 0.05f), bayrakMat);
        g.AddComponent<KontrolNoktasi>().bayrak = bayrak.GetComponent<Renderer>();
        _ = direk;
    }

    // ------------------------------------------------------------------ ÖZEL YAPILAR

    static GameObject Klavye()
    {
        var k = new GameObject("Klavye");
        Parca(PrimitiveType.Cube, k.transform, new Vector3(0f, 0.4f, 0f), new Vector3(14f, 0.8f, 5.6f), Renk("Klavye Govde", new Color(0.18f, 0.18f, 0.2f)), true);
        var tusRenk = Renk("Tus", new Color(0.85f, 0.85f, 0.87f), 0.4f);
        var wasd = Renk("Tus WASD", new Color(1f, 0.55f, 0.15f), 0.4f);
        for (int r = 0; r < 4; r++)
        for (int c = 0; c < 13; c++)
        {
            bool ozel = (r == 1 && c == 2) || (r == 2 && c >= 1 && c <= 3);
            var t = Parca(PrimitiveType.Cube, k.transform, new Vector3(-6f + c * 1f, 1.025f, 2.1f - r * 1.05f),
                new Vector3(0.85f, 0.45f, 0.85f), ozel ? wasd : tusRenk, true);
            t.name = "Tus";
            t.AddComponent<BasilanTus>();
        }
        var bosluk = Parca(PrimitiveType.Cube, k.transform, new Vector3(0f, 1.025f, -2.1f), new Vector3(6f, 0.45f, 0.85f), tusRenk, true);
        bosluk.name = "Bosluk Tusu";
        bosluk.AddComponent<BasilanTus>();
        return k;
    }

    static GameObject Silgi()
    {
        var k = new GameObject("Silgi");
        Parca(PrimitiveType.Cube, k.transform, new Vector3(0f, 0f, -0.9f), new Vector3(3.2f, 2f, 3.4f), Renk("Silgi Pembe", new Color(1f, 0.55f, 0.6f), 0.15f), true);
        Parca(PrimitiveType.Cube, k.transform, new Vector3(0f, 0f, 1.7f), new Vector3(3.2f, 2f, 1.8f), Renk("Silgi Mavi", new Color(0.25f, 0.45f, 0.95f), 0.15f), true);
        return k;
    }

    static GameObject KibritKutusu()
    {
        var k = new GameObject("Kibrit Kutusu");
        Parca(PrimitiveType.Cube, k.transform, Vector3.zero, new Vector3(4.2f, 1.6f, 6f), Renk("Kibrit Kutu", new Color(0.85f, 0.15f, 0.12f), 0.2f), true);
        Parca(PrimitiveType.Cube, k.transform, new Vector3(0f, 0.81f, 0f), new Vector3(3.2f, 0.02f, 4.6f), Renk("Kibrit Etiket", new Color(1f, 0.85f, 0.2f), 0.2f));
        Parca(PrimitiveType.Cube, k.transform, new Vector3(2.11f, 0f, 0f), new Vector3(0.02f, 1.2f, 5.4f), Renk("Kibrit Surtunme", new Color(0.35f, 0.2f, 0.12f), 0.1f));
        return k;
    }

    static GameObject Kalem(float uzunluk)
    {
        var k = new GameObject("Kalem");
        var govde = Parca(PrimitiveType.Cylinder, k.transform, Vector3.zero, new Vector3(1.5f, uzunluk * 0.5f, 1.5f), Renk("Kalem", new Color(1f, 0.8f, 0.1f), 0.5f), true);
        govde.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var ahsap = Parca(PrimitiveType.Cylinder, k.transform, new Vector3(0f, 0f, uzunluk * 0.5f + 0.5f), new Vector3(1.1f, 0.5f, 1.1f), Renk("Kalem Ahsap", new Color(0.9f, 0.75f, 0.55f)), true);
        ahsap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var uc = Parca(PrimitiveType.Cylinder, k.transform, new Vector3(0f, 0f, uzunluk * 0.5f + 1.2f), new Vector3(0.45f, 0.3f, 0.45f), Renk("Kalem Uc", new Color(0.15f, 0.15f, 0.15f)), true);
        uc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var silgi = Parca(PrimitiveType.Cylinder, k.transform, new Vector3(0f, 0f, -uzunluk * 0.5f - 0.6f), new Vector3(1.5f, 0.6f, 1.5f), Renk("Silgi", new Color(1f, 0.55f, 0.6f)), true);
        silgi.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        return k;
    }

    static void RuzgarKoy(Vector3 merkez, float uzunluk, float guc)
    {
        var alan = new GameObject("Ruzgar Alani");
        alan.transform.SetParent(bolum, false);
        alan.transform.SetPositionAndRotation(merkez + Vector3.up * 2f, Yonelim);
        alan.transform.localScale = new Vector3(10f, 4.5f, uzunluk);
        alan.AddComponent<BoxCollider>().isTrigger = true;
        var ra = alan.AddComponent<RuzgarAlani>();
        ra.guc = guc;
        var cizgi = Renk("Ruzgar Cizgisi", Color.white, 0f);
        cizgi.EnableKeyword("_EMISSION");
        cizgi.SetColor("_EmissionColor", new Color(0.8f, 0.8f, 0.8f));
        ra.cizgiMalzemesi = cizgi;
    }

    static void SarkacKoprusu(float uzunluk)
    {
        var kopru = Kutu("Sarkac Koprusu", new Vector3(2f, 0.5f, uzunluk), DokuMalzeme("brown_planks_03", new Vector2(1f, 6f)));
        var n = Yerlestir(kopru, 2.2f, 0.4f, 12f);
        float[] konumlar = { -uzunluk * 0.22f, uzunluk * 0.22f };
        for (int i = 0; i < konumlar.Length; i++)
        {
            var pivot = new GameObject("Sarkac (Dev Top)");
            pivot.transform.SetParent(bolum, false);
            pivot.transform.SetPositionAndRotation(new Vector3(konum.x, n.y, konum.z) + Ileri * konumlar[i] + Vector3.up * 7.2f, Yonelim);

            Parca(PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, -3f, 0f), new Vector3(0.12f, 3f, 0.12f), Renk("Ip", new Color(0.35f, 0.3f, 0.25f)));
            var top = ModelYukle("football", "Top");
            CarpismaEkle(top, Carpisma.Mesh);
            Olcekle(top, 2.6f);
            top.transform.SetParent(pivot.transform, true);
            Bounds b = DunyaSiniri(top);
            top.transform.position += pivot.transform.position + Vector3.down * 6f - b.center;

            var s = pivot.AddComponent<SarkacEngel>();
            s.eksen = Ileri;
            s.aci = 65f;
            s.periyot = 2.8f;
            s.faz = i * 0.5f;
        }
    }

    /// <summary>Balkonlardan tırmanılan tuğla bina. Çatı kontrol noktasıdır.</summary>
    static void Bina(int balkonSayisi)
    {
        yon += 10f;
        Vector3 f = Ileri, s = Sag;
        Vector3 duvar = konum + f * (sonYari + 2.2f + 2.4f); // ilk balkonun dış kenarı "bosluk" kadar ileride
        duvar.y = 0f; // yükseklik aşağıda ayrıca veriliyor
        float aralik = 4.4f, y = konum.y, baslangicY = konum.y;
        var beton = DokuMalzeme("concrete_wall_001", new Vector2(1f, 1f));

        for (int i = 0; i < balkonSayisi; i++)
        {
            y += i == 0 ? 0.9f : 1.1f;
            var balkon = Kutu("Balkon " + (i + 1), new Vector3(3.2f, 0.4f, 2.4f), beton);
            balkon.transform.SetParent(bolum, true);
            balkon.transform.SetPositionAndRotation(duvar - f * 1.2f + s * (i * aralik) + Vector3.up * (y - 0.2f), Yonelim);
            Kaydet(balkon, balkon.transform.position + Vector3.up * 0.2f);
        }

        float catiY = y + 1.3f;
        float altY = baslangicY - 3f; // bina yere kadar inmez: havada duran bir kütle (alttaki parkuru kesmesin)
        float binaBoy = catiY - altY;
        float genislik = (balkonSayisi - 1) * aralik + 10f;
        Vector3 binaMerkez = duvar + f * 7f + s * ((balkonSayisi - 1) * aralik * 0.5f);
        var govde = Kutu("Bina", new Vector3(genislik, binaBoy, 14f),
            DokuMalzeme("brick_wall_001", new Vector2(genislik / 4f, binaBoy / 4f), "Bina Tugla"));
        govde.transform.SetParent(bolum, true);
        govde.transform.SetPositionAndRotation(new Vector3(binaMerkez.x, (altY + catiY) * 0.5f, binaMerkez.z), Yonelim);

        // Pencereler (yalnız görsel)
        var cam = Renk("Pencere", new Color(0.2f, 0.3f, 0.4f), 0.95f);
        for (float py = altY + 3f; py < catiY - 2f; py += 4f)
        for (float px = -genislik * 0.5f + 3f; px < genislik * 0.5f - 2f; px += 6f)
        {
            var p = Parca(PrimitiveType.Cube, govde.transform.parent, Vector3.zero, Vector3.one, cam);
            p.transform.SetPositionAndRotation(new Vector3(binaMerkez.x, py, binaMerkez.z) + s * px - f * 7.05f, Yonelim);
            p.transform.localScale = new Vector3(2f, 2.4f, 0.2f);
        }

        Vector3 son = duvar + s * ((balkonSayisi - 1) * aralik);
        KN(new Vector3(son.x, catiY, son.z) + f * 3f);
        konum = new Vector3(son.x, catiY, son.z) + f * 11f;
        sonYari = 3f;
        OncekiAyarla(govde, konum);
    }

    /// <summary>Düz rampa. tutunma &lt; 1 ise kaygan olur ve oyuncu aşağı kayar.</summary>
    static void Rampa(float uzunluk, float aci, float genislik, float bosluk, float donus, float tutunma, Material m)
    {
        yon += donus;
        Vector3 f = Ileri;
        Vector3 bas = konum + f * (sonYari + bosluk);
        Vector3 son = bas + f * (uzunluk * Mathf.Cos(aci * Mathf.Deg2Rad)) + Vector3.up * (uzunluk * Mathf.Sin(aci * Mathf.Deg2Rad));
        Quaternion rot = Quaternion.Euler(-aci, yon, 0f);
        const float kalinlik = 0.6f;
        var r = Kutu(tutunma < 1f ? "Kaygan Rampa" : "Rampa", new Vector3(genislik, kalinlik, uzunluk), m);
        r.transform.SetParent(bolum, true);
        r.transform.SetPositionAndRotation((bas + son) * 0.5f - rot * Vector3.up * (kalinlik * 0.5f), rot);
        if (tutunma < 1f) r.AddComponent<BuzPlatform>().tutunma = tutunma;
        konum = son;
        sonYari = 0f;
        OncekiAyarla(r, son);
    }

    static void ArkaPlanBinalari()
    {
        Bolum("Arka Plan", false);
        var rnd = new System.Random(7);
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f;
            float r = 280f + (float)rnd.NextDouble() * 80f;
            float h = 50f + (float)rnd.NextDouble() * 110f;
            float w = 20f + (float)rnd.NextDouble() * 18f;
            bool tugla = i % 2 == 0;
            var m = tugla
                ? DokuMalzeme("brick_wall_001", new Vector2(w / 4f, h / 4f), "Arka Bina Tugla " + i)
                : DokuMalzeme("concrete_wall_001", new Vector2(w / 6f, h / 6f), "Arka Bina Beton " + i);
            var b = Kutu("Arka Bina " + i, new Vector3(w, h, w), m);
            b.transform.SetParent(bolum, true);
            b.transform.SetPositionAndRotation(new Vector3(Mathf.Cos(a) * r, h * 0.5f, Mathf.Sin(a) * r), Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f));
        }
    }

    // ------------------------------------------------------------------ SAHNE TEMELİ

    static void Ortam()
    {
        var isik = GameObject.Find("Directional Light");
        Light gunes = null;
        if (isik)
        {
            isik.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            gunes = isik.GetComponent<Light>();
            gunes.shadows = LightShadows.Soft;
            gunes.shadowStrength = 0.85f;
            gunes.intensity = 1.4f;
            gunes.color = new Color(1f, 0.96f, 0.88f);
        }

        // Gökyüzü
        string gokYolu = MalzemeKlasoru + "/Gokyuzu.mat";
        var gok = AssetDatabase.LoadAssetAtPath<Material>(gokYolu);
        if (!gok)
        {
            gok = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(gok, gokYolu);
        }
        gok.SetFloat("_SunSize", 0.045f);
        gok.SetFloat("_SunSizeConvergence", 6f);
        gok.SetFloat("_AtmosphereThickness", 0.8f);
        gok.SetColor("_SkyTint", new Color(0.42f, 0.58f, 0.92f));
        gok.SetColor("_GroundColor", new Color(0.45f, 0.52f, 0.45f));
        gok.SetFloat("_Exposure", 1.25f);
        EditorUtility.SetDirty(gok);
        RenderSettings.skybox = gok;
        if (gunes) RenderSettings.sun = gunes;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 150f;
        RenderSettings.fogEndDistance = 750f;
        RenderSettings.fogColor = new Color(0.68f, 0.78f, 0.92f);

        // Gölgeler uzağa kadar düşsün
        foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (!urp) continue;
            urp.shadowDistance = 180f;
            EditorUtility.SetDirty(urp);
        }

        // Görüntü efektleri (post-processing)
        if (gorunumProfili)
        {
            var h = new GameObject("Goruntu Efektleri").AddComponent<Volume>();
            h.isGlobal = true;
            h.sharedProfile = gorunumProfili;
            return;
        }
        string profYolu = MalzemeKlasoru + "/Gorunum.asset";
        AssetDatabase.DeleteAsset(profYolu);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        gorunumProfili = prof;
        AssetDatabase.CreateAsset(prof, profYolu);
        T Ekle<T>() where T : VolumeComponent
        {
            var c = prof.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, prof);
            return c;
        }
        Ekle<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom = Ekle<Bloom>();
        bloom.intensity.Override(0.5f);
        bloom.threshold.Override(1.1f);
        bloom.scatter.Override(0.6f);
        var renk = Ekle<ColorAdjustments>();
        renk.postExposure.Override(0.3f);
        renk.contrast.Override(12f);
        renk.saturation.Override(15f);
        var vinyet = Ekle<Vignette>();
        vinyet.intensity.Override(0.22f);
        vinyet.smoothness.Override(0.45f);
        EditorUtility.SetDirty(prof);
        var hacim = new GameObject("Goruntu Efektleri").AddComponent<Volume>();
        hacim.isGlobal = true;
        hacim.sharedProfile = prof;
    }

    static OyuncuKontrol OyuncuOlustur(Vector3 p)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        g.name = "Oyuncu";
        g.transform.position = p;
        g.layer = OyuncuKontrol.OyuncuKatmani;
        g.GetComponent<Renderer>().sharedMaterial = Renk("Oyuncu", new Color(1f, 0.45f, 0.1f), 0.5f);

        string fmYolu = MalzemeKlasoru + "/OyuncuSurtunmesiz.asset";
        var fm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(fmYolu);
        if (!fm)
        {
            fm = new PhysicsMaterial("OyuncuSurtunmesiz")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(fm, fmYolu);
        }
        g.GetComponent<CapsuleCollider>().sharedMaterial = fm;
        g.AddComponent<Rigidbody>().mass = 1f;
        var kontrol = g.AddComponent<OyuncuKontrol>();
        KarakterEkle(g);
        return kontrol;
    }

    /// <summary>Kapsülün içine animasyonlu insan modelini yerleştirir (kapsül görünmez olur, çarpışma için kalır).</summary>
    static void KarakterEkle(GameObject oyuncu)
    {
        AssetDatabase.ImportAsset(KarakterYolu, ImportAssetOptions.ForceUpdate);
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(KarakterYolu);
        if (!kaynak)
        {
            uyarilar.Add("Karakter modeli bulunamadı, turuncu kapsül kullanılıyor: " + KarakterYolu);
            return;
        }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Karakter";
        model.transform.position = Vector3.zero;

        var mat = MalzemeAl("Assets/Karakter/Insan_URP.mat");
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Karakter/Insan_Doku.png"));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(mat);
        foreach (var r in model.GetComponentsInChildren<Renderer>())
        {
            var dizi = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < dizi.Length; i++) dizi[i] = mat;
            r.sharedMaterials = dizi;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }

        // Önce oyundaki duruşa getir (Idle'ın ilk karesi), sonra ölç: oyunda görülecek boy = ölçülen boy.
        var idle = AssetDatabase.LoadAllAssetsAtPath(KarakterYolu).OfType<AnimationClip>().FirstOrDefault(c => c.name == "Idle");
        if (idle) idle.SampleAnimation(model, 0f);

        // Ölçek/yön/konum modelin kendisine değil, bir kap nesnesine verilir (animasyon modele dokunsa bile bozulmaz).
        var kap = new GameObject("KarakterKap").transform;
        model.transform.SetParent(kap, false);
        KarakterOlc(model, out float yaw, out Vector3 enAz, out Vector3 enCok);
        float boy = enCok.y - enAz.y;
        if (boy < 1e-4f || !float.IsFinite(boy))
        {
            uyarilar.Add("Karakterin boyu ölçülemedi; kapsül kullanılıyor.");
            Object.DestroyImmediate(kap.gameObject);
            return;
        }
        kap.rotation = Quaternion.Euler(0f, -yaw, 0f);
        kap.localScale = Vector3.one * (1.9f / boy);
        KarakterOlc(model, out _, out enAz, out enCok);
        Vector3 merkez = (enAz + enCok) * 0.5f;
        Vector3 ayak = oyuncu.transform.position + Vector3.down * 1f;
        kap.position += new Vector3(ayak.x - merkez.x, ayak.y - enAz.y, ayak.z - merkez.z);
        kap.SetParent(oyuncu.transform, true);
        foreach (var t in kap.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = OyuncuKontrol.OyuncuKatmani;
        Debug.Log($"[Parkur] Karakter: ham boy {boy:0.###}, ölçek {kap.localScale.x:0.####}, yön düzeltmesi {-yaw:0} derece");

        var anim = model.GetComponent<Animator>();
        if (!anim) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = AnimatorOlustur();
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        oyuncu.GetComponent<MeshRenderer>().enabled = false;
        var oa = oyuncu.AddComponent<OyuncuAnimasyon>();
        oa.animator = anim;
        oa.kap = kap;
    }

    /// <summary>
    /// Modelin dünya sınırları ve baktığı yön. Yön, ayak uçlarının bileklerden ne tarafa uzandığına bakılarak bulunur.
    /// </summary>
    static void KarakterOlc(GameObject model, out float yaw, out Vector3 enAz, out Vector3 enCok)
    {
        var noktalar = new List<Vector3>();
        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var m = new Mesh();
            smr.BakeMesh(m, false);
            // BakeMesh(false): köşeler renderer'ın konum+dönüşüne göre, ÖLÇEKSİZ. (Ölçeği eklemek boyu 69 kat büyütüyordu.)
            var mat = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            foreach (var v in m.vertices) noktalar.Add(mat.MultiplyPoint3x4(v));
            Object.DestroyImmediate(m);
        }
        if (noktalar.Count == 0)
        {
            Bounds b = DunyaSiniri(model);
            enAz = b.min;
            enCok = b.max;
            yaw = 0f;
            return;
        }
        enAz = noktalar[0];
        enCok = noktalar[0];
        foreach (var p in noktalar)
        {
            enAz = Vector3.Min(enAz, p);
            enCok = Vector3.Max(enCok, p);
        }
        float h = enCok.y - enAz.y;
        Vector3 ayak = Vector3.zero, bilek = Vector3.zero;
        int na = 0, nb = 0;
        foreach (var p in noktalar)
        {
            float y = (p.y - enAz.y) / h;
            if (y < 0.035f) { ayak += p; na++; }
            else if (y > 0.07f && y < 0.12f) { bilek += p; nb++; }
        }
        Vector3 fark = na > 0 && nb > 0 ? ayak / na - bilek / nb : Vector3.forward;
        yaw = Mathf.Atan2(fark.x, fark.z) * Mathf.Rad2Deg;
    }

    static RuntimeAnimatorController AnimatorOlustur()
    {
        const string yol = "Assets/Karakter/Oyuncu.controller";
        AssetDatabase.DeleteAsset(yol);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(yol);
        ac.AddParameter("Hiz", AnimatorControllerParameterType.Float);
        ac.AddParameter("Yerde", AnimatorControllerParameterType.Bool);
        ac.AddParameter("HavaZamani", AnimatorControllerParameterType.Float);

        var klipler = AssetDatabase.LoadAllAssetsAtPath(KarakterYolu).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview")).ToList();
        AnimationClip Klip(string ad)
        {
            var c = klipler.FirstOrDefault(x => x.name == ad) ?? klipler.FirstOrDefault(x => x.name.EndsWith(ad));
            if (!c) uyarilar.Add($"Animasyon bulunamadı: {ad} (mevcut: {string.Join(", ", klipler.Select(x => x.name))})");
            return c;
        }

        var hareket = ac.CreateBlendTreeInController("Hareket", out BlendTree agac, 0);
        agac.blendType = BlendTreeType.Simple1D;
        agac.blendParameter = "Hiz";
        agac.useAutomaticThresholds = false;
        agac.AddChild(Klip("Idle"), 0f);
        agac.AddChild(Klip("Walk"), 2.5f);
        agac.AddChild(Klip("Run"), 7f);
        agac.AddChild(Klip("Run"), 11f);
        var cocuklar = agac.children;
        cocuklar[3].timeScale = 1.35f; // koşarken bacaklar daha hızlı
        agac.children = cocuklar;

        var sm = ac.layers[0].stateMachine;
        var hava = sm.AddState("Havada");
        hava.motion = Klip("Jump");
        hava.timeParameterActive = true;
        hava.timeParameter = "HavaZamani";

        var t1 = hareket.AddTransition(hava);
        t1.hasExitTime = false;
        t1.duration = 0.1f;
        t1.AddCondition(AnimatorConditionMode.IfNot, 0f, "Yerde");
        var t2 = hava.AddTransition(hareket);
        t2.hasExitTime = false;
        t2.duration = 0.12f;
        t2.AddCondition(AnimatorConditionMode.If, 0f, "Yerde");
        sm.defaultState = hareket;
        EditorUtility.SetDirty(ac);
        return ac;
    }

    static KameraTakip KameraKur(Transform hedef)
    {
        var kam = GameObject.FindWithTag("MainCamera");
        if (!kam) kam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
        var c = kam.GetComponent<Camera>();
        c.farClipPlane = 1500f;
        c.fieldOfView = 65f;
        c.eventMask = 0; // eski OnMouse olayları gerekmiyor (kilitli imleçte uyarı üretiyordu)
        var veri = c.GetUniversalAdditionalCameraData();
        veri.renderPostProcessing = true;
        veri.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        veri.antialiasingQuality = AntialiasingQuality.High;
        var kt = kam.AddComponent<KameraTakip>();
        kt.hedef = hedef;
        kt.mod = KameraTakip.Mod.Menu;
        kam.transform.position = hedef.position + new Vector3(0f, 3f, -7f);
        return kt;
    }

    static Arayuz ArayuzKur(bool menuSahnesi)
    {
        const string psYolu = "Assets/UI/Panel.asset";
        var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(psYolu);
        if (!ps)
        {
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(ps, psYolu);
        }
        ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Tema.tss");
        ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        ps.referenceResolution = new Vector2Int(1920, 1080);
        ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        ps.match = 0.5f;
        EditorUtility.SetDirty(ps);
        if (!ps.themeStyleSheet) uyarilar.Add("Tema.tss yüklenemedi");

        var go = new GameObject("Arayuz");
        var belge = go.AddComponent<UIDocument>();
        belge.panelSettings = ps;
        belge.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Arayuz.uxml");
        if (!belge.visualTreeAsset) uyarilar.Add("Arayuz.uxml yüklenemedi");
        var a = go.AddComponent<Arayuz>();
        a.menuSahnesi = menuSahnesi;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        return a;
    }

    /// <summary>
    /// Ana Menü sahnesi: havada süzülen dev eşyalarla çimenli bir ada, etrafında dönen kamera,
    /// menü arayüzü (Oyuna Başla, Zorluk, Kontroller, Ayarlar, Çıkış, Rekor ve Son Süre) ve menü müziği.
    /// </summary>
    static void MenuSahnesiOlustur()
    {
        var sahne = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Ortam();
        kok = new GameObject("Menu Dekoru").transform;
        bolum = kok;
        yon = 0f;

        // Çimenli ada
        var adaMat = DokuMalzeme("grass_ground", new Vector2(6f, 6f), "Menu Ada Cimen");
        adaMat.SetColor("_BaseColor", new Color(0.62f, 0.95f, 0.45f)); // oyundaki arazi gibi yeşile çek
        var ada = Kutu("Ada", new Vector3(36f, 5f, 36f), adaMat);
        ada.transform.SetParent(kok, true);
        ada.transform.position = new Vector3(0f, -2.5f, 0f);
        var alt = Kutu("Ada Alti", new Vector3(30f, 6f, 30f), DokuMalzeme("concrete_wall_001", new Vector2(4f, 1f)));
        alt.transform.SetParent(kok, true);
        alt.transform.position = new Vector3(0f, -7f, 0f);

        // Adanın üstündekiler
        Dekor("GothicBed_01", 16f, new Vector3(-5f, 0f, 3f), 25f, false);
        Dekor("ClassicNightstand_01", 5f, new Vector3(5f, 0f, 9f), -20f, false);
        Dekor("alarm_clock_01", 2.5f, new Vector3(5f, 3.4f, 9f), 200f, false);
        Dekor("decorative_book_set_01", 5f, new Vector3(9f, 0f, -4f), 70f, false);
        Dekor("wooden_crate_01", 4f, new Vector3(-10f, 0f, -8f), 10f, false);
        var kalem = Kalem(12f);
        kalem.transform.SetParent(kok, true);
        kalem.transform.SetPositionAndRotation(new Vector3(3f, 0.75f, -9f), Quaternion.Euler(0f, 60f, 0f));

        // Havada süzülen eşyalar
        (string ad, float boyut, Vector3 p)[] ucanlar =
        {
            ("rubber_duck_toy", 5f, new Vector3(16f, 9f, 6f)),
            ("football", 4f, new Vector3(-17f, 12f, -3f)),
            ("lemon", 4f, new Vector3(-8f, 16f, 14f)),
            ("croissant", 5f, new Vector3(12f, 18f, -12f)),
            ("cardboard_box_01", 5f, new Vector3(-14f, 7f, 13f)),
            ("Television_01", 5f, new Vector3(0f, 22f, -16f)),
            ("gamepad", 4f, new Vector3(19f, 14f, -4f)),
            ("brass_goblets", 3f, new Vector3(0f, 28f, 0f)),
        };
        for (int i = 0; i < ucanlar.Length; i++)
        {
            var u = Dekor(ucanlar[i].ad, ucanlar[i].boyut, ucanlar[i].p, i * 47f, false);
            var s = u.AddComponent<Suzulme>();
            s.faz = i * 0.37f;
            s.donusHizi = (i % 2 == 0 ? 1f : -1f) * (6f + i);
        }
        Bulutlar(Vector3.zero, 40f);

        var kam = GameObject.FindWithTag("MainCamera");
        var c = kam.GetComponent<Camera>();
        c.farClipPlane = 1500f;
        c.fieldOfView = 55f;
        var veri = c.GetUniversalAdditionalCameraData();
        veri.renderPostProcessing = true;
        veri.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var mk = kam.AddComponent<MenuKamera>();
        mk.merkez = new Vector3(4f, 0f, 0f);

        ArayuzKur(true);
        SesKur();
        EditorSceneManager.SaveScene(sahne, MenuSahneYolu);
    }

    static void SesKur()
    {
        var s = new GameObject("SesYoneticisi").AddComponent<SesYoneticisi>();
        s.menuMuzigi = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Ses/MenuMuzigi.ogg");
        s.oyunMuzigi = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Ses/OyunMuzigi.mp3");
        if (!s.menuMuzigi || !s.oyunMuzigi) uyarilar.Add("Müzik dosyaları yüklenemedi (Assets/Ses)");
    }

    // ------------------------------------------------------------------ ARAZİ, ÇİMEN, DOĞA, BULUT

    static void Arazi(Vector3 merkez)
    {
        KlasorHazirla("Assets/Arazi");
        const float boyut = 900f, yukseklik = 70f;
        Vector3 koken = new Vector3(merkez.x - boyut * 0.5f, 0f, merkez.z - boyut * 0.5f);

        var td = new TerrainData { heightmapResolution = 257 };
        td.size = new Vector3(boyut, yukseklik, boyut);

        // Ortası düz (parkurun altı), kenarlara doğru tepeler
        int n = td.heightmapResolution;
        var h = new float[n, n];
        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            float wx = koken.x + x / (float)(n - 1) * boyut;
            float wz = koken.z + z / (float)(n - 1) * boyut;
            float r = Vector2.Distance(new Vector2(wx, wz), new Vector2(merkez.x, merkez.z));
            float tepe = Mathf.PerlinNoise(wx * 0.007f + 11f, wz * 0.007f + 7f) * 0.7f + Mathf.PerlinNoise(wx * 0.025f, wz * 0.025f) * 0.3f;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(160f, 360f, r));
            h[z, x] = tepe * k * 0.8f + Mathf.PerlinNoise(wx * 0.05f + 3f, wz * 0.05f) * 0.003f;
        }
        td.SetHeights(0, 0, h);

        // Zemin dokusu
        string katmanYolu = "Assets/Arazi/CimKatmani.terrainlayer";
        AssetDatabase.DeleteAsset(katmanYolu);
        var katman = new TerrainLayer
        {
            diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DokuKlasoru}/grass_ground/grass_ground_diff.jpg"),
            normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DokuKlasoru}/grass_ground/grass_ground_nor.jpg"),
            tileSize = new Vector2(6f, 6f),
            diffuseRemapMax = new Vector4(0.62f, 0.95f, 0.45f, 1f) // toprak ağırlıklı dokuyu yeşile çek
        };
        AssetDatabase.CreateAsset(katman, katmanYolu);
        td.terrainLayers = new[] { katman };

        // Sallanan çimen ve çiçekler
        var cim = SaydamDoku("Assets/Arazi/Cim.png");
        var cicek = SaydamDoku("Assets/Arazi/Cicek.png");
        td.SetDetailResolution(1024, 32);
        td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        td.detailPrototypes = new[]
        {
            new DetailPrototype
            {
                prototypeTexture = cim, renderMode = DetailRenderMode.Grass, usePrototypeMesh = false,
                minWidth = 0.9f, maxWidth = 1.6f, minHeight = 0.6f, maxHeight = 1.3f, noiseSpread = 0.3f,
                healthyColor = new Color(0.8f, 1f, 0.6f), dryColor = new Color(0.85f, 0.8f, 0.45f)
            },
            new DetailPrototype
            {
                prototypeTexture = cicek, renderMode = DetailRenderMode.Grass, usePrototypeMesh = false,
                minWidth = 0.9f, maxWidth = 1.3f, minHeight = 0.8f, maxHeight = 1.3f, noiseSpread = 0.5f,
                healthyColor = Color.white, dryColor = new Color(0.9f, 0.9f, 0.85f)
            }
        };
        int dr = td.detailResolution;
        var cimKatman = new int[dr, dr];
        var cicekKatman = new int[dr, dr];
        var rnd = new System.Random(5);
        for (int y = 0; y < dr; y++)
        for (int x = 0; x < dr; x++)
        {
            float nx = x / (float)dr, ny = y / (float)dr;
            float p = Mathf.PerlinNoise(nx * 40f, ny * 40f);
            cimKatman[y, x] = p > 0.22f ? 2 + (int)(p * 4f) : 1;
            cicekKatman[y, x] = Mathf.PerlinNoise(nx * 25f + 50f, ny * 25f + 50f) > 0.66f && rnd.NextDouble() < 0.5 ? 1 : 0;
        }
        td.SetDetailLayer(0, 0, 0, cimKatman);
        td.SetDetailLayer(0, 0, 1, cicekKatman);
        td.wavingGrassStrength = 0.35f;
        td.wavingGrassSpeed = 0.4f;
        td.wavingGrassAmount = 0.35f;
        td.wavingGrassTint = new Color(0.85f, 0.95f, 0.75f);

        string veriYolu = "Assets/Arazi/AraziVerisi.asset";
        AssetDatabase.DeleteAsset(veriYolu);
        AssetDatabase.CreateAsset(td, veriYolu);

        var tgo = Terrain.CreateTerrainGameObject(td);
        tgo.name = "Arazi";
        tgo.transform.position = koken;
        var t = tgo.GetComponent<Terrain>();
        string tmYolu = MalzemeKlasoru + "/Arazi.mat";
        var tm = AssetDatabase.LoadAssetAtPath<Material>(tmYolu);
        if (!tm)
        {
            tm = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            AssetDatabase.CreateAsset(tm, tmYolu);
        }
        t.materialTemplate = tm;
        t.detailObjectDistance = 150f;
        t.detailObjectDensity = 1f;
        t.heightmapPixelError = 4f;
        t.basemapDistance = 400f;
        t.drawInstanced = true;

        DogaSus(t, merkez);
    }

    static Texture2D SaydamDoku(string yol)
    {
        if (AssetImporter.GetAtPath(yol) is TextureImporter ti && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp))
        {
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        var d = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        if (!d) uyarilar.Add("Doku yok: " + yol);
        return d;
    }

    /// <summary>Kaya, eğrelti otu ve çalıları parkurun çevresine serpiştirir.</summary>
    static void DogaSus(Terrain t, Vector3 merkez)
    {
        bolum = new GameObject("Doga").transform;
        bolum.SetParent(kok, false);
        var rnd = new System.Random(11);
        float Rast(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        (string ad, int adet, float min, float max, bool carp)[] liste =
        {
            ("rock_07", 12, 2f, 7f, true),
            ("rock_09", 10, 2f, 6f, true),
            ("fern_02", 45, 1.2f, 2.4f, false),
            ("shrub_03", 18, 2f, 4f, false),
            ("shrub_sorrel_01", 25, 0.8f, 1.6f, false),
        };
        var alcakRota = rota.Where(p => p.y < 8f).ToList();
        foreach (var (ad, adet, min, max, carp) in liste)
        {
            for (int i = 0; i < adet; i++)
            {
                Vector3 p = Vector3.zero;
                bool uygun = false;
                for (int deneme = 0; deneme < 20 && !uygun; deneme++)
                {
                    float a = Rast(0f, Mathf.PI * 2f), r = Rast(15f, 160f);
                    p = merkez + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    uygun = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(0f, 0f, -6f)) > 10f
                            && alcakRota.All(q => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z)) > 8f);
                }
                if (!uygun) continue;
                p.y = t.SampleHeight(p) + t.transform.position.y;
                var go = Dekor(ad, Rast(min, max), p, Rast(0f, 360f), carp);
                if (!carp) go.transform.position += Vector3.down * 0.05f;
            }
        }
    }

    static void Bulutlar(Vector3 merkez, float zirveY)
    {
        bolum = new GameObject("Bulutlar").transform;
        bolum.SetParent(kok, false);
        var mat = Renk("Bulut", new Color(0.96f, 0.97f, 1f), 0f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.3f, 0.32f, 0.36f));
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        var rnd = new System.Random(21);
        float Rast(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        int konan = 0;
        for (int deneme = 0; deneme < 300 && konan < 34; deneme++)
        {
            float a = Rast(0f, Mathf.PI * 2f), r = Rast(50f, 330f);
            var p = merkez + new Vector3(Mathf.Cos(a) * r, Rast(35f, zirveY + 50f), Mathf.Sin(a) * r);
            if (rota.Any(q => Vector3.Distance(q, p) < 30f)) continue;
            var bulut = new GameObject("Bulut " + konan).transform;
            bulut.SetParent(bolum, false);
            bulut.position = p;
            float olcek = Rast(5f, 11f);
            int parca = rnd.Next(5, 9);
            for (int i = 0; i < parca; i++)
            {
                var k = Parca(PrimitiveType.Sphere, bulut,
                    new Vector3(Rast(-1.6f, 1.6f), Rast(-0.25f, 0.4f), Rast(-0.7f, 0.7f)) * olcek,
                    new Vector3(Rast(1.2f, 2f), Rast(0.8f, 1.2f), Rast(1f, 1.6f)) * olcek, mat);
                k.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            konan++;
        }
    }

    // ------------------------------------------------------------------ NESNE / MALZEME YARDIMCILARI

    static GameObject ModelYukle(string ad, string gorunenAd = null)
    {
        string yol = $"{ModelKlasoru}/{ad}/{ad}.fbx";
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (!kaynak)
        {
            uyarilar.Add("Model bulunamadı: " + yol);
            var yedek = GameObject.CreatePrimitive(PrimitiveType.Cube);
            yedek.name = ad + " (EKSIK)";
            return yedek;
        }
        var ic = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
        PrefabUtility.UnpackPrefabInstance(ic, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        // Blender'dan gelen FBX'lerin kökünde "dik dur" dönüşü (-90°) olur; onu bozmamak için modeli
        // boş bir kabın içine koyuyoruz. Döndürme/ölçekleme/yerleştirme hep kaba uygulanır.
        var go = new GameObject(gorunenAd ?? ad);
        ic.transform.SetParent(go.transform, false);
        ic.name = "Model";

        string dokuKlasoru = $"{ModelKlasoru}/{ad}/Dokular";
        bool cokDokulu = AssetDatabase.IsValidFolder(dokuKlasoru);
        var mat = cokDokulu ? null : ModelMalzeme(ad);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var eski = r.sharedMaterials;
            var dizi = new Material[eski.Length];
            for (int i = 0; i < dizi.Length; i++)
                dizi[i] = cokDokulu ? ParcaMalzeme(dokuKlasoru, eski[i] ? eski[i].name : "") : mat;
            r.sharedMaterials = dizi;
        }
        return go;
    }

    /// <summary>
    /// Birden çok doku seti olan modellerde (kitaplar, satranç...) FBX'teki malzeme adına en çok benzeyen
    /// "..._diff" dokusunu bulur ve ona ait URP malzemesini döndürür.
    /// </summary>
    static Material ParcaMalzeme(string klasor, string malzemeAdi)
    {
        var temeller = AssetDatabase.FindAssets("t:Texture2D", new[] { klasor })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(y => System.IO.Path.GetFileNameWithoutExtension(y).EndsWith("_diff"))
            .ToList();
        if (temeller.Count == 0) return Renk("Eksik Doku", Color.gray);

        string Kok(string y) => System.IO.Path.GetFileNameWithoutExtension(y).Replace("_diff", "");
        string SonRakam(string t) => new string(t.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());
        int Puan(string y)
        {
            string k = Kok(y).ToLowerInvariant(), m = malzemeAdi.ToLowerInvariant();
            int ortak = 0;
            while (ortak < k.Length && ortak < m.Length && k[ortak] == m[ortak]) ortak++;
            if (SonRakam(k) != "" && SonRakam(k) == SonRakam(m)) ortak += 5;
            return ortak;
        }
        string en = temeller.OrderByDescending(Puan).First();
        string kok = Kok(en);

        var m2 = MalzemeAl($"{klasor}/{kok}_URP.mat");
        m2.SetColor("_BaseColor", Color.white);
        m2.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(en));
        string nor = temeller.Count > 0 ? AssetDatabase.FindAssets(kok + "_nor_gl", new[] { klasor })
            .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault() : null;
        if (nor != null)
        {
            m2.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor));
            m2.EnableKeyword("_NORMALMAP");
        }
        m2.SetFloat("_Smoothness", 0.3f);
        EditorUtility.SetDirty(m2);
        return m2;
    }

    /// <summary>
    /// Mesh: her parçaya modelin gerçek şeklinde çarpıştırıcı (sabit ve kinematik nesneler için).
    /// Kutu: köke tek bir kutu (düşen/fizikle hareket eden nesneler için). Nesne döndürülmeden ÖNCE çağrılmalı.
    /// </summary>
    static void CarpismaEkle(GameObject go, Carpisma tur)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        if (tur != Carpisma.Sinir)
        {
            int adet = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = tur == Carpisma.Kutu;
                adet++;
            }
            if (adet > 0) return; // iskeletli (rigged) modellerde MeshFilter yok: sınır kutusuna düş
        }

        Bounds b = DunyaSiniri(go);
        var bc = go.AddComponent<BoxCollider>();
        bc.center = go.transform.InverseTransformPoint(b.center);
        Vector3 olcek = go.transform.lossyScale;
        bc.size = new Vector3(b.size.x / olcek.x, b.size.y / olcek.y, b.size.z / olcek.z);
    }

    static GameObject Kutu(string ad, Vector3 boyut, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = ad;
        g.transform.localScale = boyut;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    static GameObject Parca(PrimitiveType tip, Transform ebeveyn, Vector3 yerel, Vector3 olcek, Material m, bool carpisma = false)
    {
        var g = GameObject.CreatePrimitive(tip);
        if (!carpisma) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yerel;
        g.transform.localScale = olcek;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

    static Material MalzemeAl(string yol)
    {
        if (malzemeler.TryGetValue(yol, out var m) && m) return m;
        m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m)
        {
            m = new Material(Lit);
            AssetDatabase.CreateAsset(m, yol);
        }
        // Güvenlik: malzeme bir başka malzemenin türevi olmuş ya da shader'ı değişmişse düzelt
        // (bir keresinde tuş malzemesi URP'nin tel kafes malzemesine bağlanmıştı).
        if (m.parent) m.parent = null;
        if (m.shader != Lit) m.shader = Lit;
        malzemeler[yol] = m;
        return m;
    }

    static Material Renk(string ad, Color c, float parlaklik = 0.3f)
    {
        var m = MalzemeAl($"{MalzemeKlasoru}/{ad}.mat");
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", parlaklik);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material DokuMalzeme(string doku, Vector2 tekrar, string ad = null)
    {
        var m = MalzemeAl($"{MalzemeKlasoru}/{ad ?? doku}.mat");
        DokulariAta(m, $"{DokuKlasoru}/{doku}/{doku}");
        m.SetTextureScale("_BaseMap", tekrar);
        m.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material ModelMalzeme(string model)
    {
        var m = MalzemeAl($"{ModelKlasoru}/{model}/{model}_URP.mat");
        DokulariAta(m, $"{ModelKlasoru}/{model}/{model}");
        m.SetFloat("_Smoothness", 0.3f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void DokulariAta(Material m, string onEk)
    {
        // Bitkilerde saydamlıklı doku (_diffA.png) varsa onu kullan ve "alpha clip" aç.
        var saydam = AssetDatabase.LoadAssetAtPath<Texture2D>(onEk + "_diffA.png");
        var diff = saydam ? saydam : AssetDatabase.LoadAssetAtPath<Texture2D>(onEk + "_diff.jpg");
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(onEk + "_nor.jpg");
        m.SetColor("_BaseColor", Color.white);
        if (saydam)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f); // iki yüzlü yaprak
            m.doubleSidedGI = true;
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        if (diff) m.SetTexture("_BaseMap", diff);
        else uyarilar.Add("Doku yok: " + onEk + "_diff.jpg");
        if (nor)
        {
            m.SetTexture("_BumpMap", nor);
            m.EnableKeyword("_NORMALMAP");
        }
    }

    /// <summary>"_nor.jpg" ile biten dokuları Normal Map olarak işaretler (bir kez).</summary>
    static void NormalHaritalariniAyarla()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ModelKlasoru, DokuKlasoru }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            if (!yol.EndsWith("_nor.jpg") && !System.IO.Path.GetFileNameWithoutExtension(yol).EndsWith("_nor_gl")) continue;
            if (AssetImporter.GetAtPath(yol) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
        }
    }

    static void KlasorHazirla(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = System.IO.Path.GetDirectoryName(yol).Replace('\\', '/');
        AssetDatabase.CreateFolder(ust, System.IO.Path.GetFileName(yol));
    }
}
