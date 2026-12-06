using System.Collections;
using UnityEngine;

/// <summary>
/// Trambolin (yatak, yastık, kanepe, limon, ördek...): üstüne inen oyuncuyu yukarı fırlatır.
/// Fırlatmayı oyuncu scripti yapar (yere indiği anda altındaki yüzeye bakar); burada yalnız
/// güç ayarı ve küçük bir yaylanma animasyonu var.
/// İniş anında Boşluk basılıysa oyuncu %20 daha yükseğe çıkar.
/// </summary>
public class ZiplatmaPlatformu : MonoBehaviour, IZiplatici
{
    [Tooltip("Fırlatma hızı (m/s). Yükseklik ≈ hız² / 56 → 20 m/s ≈ 7 m, 24 m/s ≈ 10 m.")]
    public float guc = 22f;

    public float Guc => guc;

    Vector3 normalOlcek;
    bool animasyonda;

    void Awake() => normalOlcek = transform.localScale;

    public void Esnet()
    {
        if (!animasyonda && isActiveAndEnabled) StartCoroutine(EsneRutin());
    }

    IEnumerator EsneRutin()
    {
        animasyonda = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            float e = 1f - 0.12f * Mathf.Sin(t * Mathf.PI);
            transform.localScale = new Vector3(normalOlcek.x, normalOlcek.y * e, normalOlcek.z);
            yield return null;
        }
        transform.localScale = normalOlcek;
        animasyonda = false;
    }
}
