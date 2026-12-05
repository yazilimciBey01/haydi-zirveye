using UnityEngine;

/// <summary>
/// Yürüyen bant: üzerindeki oyuncuyu sabit bir yöne sürükler.
/// Platformun kendisi hareket etmez; görsel şeritler kayarak yönü gösterir.
/// </summary>
public class YuruyenBant : Yuzey
{
    [Tooltip("Bandın kendi eksenlerine göre akış yönü (ör. (0,0,-1) = geriye, (1,0,0) = sağa).")]
    public Vector3 yerelYon = Vector3.back;
    public float hiz = 3f;
    public Color seritRengi = new Color(0.15f, 0.15f, 0.15f);

    Transform[] seritler;
    Transform seritKok;
    float uzunluk, aralik = 1.5f;
    bool zEkseni;

    public override Vector3 NoktaHizi(Vector3 nokta) => transform.TransformDirection(yerelYon.normalized) * hiz;

    void Start()
    {
        // Şeritleri ölçeklenmemiş ayrı bir nesneye koyuyoruz ki bandın ölçeği onları bozmasın.
        Vector3 boy = transform.localScale;
        zEkseni = Mathf.Abs(yerelYon.z) >= Mathf.Abs(yerelYon.x);
        uzunluk = zEkseni ? boy.z : boy.x;
        float genislik = zEkseni ? boy.x : boy.z;

        seritKok = new GameObject(name + " Seritleri").transform;
        seritKok.SetPositionAndRotation(transform.position, transform.rotation);

        var rend = GetComponent<Renderer>();
        var malzeme = new Material(rend.sharedMaterial) { color = seritRengi };

        int adet = Mathf.Max(1, Mathf.FloorToInt(uzunluk / aralik));
        aralik = uzunluk / adet;
        seritler = new Transform[adet];
        for (int i = 0; i < adet; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(s.GetComponent<Collider>());
            s.GetComponent<Renderer>().sharedMaterial = malzeme;
            s.transform.SetParent(seritKok, false);
            s.transform.localScale = zEkseni
                ? new Vector3(genislik * 0.9f, 0.04f, 0.3f)
                : new Vector3(0.3f, 0.04f, genislik * 0.9f);
            seritler[i] = s.transform;
        }
    }

    void Update()
    {
        if (seritler == null) return;
        float isaret = zEkseni ? Mathf.Sign(yerelYon.z) : Mathf.Sign(yerelYon.x);
        float kayma = Time.time * hiz * isaret;
        float ustY = transform.localScale.y * 0.5f + 0.02f;
        for (int i = 0; i < seritler.Length; i++)
        {
            float d = Mathf.Repeat(i * aralik + kayma, uzunluk) - uzunluk * 0.5f;
            seritler[i].localPosition = zEkseni ? new Vector3(0f, ustY, d) : new Vector3(d, ustY, 0f);
        }
    }

    void OnDestroy()
    {
        if (seritKok) Destroy(seritKok.gameObject);
    }
}
