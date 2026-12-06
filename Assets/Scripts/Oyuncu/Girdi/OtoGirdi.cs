using UnityEngine;

/// <summary>
/// Kod tarafından doldurulan girdi (otomatik test botu kullanır). Klavyeyle aynı sözleşmeye uyduğu için
/// OyuncuKontrol hiçbir değişiklik yapılmadan botla da oynanabilir (SOLID — Liskov yerine geçme).
/// </summary>
public class OtoGirdi : IOyuncuGirdisi
{
    /// <summary>İstenen hareket yönü (dünya ekseni).</summary>
    public Vector3 yon;
    /// <summary>true yapılınca bir sonraki karede bir kez "zıpla" basılır.</summary>
    public bool ziplaBas;
    public bool ziplaTut;
    public bool kos;

    public Vector3 HareketYonu { get; private set; }
    public bool ZiplaBasildi { get; private set; }
    public bool ZiplaTutuluyor => ziplaTut;
    public bool KosuTutuluyor => kos;

    public void Oku(Transform kamera)
    {
        Vector3 y = yon;
        y.y = 0f;
        HareketYonu = Vector3.ClampMagnitude(y, 1f);
        ZiplaBasildi = ziplaBas;
        ziplaBas = false;
    }
}
