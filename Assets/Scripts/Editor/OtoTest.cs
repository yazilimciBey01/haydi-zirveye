using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Komut satırından otomatik test:
///   Unity -batchmode -projectPath ... -executeMethod OtoTest.Calistir -otoTest
/// Parkuru yeniden kurar, sahneyi açar ve Play moduna girer; gerisini OtoTestAjan yapar.
/// </summary>
public static class OtoTest
{
    public static void Calistir()
    {
        ParkurOlusturucu.Olustur();
        EditorSceneManager.OpenScene("Assets/Scenes/Parkur.unity");
        EditorApplication.EnterPlaymode();
    }

    /// <summary>Yalnız mevcut sahneyle test (yeniden kurmadan).</summary>
    public static void SadeceOyna()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Parkur.unity");
        EditorApplication.EnterPlaymode();
    }
}
