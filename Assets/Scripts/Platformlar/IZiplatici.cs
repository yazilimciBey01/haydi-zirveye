/// <summary>
/// Oyuncuyu üstüne indiğinde yukarı fırlatan her şey (yatak, yastık, limon, kanepe...).
/// SOLID — Arayüz Ayrımı (I): oyuncu yalnız ihtiyacı olanı (güç ve tepki) bilir, platformun geri kalanını bilmez.
/// </summary>
public interface IZiplatici
{
    /// <summary>Fırlatma hızı (m/s).</summary>
    float Guc { get; }
    /// <summary>Fırlatma anında görsel/işitsel tepki (yaylanma).</summary>
    void Esnet();
}
