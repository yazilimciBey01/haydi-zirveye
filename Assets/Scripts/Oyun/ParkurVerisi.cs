using UnityEngine;

/// <summary>
/// Parkurun adım listesi (kurucu doldurur). Her adım: platformun kendisi ve üzerindeki basılacak nokta
/// (platformun kendi ekseninde; böylece hareket eden platformlarda da doğru yeri verir).
/// Test botu ve hata ayıklama için kullanılır.
/// </summary>
public class ParkurVerisi : MonoBehaviour
{
    public Transform[] adimlar;
    public Vector3[] yerelNoktalar;
    public Vector3[] dunyaNoktalari;
    [Tooltip("Bölüm adları ve her bölümün ilk adımının sırası (bölüm duyurusu için).")]
    public string[] bolumAdlari;
    public int[] bolumIlkAdim;

    public int Sayi => adimlar == null ? 0 : adimlar.Length;

    public Vector3 Nokta(int i) => adimlar[i] ? adimlar[i].TransformPoint(yerelNoktalar[i]) : dunyaNoktalari[i];

    void OnDrawGizmosSelected()
    {
        if (adimlar == null) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i + 1 < Sayi; i++) Gizmos.DrawLine(Nokta(i), Nokta(i + 1));
    }
}
