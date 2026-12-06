using UnityEngine;

/// <summary>
/// İçindeki oyuncuyu yana iten rüzgâr bölgesi (BoxCollider, isTrigger açık olmalı).
/// Rüzgâr kendi yerel X ekseni boyunca eser; "guc" eksi verilirse ters yöne.
/// Şiddet dalga dalga artıp azalır; beyaz çizgiler rüzgârı görünür kılar.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class RuzgarAlani : MonoBehaviour
{
    [Tooltip("Rüzgâr hızı (m/s). Oyuncunun koşma hızı 7.")]
    public float guc = 5f;
    [Tooltip("Bir esinti dalgasının süresi (sn).")]
    public float ritim = 3f;
    public int cizgiSayisi = 40;
    [Tooltip("Rüzgâr çizgilerinin malzemesi (kurucu atar). Kodla shader aramak derlemelerde (WebGL) boş dönebilir.")]
    public Material cizgiMalzemesi;

    Transform[] cizgiler;
    Vector3[] yerelKonum;
    Transform cizgiKok;

    public float AnlikGuc => guc * (0.55f + 0.45f * Mathf.Sin(Time.time * 2f * Mathf.PI / ritim));
    Vector3 Yon => transform.right;

    void Start()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        var r = GetComponent<Renderer>();
        if (r) r.enabled = false;

        cizgiKok = new GameObject(name + " Cizgileri").transform;
        var malzeme = cizgiMalzemesi;
        if (!malzeme)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (!sh) return; // çizgiler olmadan da rüzgâr çalışır
            malzeme = new Material(sh) { color = Color.white };
        }
        cizgiler = new Transform[cizgiSayisi];
        yerelKonum = new Vector3[cizgiSayisi];
        for (int i = 0; i < cizgiSayisi; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(c.GetComponent<Collider>());
            c.GetComponent<Renderer>().sharedMaterial = malzeme;
            c.transform.SetParent(cizgiKok, false);
            c.transform.localScale = new Vector3(0.03f, 0.03f, 1.2f);
            cizgiler[i] = c.transform;
            yerelKonum[i] = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f));
        }
    }

    void Update()
    {
        if (cizgiler == null) return;
        float adim = AnlikGuc * 2f * Time.deltaTime / Mathf.Max(0.01f, transform.lossyScale.x);
        Quaternion bakis = Quaternion.LookRotation(Yon * Mathf.Sign(guc));
        for (int i = 0; i < cizgiler.Length; i++)
        {
            Vector3 p = yerelKonum[i];
            p.x = Mathf.Repeat(p.x + adim + 0.5f, 1f) - 0.5f;
            yerelKonum[i] = p;
            cizgiler[i].SetPositionAndRotation(transform.TransformPoint(p), bakis);
        }
    }

    void OnTriggerStay(Collider c)
    {
        var oyuncu = c.attachedRigidbody ? c.attachedRigidbody.GetComponent<OyuncuKontrol>() : null;
        if (oyuncu) oyuncu.RuzgarEkle(Yon * AnlikGuc);
    }

    void OnDestroy()
    {
        if (cizgiKok) Destroy(cizgiKok.gameObject);
    }
}
