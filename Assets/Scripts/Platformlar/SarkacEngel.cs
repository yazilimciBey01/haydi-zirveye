using UnityEngine;

/// <summary>
/// Sağa sola sallanan sarkaç. Bu nesne sarkacın asıldığı noktadır (pivot);
/// kol ve ağırlık bunun alt nesneleridir. Oyuncuya çarparsa onu savurur.
/// </summary>
public class SarkacEngel : HareketliYuzey
{
    [Tooltip("Sallanma ekseni (dünya). Köprü boyunca verilirse sarkaç köprünün üstünden yana doğru geçer.")]
    public Vector3 eksen = Vector3.forward;
    public float aci = 60f;
    public float periyot = 2.6f;
    [Range(0f, 1f)] public float faz;
    public float itmeGucu = 13f;
    public float yukariGuc = 6f;

    protected override void Hesapla(float t, out Vector3 poz, out Quaternion rot)
    {
        poz = baslangicPoz;
        float a = aci * Mathf.Sin((t / periyot + faz) * 2f * Mathf.PI);
        rot = Quaternion.AngleAxis(a, eksen) * baslangicRot;
    }

    void OnCollisionEnter(Collision c)
    {
        var oyuncu = c.rigidbody ? c.rigidbody.GetComponent<OyuncuKontrol>() : null;
        if (!oyuncu) return;

        Vector3 temas = c.GetContact(0).point;
        Vector3 yon = NoktaHizi(temas);
        yon.y = 0f;
        if (yon.sqrMagnitude < 1f) // sarkaç dönüş noktasındaysa oyuncuyu uzağa it
        {
            yon = oyuncu.transform.position - temas;
            yon.y = 0f;
        }
        oyuncu.Firlat(yon.normalized * itmeGucu + Vector3.up * yukariGuc);
    }
}
