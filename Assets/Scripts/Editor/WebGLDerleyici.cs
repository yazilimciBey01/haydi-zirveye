using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menü: Haydi Zirveye > WebGL Derle
/// Oyunun tarayıcı sürümünü Build/WebGL klasörüne derler.
/// (Unity Hub'da "Web Build Support" modülü kurulu olmalı.)
/// Komut satırından: Unity -batchmode -projectPath ... -executeMethod WebGLDerleyici.Derle -quit
/// </summary>
public static class WebGLDerleyici
{
    const string Klasor = "Build/WebGL";

    /// <summary>Komut satırı için: önce parkuru ve sahneleri yeniden kurar, sonra derler.</summary>
    public static void KurVeDerle()
    {
        ParkurOlusturucu.Olustur();
        Derle();
    }

    [MenuItem("Haydi Zirveye/WebGL Derle")]
    public static void Derle()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            Hata("Web Build Support modülü kurulu değil. Unity Hub > Installs > 6000.6.12f1 > Add modules > Web Build Support.");
            return;
        }

        PlayerSettings.productName = "Haydi Zirveye";
        // Gzip + yedek açıcı: her sunucuda (itch.io, GitHub Pages, yerel sunucu) ek ayar olmadan çalışır.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = System.Environment.GetCommandLineArgs().Contains("-tani") ? WebGLExceptionSupport.FullWithStacktrace : WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

        var secenek = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/AnaMenu.unity", "Assets/Scenes/Parkur.unity" },
            locationPathName = Klasor,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };
        var rapor = BuildPipeline.BuildPlayer(secenek);
        var ozet = rapor.summary;
        if (ozet.result != BuildResult.Succeeded)
        {
            Hata($"WebGL derlemesi başarısız: {ozet.result}, {ozet.totalErrors} hata. Ayrıntı Console'da.");
            return;
        }

        // Yerel deneme için küçük sunucu betiği (tarayıcı dosyayı doğrudan açınca WebGL çalışmaz).
        File.WriteAllText(Path.Combine(Klasor, "yerel_sunucu.sh"),
            "#!/bin/sh\n# Oyunu bu bilgisayarda denemek için: ./yerel_sunucu.sh  sonra tarayıcıda http://localhost:8000\n" +
            "cd \"$(dirname \"$0\")\" && python3 -m http.server 8000\n");
        Debug.Log($"[WebGL] Hazır: {Path.GetFullPath(Klasor)} — boyut {ozet.totalSize / (1024f * 1024f):0.0} MB, süre {ozet.totalTime.TotalMinutes:0.0} dk");
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(Klasor);
    }

    static void Hata(string mesaj)
    {
        Debug.LogError("[WebGL] " + mesaj);
        if (Application.isBatchMode) EditorApplication.Exit(1);
        else EditorUtility.DisplayDialog("Haydi Zirveye", mesaj, "Tamam");
    }
}
