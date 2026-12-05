using System.Collections;
using UnityEngine;

/// <summary>
/// Üstüne basılınca titreyip kızaran, kısa süre sonra aşağı düşen platform (karton kutu, kruvasan...).
/// Birkaç saniye sonra eski yerine geri gelir.
/// Not: düşerken fizik motoru çalıştığı için kök nesnede basit bir BoxCollider olmalı.
/// </summary>
public class CokenPlatform : MonoBehaviour
{
    [Tooltip("Basıldıktan kaç saniye sonra düşer.")]
    public float gecikme = 1.2f;
    public float geriGelme = 3.5f;
    public Color uyariRengi = new Color(1f, 0.35f, 0.3f);

    Rigidbody rb;
    Renderer[] rendler;
    MaterialPropertyBlock blok;
    Vector3 p0;
    Quaternion r0;
    bool calisiyor;

    /// <summary>Şu an titriyor / düşüyor / geri gelmeyi bekliyor mu?</summary>
    public bool Calisiyor => calisiyor;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!rb) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.mass = 5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rendler = GetComponentsInChildren<Renderer>();
        blok = new MaterialPropertyBlock();
        p0 = transform.position;
        r0 = transform.rotation;
    }

    void OnCollisionEnter(Collision c)
    {
        if (calisiyor) return;
        var oyuncu = c.rigidbody ? c.rigidbody.GetComponent<OyuncuKontrol>() : null;
        if (oyuncu && c.GetContact(0).point.y < oyuncu.transform.position.y - 0.6f) StartCoroutine(Cok()); // oyuncu üstte
    }

    IEnumerator Cok()
    {
        calisiyor = true;

        // Titreme + kızarma
        for (float t = 0f; t < gecikme; t += Time.fixedDeltaTime)
        {
            rb.MovePosition(p0 + Random.insideUnitSphere * 0.06f);
            Boya(Color.Lerp(Color.white, uyariRengi, t / gecikme));
            yield return new WaitForFixedUpdate();
        }

        // Düş
        rb.isKinematic = false;
        rb.useGravity = true;
        yield return new WaitForSeconds(geriGelme);

        // Yerine dön
        rb.isKinematic = true;
        rb.useGravity = false;
        transform.SetPositionAndRotation(p0, r0);
        rb.position = p0;
        rb.rotation = r0;
        Boya(Color.white);
        calisiyor = false;
    }

    // Malzemenin rengiyle çarpılır (beyaz = orijinal görünüm).
    void Boya(Color c)
    {
        foreach (var r in rendler)
        {
            r.GetPropertyBlock(blok);
            blok.SetColor("_BaseColor", c);
            r.SetPropertyBlock(blok);
        }
    }
}
