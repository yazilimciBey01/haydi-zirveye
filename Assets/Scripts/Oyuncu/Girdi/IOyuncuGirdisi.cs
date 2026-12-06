using UnityEngine;

/// <summary>
/// Oyuncuyu kim yönetiyorsa (klavye, gamepad, test botu...) bu sözleşmeye uyar.
/// SOLID — Bağımlılığın Tersine Çevrilmesi (D): OyuncuKontrol somut bir girdi aygıtına değil bu arayüze bağlıdır.
/// SOLID — Açık/Kapalı (O): yeni bir girdi kaynağı eklemek için OyuncuKontrol'e dokunmak gerekmez.
/// </summary>
public interface IOyuncuGirdisi
{
    /// <summary>Her karede bir kez çağrılır; girdiyi okur.</summary>
    void Oku(Transform kamera);

    /// <summary>Dünya ekseninde, uzunluğu en fazla 1 olan hareket yönü.</summary>
    Vector3 HareketYonu { get; }
    /// <summary>Zıplama tuşuna bu karede basıldı mı?</summary>
    bool ZiplaBasildi { get; }
    bool ZiplaTutuluyor { get; }
    bool KosuTutuluyor { get; }
}
