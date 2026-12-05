/// <summary>
/// Süre kayıtları (proje önerisindeki "Skor ve Süre Takip Sistemi"):
/// Rekor Süre (Best Time) ve Son Oynanan Süre (Last Time).
/// Kaydın nereye yapıldığı (PlayerPrefs, dosya, sunucu...) bu sözleşmenin arkasında gizlidir (SOLID — D).
/// </summary>
public interface ISureKaydi
{
    /// <summary>Zorluğa göre rekor süre; hiç bitirilmediyse -1.</summary>
    float RekorSure(bool zor);
    /// <summary>Son denemenin süresi; hiç oynanmadıysa -1.</summary>
    float SonSure { get; }
    bool SonTamamlandi { get; }
    bool SonZor { get; }

    /// <summary>Bir deneme bittiğinde (zirve ya da yarıda bırakma) çağrılır. Yeni rekorsa true döner.</summary>
    bool DenemeKaydet(float sure, bool tamamlandi, bool zor);
}
