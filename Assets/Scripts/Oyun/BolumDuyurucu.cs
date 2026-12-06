using System;
using UnityEngine;

/// <summary>
/// Oyuncu yeni bir bölümün ilk platformuna bastığında "3. BÖLÜM — MUTFAK" gibi duyuru olayı yayınlar.
/// SOLID — Tek Sorumluluk (S): bölümü tespit eder; duyuruyu kimin nasıl göstereceğini bilmez (olay ile bildirir).
/// </summary>
public class BolumDuyurucu : MonoBehaviour
{
    public OyuncuKontrol oyuncu;
    public ParkurVerisi parkur;

    /// <summary>(bölüm sırası 0'dan, bölüm adı)</summary>
    public event Action<int, string> BolumeGirildi;

    int duyurulan = -1;

    void Update()
    {
        if (!parkur || parkur.bolumAdlari == null || !oyuncu || !oyuncu.Yerde || !oyuncu.ZeminCollider) return;
        var zemin = oyuncu.ZeminCollider.transform;
        for (int b = parkur.bolumAdlari.Length - 1; b > duyurulan; b--)
        {
            var ilk = parkur.adimlar[parkur.bolumIlkAdim[b]];
            if (!ilk || (zemin != ilk && !zemin.IsChildOf(ilk))) continue;
            duyurulan = b;
            if (b > 0) BolumeGirildi?.Invoke(b, parkur.bolumAdlari[b]);
            break;
        }
    }
}
