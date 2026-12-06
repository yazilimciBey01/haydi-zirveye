using UnityEngine;

/// <summary>
/// Kendi ekseni etrafında sürekli dönen platform (disk ya da pervane kolu).
/// Üzerindeki oyuncu dönüşle birlikte taşınır.
/// </summary>
public class DonenPlatform : HareketliYuzey
{
    public Vector3 eksen = Vector3.up;
    [Tooltip("Derece/sn. Eksi değer ters yöne döndürür.")]
    public float hiz = 40f;

    protected override void Hesapla(float t, out Vector3 poz, out Quaternion rot)
    {
        poz = baslangicPoz;
        rot = Quaternion.AngleAxis(hiz * t, eksen) * baslangicRot;
    }
}
