using UnityEngine;

/// <summary>
/// Oyuncu içinden geçince kaydedilen nokta (yalnız Normal zorlukta). R tuşu buraya döndürür.
/// Bayrak kırmızıdan yeşile döner ve hafifçe dalgalanır.
/// </summary>
public class KontrolNoktasi : MonoBehaviour
{
    public Renderer bayrak;
    public Color pasifRenk = new Color(0.9f, 0.25f, 0.2f);
    public Color aktifRenk = new Color(0.25f, 0.95f, 0.4f);

    bool aktif;
    Vector3 bayrakOlcek;

    public Vector3 DonusNoktasi => transform.position + Vector3.up * 1.2f;

    void Start()
    {
        if (bayrak) bayrakOlcek = bayrak.transform.localScale;
        Boya(pasifRenk);
    }

    void Update()
    {
        if (!bayrak) return;
        float d = 1f + 0.08f * Mathf.Sin(Time.time * (aktif ? 9f : 4f));
        bayrak.transform.localScale = new Vector3(bayrakOlcek.x * d, bayrakOlcek.y, bayrakOlcek.z);
    }

    void OnTriggerEnter(Collider c)
    {
        var oyuncu = c.attachedRigidbody ? c.attachedRigidbody.GetComponent<OyuncuKontrol>() : null;
        if (oyuncu && OyunYoneticisi.Ornek) OyunYoneticisi.Ornek.KontrolNoktasiAl(this);
    }

    public void Aktiflestir()
    {
        aktif = true;
        Boya(aktifRenk);
    }

    void Boya(Color c)
    {
        if (!bayrak) return;
        var b = new MaterialPropertyBlock();
        bayrak.GetPropertyBlock(b);
        b.SetColor("_BaseColor", c);
        b.SetColor("_EmissionColor", c * 0.6f);
        bayrak.SetPropertyBlock(b);
    }
}
