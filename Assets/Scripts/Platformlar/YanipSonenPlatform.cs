using UnityEngine;

/// <summary>
/// Belli aralıklarla kaybolup yeniden beliren platform (televizyon...). Kaybolmadan hemen önce
/// yanıp sönerek uyarır. "faz" ile komşu platformların sırası ayarlanır.
/// Yeniden belirirken oyuncu tam o alandaysa, oyuncu çıkana kadar katılaşmaz
/// (yoksa oyuncu nesnenin içinde kalıyordu).
/// </summary>
public class YanipSonenPlatform : MonoBehaviour
{
    public float acikSure = 2.2f;
    public float kapaliSure = 1.2f;
    [Range(0f, 1f)] public float faz;
    public float uyariSuresi = 0.6f;

    Collider[] collar;
    Renderer[] rendler;
    bool katiMi = true;

    void Awake()
    {
        collar = GetComponentsInChildren<Collider>();
        rendler = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        float periyot = acikSure + kapaliSure;
        float t = Mathf.Repeat(Time.time + faz * periyot, periyot);
        bool acik = t < acikSure;
        bool uyari = acik && t > acikSure - uyariSuresi;
        bool gorunur = acik && !(uyari && Mathf.Repeat(t * 10f, 1f) < 0.5f);

        bool kati = acik && (katiMi || !OyuncuIcinde());
        if (kati != katiMi)
        {
            foreach (var c in collar) c.enabled = kati;
            katiMi = kati;
        }
        foreach (var r in rendler) r.enabled = gorunur;
    }

    /// <summary>Oyuncu (Ignore Raycast katmanı) bu platformun herhangi bir parçasının alanında mı?</summary>
    bool OyuncuIcinde()
    {
        foreach (var c in collar)
        {
            Bounds b = c.bounds;
            if (b.size == Vector3.zero) b = rendler.Length > 0 ? rendler[0].bounds : b; // kapalı collider'ın sınırı boş olabilir
            if (Physics.CheckBox(b.center, b.extents, Quaternion.identity, 1 << OyuncuKontrol.OyuncuKatmani,
                    QueryTriggerInteraction.Ignore))
                return true;
        }
        return false;
    }
}
