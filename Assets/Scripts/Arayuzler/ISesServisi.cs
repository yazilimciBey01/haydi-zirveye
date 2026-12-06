/// <summary>
/// Oyundaki ses hizmeti. Arayüz ve diğer sistemler sesi bu sözleşme üzerinden ister;
/// somut SesYoneticisi'nin nasıl çaldığını bilmezler (SOLID — I ve D).
/// </summary>
public interface ISesServisi
{
    void MenuMuzigi();
    void OyunMuzigi();
    void Tik();
    void KontrolNoktasi();
    void Dusus();
    void Bitis();
}
