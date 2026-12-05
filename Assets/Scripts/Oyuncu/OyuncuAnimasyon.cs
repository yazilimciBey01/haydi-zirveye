using System.Collections;
using UnityEngine;

/// <summary>
/// Oyuncu hareketini karakter animasyonuna aktarır.
/// Animator parametreleri: Hiz (yatay m/s), Yerde (bool), HavaZamani (0..1, zıplama animasyonunun karesi).
/// Oyun başında karakterin GERÇEK (animasyonlu) boyunu ölçer; hedef boya ölçekler ve ayaklarını
/// kapsülün tabanına oturtur (model dosyasının birim/ölçek tuhaflıklarından etkilenmemek için).
/// </summary>
[RequireComponent(typeof(OyuncuKontrol))]
public class OyuncuAnimasyon : MonoBehaviour
{
    public Animator animator;
    [Tooltip("Karakter modelini taşıyan kap (ölçek ve konum buna uygulanır).")]
    public Transform kap;
    public float hedefBoy = 1.85f;
    [Tooltip("Kısa havada kalmalarda (basamak, tümsek) zıplama animasyonu oynamasın.")]
    public float havaGecikmesi = 0.12f;

    OyuncuKontrol oyuncu;
    static readonly int HizP = Animator.StringToHash("Hiz");
    static readonly int YerdeP = Animator.StringToHash("Yerde");
    static readonly int HavaP = Animator.StringToHash("HavaZamani");

    void Awake() => oyuncu = GetComponent<OyuncuKontrol>();

    IEnumerator Start()
    {
        if (!animator || !kap) yield break;
        var smr = animator.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!smr) yield break;
        smr.updateWhenOffscreen = true;
        var kapsul = GetComponent<CapsuleCollider>();

        // İki tur: önce boyu düzelt, sonra ayakları yere hizala.
        for (int tur = 0; tur < 2; tur++)
        {
            animator.Update(0f);
            yield return null;
            Bounds b = smr.bounds;
            if (b.size.y < 1e-5f || !float.IsFinite(b.size.y)) yield break;
            if (tur == 0)
            {
                kap.localScale *= hedefBoy / b.size.y;
                continue;
            }
            Vector3 taban = transform.TransformPoint(kapsul.center) + Vector3.down * (kapsul.height * 0.5f);
            kap.position += new Vector3(transform.position.x - b.center.x, taban.y - b.min.y, transform.position.z - b.center.z);
        }
    }

    void Update()
    {
        if (!animator) return;
        Vector3 v = oyuncu.Hiz - oyuncu.YuzeyHizi; // platformun hızı değil, oyuncunun kendi yürüyüşü
        float yatay = new Vector2(v.x, v.z).magnitude;
        bool yerde = oyuncu.Yerde || oyuncu.HavadaSure < havaGecikmesi;

        animator.SetFloat(HizP, yatay, 0.08f, Time.deltaTime);
        animator.SetBool(YerdeP, yerde);
        // Yükselirken zıplamanın başı, tepede ortası, düşerken sonu oynar.
        animator.SetFloat(HavaP, Mathf.Lerp(0.25f, 0.7f, Mathf.InverseLerp(10f, -12f, oyuncu.Hiz.y)));
    }
}
