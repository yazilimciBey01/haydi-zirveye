using System;
using UnityEngine;

/// <summary>
/// Oyuncu karakterinin hareketi: yürüme, Shift ile koşma, zıplama, hareketli platformlara binme,
/// rampada yürüme/kayma. Rigidbody'nin hızını doğrudan bu script yönetir; böylece kontrol hassas
/// ve tahmin edilebilir olur. Fizik motorunun yerçekimi yerine kendi yerçekimimizi kullanırız.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class OyuncuKontrol : MonoBehaviour
{
    [Header("Hareket")]
    public float yurumeHizi = 7f;
    [Tooltip("Shift basılıyken hız.")]
    public float kosmaHizi = 11f;
    [Tooltip("Yerdeyken hıza ne kadar çabuk ulaşılır (m/s²). Buzda bu değer 'tutunma' ile çarpılır.")]
    public float zeminIvmesi = 70f;
    [Tooltip("Havadayken yön değiştirme gücü (m/s²).")]
    public float havaIvmesi = 25f;
    public float donmeHizi = 12f;

    [Header("Zıplama")]
    public float ziplamaHizi = 11f;
    public float yercekimi = 28f;
    public float maxDusmeHizi = 40f;
    [Tooltip("Platformun kenarından düştükten sonra hâlâ zıplayabildiğin süre.")]
    public float coyoteSuresi = 0.12f;
    [Tooltip("Yere değmeden hemen önce basılan zıplamanın hatırlanma süresi.")]
    public float ziplamaTamponu = 0.15f;

    [Header("Zemin")]
    public float zeminMesafesi = 0.15f;
    [Tooltip("Bundan daha yüksekten düşülürse 'düşüş' sayılır.")]
    public float dususEsigi = 8f;

    public const int OyuncuKatmani = 2; // "Ignore Raycast" katmanı: zemin ve kamera ışınları oyuncuyu görmez

    /// <summary>Menüdeyken / duraklatılmışken false: tuşlar dinlenmez.</summary>
    public bool KontrolAktif { get; set; } = true;
    public bool Yerde { get; private set; }
    public bool Kosuyor { get; private set; }
    public Vector3 Hiz => rb.linearVelocity;
    public Vector3 YuzeyHizi { get; private set; }
    public float HavadaSure { get; private set; }

    public Collider ZeminCollider { get; private set; }

    /// <summary>
    /// Girdi kaynağı. Varsayılan klavye/gamepad; test botu kendi girdisini takar.
    /// (SOLID — Bağımlılığın Tersine Çevrilmesi: oyuncu somut aygıta değil IOyuncuGirdisi'ne bağlı.)
    /// </summary>
    public IOyuncuGirdisi Girdi { get; set; } = new KlavyeGirdisi();

    public event Action Zipladi;
    public event Action<float> Indi;      // parametre: yere çarpma hızı
    public event Action Firlatildi;
    /// <summary>Eşikten yüksek bir düşüşten sonra yere inince (parametre: düşülen metre).</summary>
    public event Action<float> YuksektenDustu;

    Rigidbody rb;
    CapsuleCollider kapsul;
    Transform kamera;

    Vector3 hareketYonu;
    bool ziplaTutuluyor, kosmaTutuluyor;
    float tamponSayac, coyoteSayac;
    float sonZiplamaZamani = -10f;
    bool ziplamaKesilebilir;
    float havaTepeY;
    float oncekiDikeyHiz;
    Vector3 ruzgarHizi;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        kapsul = GetComponent<CapsuleCollider>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        havaTepeY = transform.position.y;
    }

    void Start()
    {
        if (Camera.main) kamera = Camera.main.transform;
    }

    // Girdiyi Update'te okuruz (her karede), fiziği FixedUpdate'te uygularız.
    void Update()
    {
        if (!KontrolAktif || Girdi == null)
        {
            hareketYonu = Vector3.zero;
            ziplaTutuluyor = kosmaTutuluyor = Kosuyor = false;
            return;
        }
        Girdi.Oku(kamera);
        hareketYonu = Girdi.HareketYonu;
        ziplaTutuluyor = Girdi.ZiplaTutuluyor;
        kosmaTutuluyor = Girdi.KosuTutuluyor;
        if (Girdi.ZiplaBasildi) tamponSayac = ziplamaTamponu;
        Kosuyor = kosmaTutuluyor && hareketYonu.sqrMagnitude > 0.01f;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 v = rb.linearVelocity;
        bool oncekiYerde = Yerde;

        // 1) Zemin kontrolü. Zıpladıktan hemen sonra kısa süre "yerde" sayılmayız.
        bool zeminVar = ZeminBul(out RaycastHit hit);
        Yerde = zeminVar && Time.time - sonZiplamaZamani > 0.15f;
        // Yükselirken bir kenara/köşeye sürtünmek "yere basmak" değildir (yoksa zıplama kenarda takılıp kalır).
        if (Yerde)
        {
            var aday = hit.collider.GetComponentInParent<Yuzey>();
            float yuzeyDikey = aday ? aday.NoktaHizi(hit.point).y : 0f;
            // Rampada yukarı yürürken doğal olarak yükseliriz: izin verilen dikey hız eğime göre artar.
            float ny = Mathf.Clamp(hit.normal.y, 0.2f, 1f);
            float egimPayi = new Vector2(v.x, v.z).magnitude * Mathf.Sqrt(1f - ny * ny) / ny;
            if (v.y - yuzeyDikey > 1f + egimPayi) Yerde = false;
        }
        ZeminCollider = Yerde ? hit.collider : null;

        // 2) Üzerinde durduğumuz yüzeyin hızı (hareketli platform, yürüyen bant) ve tutunması (buz).
        Vector3 yuzeyHizi = Vector3.zero;
        float tutunma = 1f;
        IZiplatici trambolin = null;
        if (Yerde)
        {
            trambolin = hit.collider.GetComponentInParent<IZiplatici>();
            var yuzey = hit.collider.GetComponentInParent<Yuzey>();
            if (yuzey)
            {
                yuzeyHizi = yuzey.NoktaHizi(hit.point);
                tutunma = yuzey.tutunma;
            }
            coyoteSayac = coyoteSuresi;
            HavadaSure = 0f;
        }
        else
        {
            coyoteSayac -= dt;
            HavadaSure += dt;
        }
        YuzeyHizi = yuzeyHizi;
        tamponSayac -= dt;

        if (Yerde && !oncekiYerde) Indi?.Invoke(-oncekiDikeyHiz);
        DususTakibi(oncekiYerde);

        // 3) Yatay hareket: hedef hıza doğru ivmelen.
        float hiz = Kosuyor ? kosmaHizi : yurumeHizi;
        Vector3 hedef = hareketYonu * hiz + new Vector3(yuzeyHizi.x, 0f, yuzeyHizi.z) + ruzgarHizi;
        ruzgarHizi = Vector3.zero;
        float ivme = Yerde ? zeminIvmesi * tutunma : havaIvmesi;
        Vector3 yatay = Vector3.MoveTowards(new Vector3(v.x, 0f, v.z), hedef, ivme * dt);

        // 4) Dikey hareket.
        if (Yerde)
        {
            // Rampada hareketi yüzeye paralel yap: yokuş yukarı/aşağı zıplamadan yürünür.
            Vector3 n = ZeminNormali();
            Vector3 yuzeyYatay = new Vector3(yuzeyHizi.x, 0f, yuzeyHizi.z);
            Vector3 goreli = yatay - yuzeyYatay;
            if (tutunma < 1f && n.y < 0.99f)
            {
                // Kaygan rampada aşağı doğru kayarsın.
                Vector3 kayma = Vector3.ProjectOnPlane(Vector3.down * yercekimi, n) * (1f - tutunma) * dt;
                goreli += new Vector3(kayma.x, 0f, kayma.z);
            }
            Vector3 egimli = Vector3.ProjectOnPlane(goreli, n);
            if (egimli.sqrMagnitude > 1e-6f) egimli = egimli.normalized * goreli.magnitude;
            v = egimli + yuzeyHizi; // platformla birlikte in/çık
        }
        else
        {
            v = new Vector3(yatay.x, Mathf.Max(v.y - yercekimi * dt, -maxDusmeHizi), yatay.z);
        }

        // 5) Zıplama (tampon + coyote time sayesinde affedici).
        if (tamponSayac > 0f && coyoteSayac > 0f)
        {
            v.y = ziplamaHizi + Mathf.Max(0f, yuzeyHizi.y);
            tamponSayac = 0f;
            coyoteSayac = 0f;
            sonZiplamaZamani = Time.time;
            ziplamaKesilebilir = true;
            Yerde = false;
            Zipladi?.Invoke();
        }
        // Trambolin: yere değdiğin an fırlatır. Boşluk basılıysa daha yükseğe.
        if (trambolin != null && Yerde)
        {
            v.y = trambolin.Guc * (ziplaTutuluyor ? 1.2f : 1f);
            tamponSayac = 0f;
            coyoteSayac = 0f;
            sonZiplamaZamani = Time.time;
            ziplamaKesilebilir = false;
            Yerde = false;
            trambolin.Esnet();
            Firlatildi?.Invoke();
        }

        // Tuşu erken bırakırsan daha alçak zıplarsın.
        if (ziplamaKesilebilir && !ziplaTutuluyor && v.y > 0f)
        {
            v.y *= 0.5f;
            ziplamaKesilebilir = false;
        }

        rb.linearVelocity = v;
        oncekiDikeyHiz = v.y;

        // 6) Karakteri gittiği yöne çevir.
        if (hareketYonu.sqrMagnitude > 0.01f)
        {
            Quaternion hedefRot = Quaternion.LookRotation(hareketYonu);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, hedefRot, donmeHizi * dt));
        }
    }

    bool ZeminBul(out RaycastHit hit)
    {
        float r = kapsul.radius * 0.9f;
        Vector3 merkez = rb.position + rb.rotation * kapsul.center;
        float mesafe = kapsul.height * 0.5f - r + zeminMesafesi;
        if (Physics.SphereCast(merkez, r, Vector3.down, out hit, mesafe,
                ~(1 << OyuncuKatmani), QueryTriggerInteraction.Ignore))
        {
            return hit.normal.y > 0.5f; // çok dik yüzeyler zemin sayılmaz
        }
        return false;
    }

    // Ayağın tam altındaki yüzeyin eğimi (küre ışını kenarlarda yanıltıcı normal verebildiği için ayrı ışın).
    Vector3 ZeminNormali()
    {
        Vector3 merkez = rb.position + rb.rotation * kapsul.center;
        if (Physics.Raycast(merkez, Vector3.down, out RaycastHit h, kapsul.height * 0.5f + 0.5f,
                ~(1 << OyuncuKatmani), QueryTriggerInteraction.Ignore) && h.normal.y > 0.5f)
            return h.normal;
        return Vector3.up;
    }

    // Havadayken ulaşılan en yüksek noktayı tutar; yere inince çok düştüysek yöneticiye bildirir.
    void DususTakibi(bool oncekiYerde)
    {
        float y = rb.position.y;
        if (!Yerde)
        {
            havaTepeY = Mathf.Max(havaTepeY, y);
            return;
        }
        if (!oncekiYerde)
        {
            float fark = havaTepeY - y;
            if (fark > dususEsigi) YuksektenDustu?.Invoke(fark);
        }
        havaTepeY = y;
    }

    /// <summary>Zıplatma platformu, sarkaç vb. oyuncuyu fırlatmak için bunu çağırır.</summary>
    public void Firlat(Vector3 hiz)
    {
        rb.linearVelocity = hiz;
        sonZiplamaZamani = Time.time;
        coyoteSayac = 0f;
        tamponSayac = 0f;
        ziplamaKesilebilir = false;
        Yerde = false;
        Firlatildi?.Invoke();
    }

    /// <summary>Rüzgâr alanları her fizik adımında çağırır; o adımın hedef hızına eklenir.</summary>
    public void RuzgarEkle(Vector3 hiz) => ruzgarHizi += hiz;

    /// <summary>Oyuncuyu bir noktaya ışınlar (kontrol noktası, başa dönüş).</summary>
    public void Isinla(Vector3 nokta, float yon = float.NaN)
    {
        rb.position = nokta;
        transform.position = nokta;
        if (!float.IsNaN(yon))
        {
            rb.rotation = Quaternion.Euler(0f, yon, 0f);
            transform.rotation = rb.rotation;
        }
        rb.linearVelocity = Vector3.zero;
        havaTepeY = nokta.y;
        Yerde = false;
        HavadaSure = 0f;
    }
}
