using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// İki modlu kamera:
///  - Menu  : parkurun etrafında yavaşça dönen sinematik tur.
///  - Takip : fareyle oyuncunun etrafında dönen üçüncü şahıs kamera. Arada engel varsa yaklaşır.
/// Menüden oyuna geçerken iki görüntü arasında yumuşak geçiş yapılır.
/// </summary>
[RequireComponent(typeof(Camera))]
public class KameraTakip : MonoBehaviour
{
    public enum Mod { Menu, Takip }

    public Transform hedef;
    public Mod mod = Mod.Takip;

    [Header("Takip")]
    public float yukseklik = 1.5f;
    public float mesafe = 7f;
    public float minMesafe = 2.5f;
    public float maxMesafe = 14f;
    public float kolHassasiyeti = 180f;
    public float minEgim = -35f;
    public float maxEgim = 75f;
    [Tooltip("Koşarken görüş açısına eklenen derece.")]
    public float kosuFovEki = 8f;

    [Header("Menü turu")]
    public Vector3 menuMerkez;
    public float menuYaricap = 110f;
    public float menuYukseklik = 45f;
    public float menuBakisYuksekligi = 35f;
    public float menuDonusHizi = 4f;
    public float gecisSuresi = 1.8f;

    Camera kam;
    OyuncuKontrol oyuncu;
    float yaw, pitch = 15f, anlikMesafe, gecis;

    void Awake() => kam = GetComponent<Camera>();

    void Start()
    {
        if (hedef)
        {
            yaw = hedef.eulerAngles.y;
            oyuncu = hedef.GetComponent<OyuncuKontrol>();
        }
        anlikMesafe = mesafe;
        gecis = mod == Mod.Menu ? 0f : 1f;
    }

    /// <summary>Kamerayı oyuncunun arkasına hizalar (oyun başlarken).</summary>
    public void ArkayaGec()
    {
        if (!hedef) return;
        yaw = hedef.eulerAngles.y;
        pitch = 15f;
    }

    void LateUpdate()
    {
        if (!hedef) return;
        float dt = Time.unscaledDeltaTime;

        // --- Takip pozu ---
        bool oyunda = mod == Mod.Takip && Cursor.lockState == CursorLockMode.Locked && Time.timeScale > 0f;
        var fare = Mouse.current;
        if (oyunda && fare != null)
        {
            Vector2 d = fare.delta.ReadValue();
            if (d.sqrMagnitude > 600f * 600f) d = Vector2.zero; // imleç kilitlenirken gelen ani sıçramayı yok say
            float h = Ayarlar.FareHassasiyeti;
            yaw += d.x * h;
            pitch += (Ayarlar.TersY ? d.y : -d.y) * h;
            float tekerlek = fare.scroll.ReadValue().y;
            if (Mathf.Abs(tekerlek) > 0.01f) mesafe = Mathf.Clamp(mesafe - Mathf.Sign(tekerlek), minMesafe, maxMesafe);
        }
        var gp = Gamepad.current;
        if (mod == Mod.Takip && Time.timeScale > 0f && gp != null)
        {
            Vector2 s = gp.rightStick.ReadValue();
            yaw += s.x * kolHassasiyeti * dt;
            pitch -= s.y * kolHassasiyeti * dt * (Ayarlar.TersY ? -1f : 1f);
        }
        if (!float.IsFinite(yaw)) yaw = 0f;
        if (!float.IsFinite(pitch)) pitch = 15f;
        yaw = Mathf.Repeat(yaw, 360f);
        pitch = Mathf.Clamp(pitch, minEgim, maxEgim);

        Quaternion takipRot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 odak = hedef.position + Vector3.up * yukseklik;
        Vector3 geri = takipRot * Vector3.back;
        float istenen = mesafe;
        if (Physics.SphereCast(odak, 0.45f, geri, out RaycastHit hit, mesafe,
                ~(1 << OyuncuKontrol.OyuncuKatmani), QueryTriggerInteraction.Ignore))
        {
            istenen = Mathf.Max(hit.distance, 0.5f);
        }
        anlikMesafe = istenen < anlikMesafe ? istenen : Mathf.Lerp(anlikMesafe, istenen, 5f * dt);
        Vector3 takipPoz = odak + geri * anlikMesafe;

        // --- Menü pozu ---
        float aci = Time.unscaledTime * menuDonusHizi * Mathf.Deg2Rad;
        Vector3 menuPoz = menuMerkez + new Vector3(Mathf.Cos(aci), 0f, Mathf.Sin(aci)) * menuYaricap + Vector3.up * menuYukseklik;
        Quaternion menuRot = Quaternion.LookRotation(menuMerkez + Vector3.up * menuBakisYuksekligi - menuPoz);

        // --- Geçiş ---
        gecis = mod == Mod.Menu ? 0f : Mathf.MoveTowards(gecis, 1f, dt / gecisSuresi);
        float g = Mathf.SmoothStep(0f, 1f, gecis);
        transform.SetPositionAndRotation(Vector3.Lerp(menuPoz, takipPoz, g), Quaternion.Slerp(menuRot, takipRot, g));

        // --- Görüş açısı (koşunca genişler) ---
        float hedefFov = Ayarlar.GorusAcisi + (oyuncu && oyuncu.Kosuyor && mod == Mod.Takip ? kosuFovEki : 0f);
        kam.fieldOfView = Mathf.Lerp(kam.fieldOfView, hedefFov, 6f * dt);
    }
}
