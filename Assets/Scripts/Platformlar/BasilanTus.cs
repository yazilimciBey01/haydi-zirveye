using UnityEngine;

/// <summary>
/// Klavye tuşu: üstüne basınca aşağı çöker, inince yavaşça geri kalkar.
/// </summary>
public class BasilanTus : MonoBehaviour
{
    public float derinlik = 0.35f;
    public float hiz = 2.5f;

    Rigidbody rb;
    Vector3 p0;
    float basiliSayac, cokme;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!rb) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        p0 = transform.position;
    }

    void OnCollisionStay(Collision c)
    {
        if (c.rigidbody && c.rigidbody.GetComponent<OyuncuKontrol>()) basiliSayac = 0.15f;
    }

    void FixedUpdate()
    {
        basiliSayac -= Time.fixedDeltaTime;
        float hedef = basiliSayac > 0f ? derinlik : 0f;
        float yeni = Mathf.MoveTowards(cokme, hedef, hiz * Time.fixedDeltaTime);
        if (!Mathf.Approximately(yeni, cokme))
        {
            cokme = yeni;
            rb.MovePosition(p0 + Vector3.down * cokme);
        }
    }
}
