using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>
/// Otomatik oyun testi. Unity "-otoTest" komut satırı argümanıyla açılınca kendiliğinden devreye girer
/// (normal oyunda hiçbir etkisi yoktur). Yaptıkları:
///  1) Menü ve oyun başı ekran görüntüleri, karakterin görünürlük ve boy raporu;
///  2) Parkur botu: her adımdan bir sonrakine koşup zıplamayı dener, ulaşamadıklarını raporlar;
///  3) Sonuçları Logs/OtoTest/ klasörüne yazar ve Unity'yi kapatır.
/// </summary>
public class OtoTestAjan : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Baslat()
    {
        if (!System.Environment.GetCommandLineArgs().Contains("-otoTest")) return;
        if (FindAnyObjectByType<OtoTestAjan>()) return;
        var g = new GameObject("OtoTestAjan");
        DontDestroyOnLoad(g);
        g.AddComponent<OtoTestAjan>();
    }

    string klasor;
    readonly StringBuilder rapor = new StringBuilder();
    OyuncuKontrol oyuncu;
    readonly OtoGirdi bot = new OtoGirdi(); // klavye yerine takılan girdi (IOyuncuGirdisi)
    ParkurVerisi veri;
    bool adimSonucu;
    string adimNedeni;
    int ekranNo;
    readonly System.Collections.Generic.Dictionary<string, float> girmeler = new System.Collections.Generic.Dictionary<string, float>();
    CapsuleCollider kapsul;

    /// <summary>Oyuncunun kapsülü bir nesnenin içine 15 cm'den fazla girmiş mi? (fizik hatası denetimi)</summary>
    void GirmeOlc()
    {
        if (!kapsul) kapsul = oyuncu.GetComponent<CapsuleCollider>();
        Vector3 m = oyuncu.transform.TransformPoint(kapsul.center);
        float yari = kapsul.height * 0.5f - kapsul.radius;
        foreach (var c in Physics.OverlapCapsule(m + Vector3.up * yari, m - Vector3.up * yari, kapsul.radius,
                     ~(1 << OyuncuKontrol.OyuncuKatmani), QueryTriggerInteraction.Ignore))
        {
            if (!Physics.ComputePenetration(kapsul, oyuncu.transform.position, oyuncu.transform.rotation,
                    c, c.transform.position, c.transform.rotation, out _, out float derinlik)) continue;
            if (derinlik < 0.15f) continue;
            var ust = c.transform.parent;
            string ad = $"{(ust && ust.name == "Model" && ust.parent ? ust.parent.name : ust ? ust.name : "-")}/{(c.name == "Model" && ust ? ust.name : c.name)}";
            girmeler[ad] = Mathf.Max(girmeler.TryGetValue(ad, out float d) ? d : 0f, derinlik);
        }
    }

    void Yaz(string s)
    {
        rapor.AppendLine(s);
        Debug.Log("[OtoTest] " + s);
        File.WriteAllText(Path.Combine(klasor, "rapor.txt"), rapor.ToString());
    }

    IEnumerator Start()
    {
        klasor = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/OtoTest"));
        Directory.CreateDirectory(klasor);
        foreach (var f in Directory.GetFiles(klasor)) File.Delete(f);
        float baslangic = Time.realtimeSinceStartup;

        yield return new WaitForSeconds(2f);
        var oy = OyunYoneticisi.Ornek;
        veri = FindAnyObjectByType<ParkurVerisi>();
        if (!oy || !veri)
        {
            Yaz("HATA: OyunYoneticisi veya ParkurVerisi yok");
            Bitir();
            yield break;
        }
        oyuncu = oy.oyuncu;
        Yaz($"Durum: {oy.Su}, adım sayısı: {veri.Sayi}, zirve: {oy.ZirveY:0} m, bölümler: {string.Join(", ", veri.bolumAdlari ?? new string[0])}");
        yield return new WaitForSeconds(1f);
        KarakterRaporu();
        Ekran("oyun_basi");
        yield return ArayuzluEkran("oyun_arayuz");
        oy.Duraklat();
        yield return new WaitForSecondsRealtime(0.6f);
        yield return ArayuzluEkran("duraklat_arayuz");
        oy.Devam();

        // Biraz ileri koş: animasyon ve kamera takibi
        oyuncu.Girdi = bot;
        bot.yon = oyuncu.transform.forward;
        bot.kos = true;
        yield return new WaitForSeconds(0.6f);
        Ekran("kosarken");
        KarakterRaporu();
        bot.yon = Vector3.zero;

        Time.timeScale = 2f;
        int basarili = 0, basarisiz = 0;
        var basarisizlar = new StringBuilder();
        for (int i = 0; i + 1 < veri.Sayi; i++)
        {
            bool oldu = false;
            string neden = "";
            for (int deneme = 0; deneme < 4 && !oldu; deneme++)
            {
                yield return AdimDene(i, deneme);
                oldu = adimSonucu;
                neden = adimNedeni;
            }
            string ad = $"{i,2} {Ad(i)} → {Ad(i + 1)}";
            if (oldu) basarili++;
            else
            {
                basarisiz++;
                basarisizlar.AppendLine($"  BAŞARISIZ {ad}: {neden}");
                Ekran($"hata_{i:00}");
            }
            Yaz($"{(oldu ? "ok " : "XX ")} {ad}  {(oldu ? "" : neden)}");
            if (i % 12 == 0) Ekran($"adim_{i:00}");
            if (Time.realtimeSinceStartup - baslangic > 1500f)
            {
                Yaz("Zaman sınırı aşıldı, test kesildi.");
                break;
            }
        }
        Time.timeScale = 1f;
        Yaz($"\nSONUÇ: {basarili} başarılı, {basarisiz} başarısız\n{basarisizlar}");
        Yaz($"NESNEYE GİRME (15 cm üstü): {girmeler.Count} nesne");
        foreach (var g in girmeler.OrderByDescending(x => x.Value).Take(20)) Yaz($"   {g.Value:0.00} m  {g.Key}");

        // Zirve testi: kupaya ışınla
        if (Zirve.Ornek)
        {
            oyuncu.Girdi = bot;
            oyuncu.Isinla(Zirve.Ornek.transform.position + Vector3.up * 1f);
            yield return new WaitForSeconds(1f);
            Yaz($"Zirve sonrası durum: {oy.Su}");
            Ekran("zirve");
            yield return ArayuzluEkran("bitis_arayuz");
        }

        // Ana Menü sahnesi
        UnityEngine.SceneManagement.SceneManager.LoadScene(OyunYoneticisi.MenuSahnesi);
        yield return new WaitForSeconds(2.5f);
        Ekran("anamenu");
        yield return ArayuzluEkran("anamenu_arayuz");
        Bitir();
    }

    string Ad(int i) => veri.adimlar[i] ? veri.adimlar[i].name : "?";

    bool AdimaAit(Collider c, int i)
    {
        if (!c || !veri.adimlar[i]) return false;
        return c.transform == veri.adimlar[i] || c.transform.IsChildOf(veri.adimlar[i]);
    }

    IEnumerator AdimDene(int i, int deneme)
    {
        adimSonucu = false;
        adimNedeni = "";
        // Kaybolan platform kapalıysa açılmasını bekle; dönen platformlarda noktanın dünyadaki ilk yerini kullan.
        var ysp = veri.adimlar[i] ? veri.adimlar[i].GetComponent<YanipSonenPlatform>() : null;
        for (float w = 0f; ysp && w < 5f && !ysp.GetComponentInChildren<Collider>().enabled; w += Time.deltaTime) yield return null;
        var coken = veri.adimlar[i] ? veri.adimlar[i].GetComponent<CokenPlatform>() : null;
        for (float w = 0f; coken && coken.Calisiyor && w < 8f; w += Time.deltaTime) yield return null; // düştüyse geri gelsin
        bool donen = veri.adimlar[i] && veri.adimlar[i].GetComponent<DonenPlatform>();
        Vector3 a = donen ? veri.dunyaNoktalari[i] : veri.Nokta(i);
        Vector3 b0 = veri.Nokta(i + 1);
        Vector3 bak = b0 - a;
        bak.y = 0f;
        oyuncu.Girdi = bot;
        bot.yon = Vector3.zero;
        bot.ziplaTut = false;
        oyuncu.Isinla(a + Vector3.up * 1.15f, bak.sqrMagnitude > 0.01f ? Quaternion.LookRotation(bak).eulerAngles.y : 0f);
        yield return new WaitForSeconds(0.25f + deneme * 0.6f); // her denemede farklı zamanlama (yanıp sönen/hareketli platformlar)

        float t = 0f, ziplamaZamani = -1f, bekleme = 0f;
        bool ziplandi = false;
        float enYuksek = oyuncu.transform.position.y;
        while (t < 9f + bekleme)
        {
            t += Time.deltaTime;
            Vector3 p = oyuncu.transform.position;
            enYuksek = Mathf.Max(enYuksek, p.y);
            if (t > 0.5f) GirmeOlc(); // ışınlandıktan hemen sonrası sayılmaz
            Vector3 hedef = veri.Nokta(i + 1);
            Vector3 d = hedef - p;
            float dikey = hedef.y - (p.y - 1f);
            d.y = 0f;
            bool trambolinUstunde = oyuncu.ZeminCollider && oyuncu.ZeminCollider.GetComponentInParent<ZiplatmaPlatformu>();

            // Hedef çok yüksekteyse ya da dikey hareketli platform uygun yükseklikte değilse bekle
            var hp = veri.adimlar[i + 1] ? veri.adimlar[i + 1].GetComponent<HareketliPlatform>() : null;
            var hpBen = veri.adimlar[i] ? veri.adimlar[i].GetComponent<HareketliPlatform>() : null;
            bool asansor = (hp && Mathf.Abs(hp.hareket.y) > 0.5f) || (hpBen && Mathf.Abs(hpBen.hareket.y) > 0.5f);
            bool uygunDegil = asansor && Mathf.Abs(dikey) > 1.2f; // yalnız asansörü bekle (rampalar vb. için bekleme yok)
            if (!ziplandi && oyuncu.Yerde && uygunDegil && bekleme < 9f)
            {
                bekleme += Time.deltaTime;
                bot.yon = Vector3.zero;
                yield return null;
                continue;
            }

            // Hedefin üstüne gelince yavaşla (havadayken taşıp geçmesin)
            bot.yon = d.magnitude > 0.25f ? d.normalized * Mathf.Clamp01(d.magnitude / (oyuncu.Yerde ? 0.5f : 2f)) : Vector3.zero;

            // Trambolin inişleri: oyuncu "yerde" görünmeden fırlatılır; zemin bilgisine doğrudan bak.
            if (AdimaAit(oyuncu.ZeminCollider, i + 1))
            {
                adimSonucu = true;
                yield break;
            }
            bot.kos = true;
            // Gerçek oyuncu gibi: zıplayınca tuşu tepe noktasına kadar basılı tut (erken bırakmak zıplamayı yarıya indirir)
            bot.ziplaTut = ziplandi && (Time.time - ziplamaZamani < 0.1f || oyuncu.Hiz.y > 0f);

            if (oyuncu.Yerde)
            {
                if (AdimaAit(oyuncu.ZeminCollider, i + 1))
                {
                    adimSonucu = true;
                    yield break;
                }
                bool kendiAdimimda = AdimaAit(oyuncu.ZeminCollider, i);
                // Kenara geldiysem (önümde zemin yoksa) zıpla
                Vector3 ileri = d.sqrMagnitude > 0.01f ? d.normalized : oyuncu.transform.forward;
                bool onundeZemin = Physics.Raycast(p + ileri * 0.9f + Vector3.up * 0.2f, Vector3.down, 2.2f,
                    ~(1 << OyuncuKontrol.OyuncuKatmani), QueryTriggerInteraction.Ignore);
                bool onundeDuvar = Physics.Raycast(p + Vector3.down * 0.5f, ileri, 1.0f,
                    ~(1 << OyuncuKontrol.OyuncuKatmani), QueryTriggerInteraction.Ignore);
                if (t > 8f && t < 8f + Time.deltaTime * 1.5f)
                    Yaz($"   ayrıntı: yerde={oyuncu.Yerde} hız={oyuncu.Hiz} önündeZemin={onundeZemin} önündeDuvar={onundeDuvar} p={p}");
                if (!onundeZemin || onundeDuvar || d.magnitude < 1.2f)
                {
                    if (Time.time - ziplamaZamani > 0.4f)
                    {
                        bot.ziplaBas = true;
                        ziplamaZamani = Time.time;
                        ziplandi = true;
                    }
                }
                if (!kendiAdimimda && ziplandi && Time.time - ziplamaZamani > 0.3f && oyuncu.ZeminCollider)
                {
                    adimNedeni = $"başka yere indi: {oyuncu.ZeminCollider.transform.root.name}/{oyuncu.ZeminCollider.name} (hedefe {d.magnitude:0.0} m, dikey {dikey:0.0} m)";
                    yield break;
                }
            }
            if (p.y < Mathf.Min(hedef.y, veri.Nokta(i).y) - 5f && !(asansor && oyuncu.Yerde && AdimaAit(oyuncu.ZeminCollider, i)))
            {
                adimNedeni = $"düştü (yatay {d.magnitude:0.0} m kala, çıkılan en yüksek {enYuksek - (veri.Nokta(i).y + 1f):0.0} m, hedef yükseklik farkı {hedef.y - veri.Nokta(i).y:0.0} m)";
                yield break;
            }
            yield return null;
        }
        adimNedeni = $"zaman aşımı (hedefe {Vector3.Distance(oyuncu.transform.position, veri.Nokta(i + 1)):0.0} m, zemin: {(oyuncu.ZeminCollider ? oyuncu.ZeminCollider.name : "yok")}, en yüksek +{enYuksek - (veri.Nokta(i).y + 1f):0.0} m)";
    }

    void KarakterRaporu()
    {
        var smr = oyuncu.GetComponentInChildren<SkinnedMeshRenderer>();
        var anim = oyuncu.GetComponentInChildren<Animator>();
        if (!smr)
        {
            Yaz("KARAKTER: SkinnedMeshRenderer yok!");
            return;
        }
        var b = smr.bounds;
        Yaz($"KARAKTER: görünür={smr.isVisible} etkin={smr.enabled} sınır merkez={b.center} boyut={b.size} | oyuncu={oyuncu.transform.position} " +
            $"| kemik kökü={smr.rootBone?.name} kökÖlçek={smr.rootBone?.lossyScale} | animator={(anim ? $"{anim.isInitialized} avatar={(anim.avatar ? anim.avatar.name : "yok")} geçerli={(anim.avatar ? anim.avatar.isValid : false)} durum={anim.GetCurrentAnimatorStateInfo(0).shortNameHash}" : "yok")}");
        var mesh = new Mesh();
        smr.BakeMesh(mesh, true);
        var v = mesh.vertices;
        if (v.Length > 0)
        {
            var m = smr.transform;
            float minY = v.Min(x => m.TransformPoint(x).y), maxY = v.Max(x => m.TransformPoint(x).y);
            Yaz($"KARAKTER pişmiş mesh: köşe={v.Length} dünya Y aralığı {minY:0.00}..{maxY:0.00} (boy {maxY - minY:0.00} m)");
        }
        Destroy(mesh);
    }

    void Ekran(string ad)
    {
        var kam = Camera.main;
        if (!kam) return;
        var rt = new RenderTexture(1280, 720, 24);
        var onceki = kam.targetTexture;
        kam.targetTexture = rt;
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        kam.targetTexture = onceki;
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(klasor, $"{ekranNo++:00}_{ad}.png"), tex.EncodeToPNG());
        Destroy(rt);
        Destroy(tex);
    }

    /// <summary>3B görüntü + UI Toolkit arayüzünü birleştirip kaydeder.</summary>
    IEnumerator ArayuzluEkran(string ad)
    {
        var belge = FindAnyObjectByType<UnityEngine.UIElements.UIDocument>();
        var kam = Camera.main;
        if (!belge || !kam) yield break;
        const int W = 1600, H = 900;
        var uiRt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var ps = belge.panelSettings;
        ps.targetTexture = uiRt;
        ps.clearColor = true;
        ps.colorClearValue = new Color(0f, 0f, 0f, 0f);
        for (int i = 0; i < 3; i++) yield return null;

        var kamRt = new RenderTexture(W, H, 24);
        kam.targetTexture = kamRt;
        kam.Render();
        kam.targetTexture = null;

        Texture2D Oku(RenderTexture rt, TextureFormat f)
        {
            RenderTexture.active = rt;
            var t = new Texture2D(W, H, f, false);
            t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            return t;
        }
        var sahne = Oku(kamRt, TextureFormat.RGB24);
        var ui = Oku(uiRt, TextureFormat.RGBA32);
        ps.targetTexture = null;
        ps.clearColor = false;

        var a = sahne.GetPixels32();
        var b = ui.GetPixels32();
        for (int i = 0; i < a.Length; i++)
        {
            float al = b[i].a / 255f;
            a[i] = new Color32((byte)Mathf.Clamp(b[i].r + a[i].r * (1f - al), 0, 255),
                               (byte)Mathf.Clamp(b[i].g + a[i].g * (1f - al), 0, 255),
                               (byte)Mathf.Clamp(b[i].b + a[i].b * (1f - al), 0, 255), 255);
        }
        sahne.SetPixels32(a);
        sahne.Apply();
        File.WriteAllBytes(Path.Combine(klasor, $"{ekranNo++:00}_{ad}.png"), sahne.EncodeToPNG());
        Destroy(sahne);
        Destroy(ui);
        Destroy(uiRt);
        Destroy(kamRt);
    }

    void Bitir()
    {
        // Botun ışınlanarak "bitirdiği" süreler gerçek rekor değildir: sil.
        foreach (var k in new[] { "rekorNormal", "rekorZor", "sonSure", "sonTamam", "sonZor" }) PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
        Yaz("TEST BİTTİ");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
