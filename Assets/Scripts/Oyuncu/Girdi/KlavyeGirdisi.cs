using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Klavye (WASD / ok tuşları, Boşluk, Shift) ve gamepad girdisi. Hareket kameraya göredir:
/// W her zaman kameranın baktığı yöne götürür.
/// </summary>
public class KlavyeGirdisi : IOyuncuGirdisi
{
    public Vector3 HareketYonu { get; private set; }
    public bool ZiplaBasildi { get; private set; }
    public bool ZiplaTutuluyor { get; private set; }
    public bool KosuTutuluyor { get; private set; }

    public void Oku(Transform kamera)
    {
        Vector2 girdi = Vector2.zero;
        bool bas = false, tut = false, kos = false;

        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) girdi.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) girdi.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) girdi.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) girdi.x -= 1;
            bas |= k.spaceKey.wasPressedThisFrame;
            tut |= k.spaceKey.isPressed;
            kos |= k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
        }

        var gp = Gamepad.current;
        if (gp != null)
        {
            girdi += gp.leftStick.ReadValue();
            bas |= gp.buttonSouth.wasPressedThisFrame;
            tut |= gp.buttonSouth.isPressed;
            kos |= gp.leftStickButton.isPressed || gp.rightTrigger.isPressed;
        }

        girdi = Vector2.ClampMagnitude(girdi, 1f);
        Vector3 ileri = kamera ? kamera.forward : Vector3.forward;
        ileri.y = 0f;
        ileri.Normalize();
        Vector3 sag = new Vector3(ileri.z, 0f, -ileri.x);

        HareketYonu = ileri * girdi.y + sag * girdi.x;
        ZiplaBasildi = bas;
        ZiplaTutuluyor = tut;
        KosuTutuluyor = kos;
    }
}
