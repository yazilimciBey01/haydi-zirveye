using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Karakter içindeki FBX'leri otomatik ayarlar:
///  - animasyon adlarını sadeleştirir ("Human Armature|Run" → "Run"), durma/yürüme/koşma döngülü olur;
///  - animasyonlardaki ÖLÇEK eğrilerini ve iskelet kök düğümünün eğrilerini siler.
///    (Blender'dan gelen FBX, iskeletin kendi ölçeğini de animasyona yazıyor; Unity bunu oynatınca
///     karakter birkaç santime küçülüp görünmez oluyordu.)
/// </summary>
public class KarakterIceAktarici : AssetPostprocessor
{
    const string Klasor = "Assets/Karakter/";

    public override uint GetVersion() => 4;

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Klasor)) return;
        var mi = (ModelImporter)assetImporter;
        mi.isReadable = true;
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; // Animator'a Avatar verilsin
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Klasor)) return;
        var mi = (ModelImporter)assetImporter;
        var klipler = mi.defaultClipAnimations;
        foreach (var k in klipler)
        {
            int i = k.name.LastIndexOf('|');
            if (i >= 0) k.name = k.name.Substring(i + 1);
            k.loopTime = k.name == "Idle" || k.name == "Walk" || k.name == "Run";
        }
        mi.clipAnimations = klipler;
    }

    void OnPostprocessAnimation(GameObject kok, AnimationClip klip)
    {
        if (!assetPath.StartsWith(Klasor)) return;
        foreach (var b in AnimationUtility.GetCurveBindings(klip))
        {
            bool olcek = b.propertyName.StartsWith("m_LocalScale");
            bool kokDugum = b.type == typeof(Transform) && !b.path.Contains("/"); // "" ve "Human Armature"
            if (olcek || kokDugum) AnimationUtility.SetEditorCurve(klip, b, null);
        }
    }
}
