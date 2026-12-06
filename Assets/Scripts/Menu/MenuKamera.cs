using UnityEngine;

/// <summary>Ana menü sahnesinde, sahnenin ortası etrafında yavaşça dönen kamera.</summary>
public class MenuKamera : MonoBehaviour
{
    public Vector3 merkez;
    public float yaricap = 45f;
    public float yukseklik = 14f;
    public float bakisYuksekligi = 8f;
    public float donusHizi = 5f; // derece/sn

    void LateUpdate()
    {
        float a = (Time.unscaledTime * donusHizi + 200f) * Mathf.Deg2Rad;
        Vector3 p = merkez + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * yaricap + Vector3.up * yukseklik;
        transform.SetPositionAndRotation(p, Quaternion.LookRotation(merkez + Vector3.up * bakisYuksekligi - p));
    }
}
