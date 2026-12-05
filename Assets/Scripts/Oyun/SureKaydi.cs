using UnityEngine;

/// <summary>ISureKaydi'nin PlayerPrefs ile çalışan uygulaması (WebGL'de tarayıcıda saklanır).</summary>
public class PlayerPrefsSureKaydi : ISureKaydi
{
    /// <summary>Oyunun kullandığı kayıt. Testlerde başka bir uygulama takılabilir.</summary>
    public static ISureKaydi Varsayilan { get; set; } = new PlayerPrefsSureKaydi();

    public float RekorSure(bool zor) => PlayerPrefs.GetFloat(zor ? "rekorZor" : "rekorNormal", -1f);
    public float SonSure => PlayerPrefs.GetFloat("sonSure", -1f);
    public bool SonTamamlandi => PlayerPrefs.GetInt("sonTamam", 0) == 1;
    public bool SonZor => PlayerPrefs.GetInt("sonZor", 0) == 1;

    public bool DenemeKaydet(float sure, bool tamamlandi, bool zor)
    {
        PlayerPrefs.SetFloat("sonSure", sure);
        PlayerPrefs.SetInt("sonTamam", tamamlandi ? 1 : 0);
        PlayerPrefs.SetInt("sonZor", zor ? 1 : 0);
        bool rekor = false;
        float eski = RekorSure(zor);
        if (tamamlandi && (eski < 0f || sure < eski))
        {
            PlayerPrefs.SetFloat(zor ? "rekorZor" : "rekorNormal", sure);
            rekor = true;
        }
        PlayerPrefs.Save();
        return rekor;
    }
}
