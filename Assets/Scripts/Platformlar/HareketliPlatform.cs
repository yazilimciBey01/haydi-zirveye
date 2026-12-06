using UnityEngine;

/// <summary>
/// İki nokta arasında gidip gelen platform. "hareket" yukarı verilirse asansör olur.
/// Platform, başlangıç konumu etrafında -hareket ile +hareket arasında yumuşakça salınır.
/// </summary>
public class HareketliPlatform : HareketliYuzey
{
    [Tooltip("Merkezden en uç noktaya kayma miktarı (dünya ekseninde).")]
    public Vector3 hareket = new Vector3(3f, 0f, 0f);
    [Tooltip("Bir tam gidiş-dönüş süresi (sn).")]
    public float periyot = 4f;
    [Range(0f, 1f)] public float faz;

    protected override void Hesapla(float t, out Vector3 poz, out Quaternion rot)
    {
        float s = Mathf.Sin((t / periyot + faz) * 2f * Mathf.PI);
        poz = baslangicPoz + hareket * s;
        rot = baslangicRot;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 m = Application.isPlaying ? baslangicPoz : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(m - hareket, m + hareket);
    }
}
