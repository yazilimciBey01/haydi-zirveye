using UnityEngine;

/// <summary>
/// Oyuncunun üzerinde durabildiği "özel" yüzeylerin temel sınıfı.
/// Oyuncu, bastığı yüzeyden iki şey sorar:
///  - NoktaHizi: ayağımın altındaki nokta ne hızla gidiyor? (platformla birlikte taşınmak için)
///  - tutunma : ne kadar kontrol edebiliyorum? (1 = normal, 0.05 = buz)
/// </summary>
public class Yuzey : MonoBehaviour
{
    [Range(0.02f, 1f)] public float tutunma = 1f;

    public virtual Vector3 NoktaHizi(Vector3 nokta) => Vector3.zero;
}

/// <summary>
/// Kendi kendine hareket eden yüzeylerin ortak kodu. Alt sınıflar yalnızca
/// "t anında nerede ve hangi açıda olmalıyım?" sorusunu cevaplar (Hesapla).
/// Hız, iki fizik adımı arasındaki farktan otomatik bulunur.
/// </summary>
public abstract class HareketliYuzey : Yuzey
{
    protected Rigidbody rb;
    protected Vector3 baslangicPoz;
    protected Quaternion baslangicRot;
    Vector3 dogrusalHiz;
    Vector3 acisalHiz; // radyan/sn

    protected abstract void Hesapla(float t, out Vector3 poz, out Quaternion rot);

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!rb) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        baslangicPoz = transform.position;
        baslangicRot = transform.rotation;
    }

    void Start()
    {
        Hesapla(Time.fixedTime, out Vector3 p, out Quaternion r);
        transform.SetPositionAndRotation(p, r);
        rb.position = p;
        rb.rotation = r;
    }

    protected virtual void FixedUpdate()
    {
        Hesapla(Time.fixedTime, out Vector3 p, out Quaternion r);
        float dt = Time.fixedDeltaTime;

        dogrusalHiz = (p - rb.position) / dt;
        (r * Quaternion.Inverse(rb.rotation)).ToAngleAxis(out float aci, out Vector3 eksen);
        if (aci > 180f) aci -= 360f;
        acisalHiz = float.IsFinite(eksen.x) ? eksen * (aci * Mathf.Deg2Rad / dt) : Vector3.zero;

        rb.MovePosition(p);
        rb.MoveRotation(r);
    }

    public override Vector3 NoktaHizi(Vector3 nokta)
    {
        return dogrusalHiz + Vector3.Cross(acisalHiz, nokta - rb.position);
    }
}
