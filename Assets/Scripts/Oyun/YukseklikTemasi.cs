using UnityEngine;

/// <summary>
/// Yükseldikçe değişen görsel tema: sis, güneş ışığı ve gökyüzü rengi alttan üste doğru
/// gündüzden gün batımına kayar (proje önerisi: "yükseklik arttıkça görsel temanın değiştiği" harita).
/// SOLID — Tek Sorumluluk (S): yalnız görsel temayla ilgilenir; oyun akışını bilmez.
/// </summary>
public class YukseklikTemasi : MonoBehaviour
{
    public Transform oyuncu;
    [Tooltip("Tema bu yükseklikte tamamen 'üst' renklere ulaşır (zirve).")]
    public float zirveY = 80f;

    public Color sisAlt = new Color(0.68f, 0.78f, 0.92f);
    public Color sisUst = new Color(0.98f, 0.72f, 0.55f);
    public Color gunesAlt = new Color(1f, 0.96f, 0.88f);
    public Color gunesUst = new Color(1f, 0.72f, 0.45f);
    public Color gokAlt = new Color(0.42f, 0.58f, 0.92f);
    public Color gokUst = new Color(0.85f, 0.55f, 0.6f);

    Material gokyuzu;
    Light gunes;

    void Start()
    {
        if (Zirve.Ornek) zirveY = Mathf.Max(1f, Zirve.Ornek.transform.position.y);
        // Asıl malzeme dosyası bozulmasın diye gökyüzünün kopyası değiştirilir.
        if (RenderSettings.skybox)
        {
            gokyuzu = new Material(RenderSettings.skybox);
            RenderSettings.skybox = gokyuzu;
        }
        gunes = RenderSettings.sun;
        Uygula(0f);
        DynamicGI.UpdateEnvironment();
    }

    void Update()
    {
        if (oyuncu) Uygula(Mathf.Clamp01(oyuncu.position.y / zirveY));
    }

    void Uygula(float t)
    {
        RenderSettings.fogColor = Color.Lerp(sisAlt, sisUst, t);
        if (gunes) gunes.color = Color.Lerp(gunesAlt, gunesUst, t);
        if (gokyuzu && gokyuzu.HasProperty("_SkyTint")) gokyuzu.SetColor("_SkyTint", Color.Lerp(gokAlt, gokUst, t));
    }
}
