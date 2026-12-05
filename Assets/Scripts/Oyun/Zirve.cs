using UnityEngine;

/// <summary>
/// Parkurun sonundaki ödül. Oyuncu dokununca oyun biter. Kendi etrafında döner.
/// </summary>
public class Zirve : MonoBehaviour
{
    public static Zirve Ornek { get; private set; }
    public float donmeHizi = 60f;

    void Awake() => Ornek = this;

    void Update() => transform.Rotate(0f, donmeHizi * Time.deltaTime, 0f, Space.World);

    void OnTriggerEnter(Collider c)
    {
        var oyuncu = c.attachedRigidbody ? c.attachedRigidbody.GetComponent<OyuncuKontrol>() : null;
        if (oyuncu && OyunYoneticisi.Ornek) OyunYoneticisi.Ornek.Bitir();
    }
}
