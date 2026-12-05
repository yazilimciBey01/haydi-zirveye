using UnityEngine;

/// <summary>Ana menüdeki dev eşyalar: havada hafifçe aşağı yukarı salınır ve döner.</summary>
public class Suzulme : MonoBehaviour
{
    public float genlik = 0.6f;
    public float periyot = 4f;
    public float donusHizi = 8f;
    public float faz;

    Vector3 p0;

    void Start() => p0 = transform.position;

    void Update()
    {
        float t = Time.time / periyot + faz;
        transform.position = p0 + Vector3.up * (Mathf.Sin(t * 2f * Mathf.PI) * genlik);
        transform.Rotate(0f, donusHizi * Time.deltaTime, 0f, Space.World);
    }
}
