using System;
using UnityEngine;

/// <summary>
/// Oyuncu ayarları. PlayerPrefs'e kaydedilir, oyun kapanıp açılınca hatırlanır.
/// Bir ayar değişince "Degisti" olayı tetiklenir; kamera ve ses buna göre kendini günceller.
/// (Süre kayıtları ayrı: ISureKaydi / PlayerPrefsSureKaydi.)
/// </summary>
public static class Ayarlar
{
    public static event Action Degisti;

    /// <summary>Play modu her başladığında eski aboneleri temizler.</summary>
    public static void Sifirla() => Degisti = null;

    public static float FareHassasiyeti { get => Al("hassasiyet", 0.12f); set => Yaz("hassasiyet", value); }
    public static bool TersY { get => Al("tersY", 0f) > 0.5f; set => Yaz("tersY", value ? 1f : 0f); }
    public static float GorusAcisi { get => Al("fov", 65f); set => Yaz("fov", value); }
    public static float MuzikSesi { get => Al("muzik", 0.6f); set => Yaz("muzik", value); }
    public static float EfektSesi { get => Al("efekt", 0.8f); set => Yaz("efekt", value); }
    /// <summary>Zor mod: kontrol noktası yok, düşen düştüğü yerden devam eder (proje önerisindeki "yüksek riskli tırmanış").</summary>
    public static bool ZorMod { get => Al("zor", 0f) > 0.5f; set => Yaz("zor", value ? 1f : 0f); }

    public static string SureYazi(float s) => s < 0f ? "--:--" : $"{(int)(s / 60f):00}:{s % 60f:00.0}";

    static float Al(string k, float v) => PlayerPrefs.GetFloat(k, v);

    static void Yaz(string k, float v)
    {
        PlayerPrefs.SetFloat(k, v);
        PlayerPrefs.Save();
        Degisti?.Invoke();
    }
}
