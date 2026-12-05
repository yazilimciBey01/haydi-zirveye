/// <summary>
/// Oyun yöneticisinin arayüzden beklediği her şey. Yönetici UI Toolkit'i, buton adlarını ya da
/// ekran düzenini bilmez; yalnız bu sözleşmeyi bilir (SOLID — D). Başka bir arayüz (ör. uGUI) yazılsa
/// yöneticiye dokunmadan takılabilir (SOLID — O).
/// </summary>
public interface IOyunArayuzu
{
    void OyunGoster();
    void DuraklatGoster();
    void BitisGoster(OyunSonucu sonuc);
    void Bildirim(string mesaj);
}

/// <summary>Bir denemenin sonucu (bitiş ekranı için).</summary>
public readonly struct OyunSonucu
{
    public readonly float Sure;
    public readonly int Dusus;
    public readonly bool YeniRekor;
    public readonly float RekorSure;
    public readonly bool ZorMod;

    public OyunSonucu(float sure, int dusus, bool yeniRekor, float rekorSure, bool zorMod)
    {
        Sure = sure;
        Dusus = dusus;
        YeniRekor = yeniRekor;
        RekorSure = rekorSure;
        ZorMod = zorMod;
    }
}
