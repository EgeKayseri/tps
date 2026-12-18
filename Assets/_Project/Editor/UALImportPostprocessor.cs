using UnityEditor;
using UnityEngine;

namespace TPS.EditorTools
{
    /// <summary>
    /// Quaternius Universal Animation Library (UAL) FBX'lerini otomatik yapılandırır:
    /// Humanoid avatar, Bake Axis Conversion, "_Loop" ile biten kliplerde döngü,
    /// kök hareket düğümü ve sade klip adları ("Armature|" ön eki atılır).
    /// </summary>
    public class UALImportPostprocessor : AssetPostprocessor
    {
        private const string KlasorAnahtari = "/Art/Animations/";

        private static readonly System.Text.RegularExpressions.Regex TekSeferlikRegex =
            new System.Text.RegularExpressions.Regex("Enter|Exit|Roll|Dodge|Turn|Hit|Shoot|Reload|Death|Jump");

        private bool HedefMi => assetPath.Replace('\\', '/').Contains(KlasorAnahtari)
                                && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!HedefMi) return;
            var imp = (ModelImporter)assetImporter;

            imp.bakeAxisConversion = true;
            imp.globalScale = 1f;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.animationCompression = ModelImporterAnimationCompression.Optimal;
            imp.motionNodeName = "root";
        }

        private void OnPreprocessAnimation()
        {
            if (!HedefMi) return;
            var imp = (ModelImporter)assetImporter;

            // Klipler zaten özelleştirildiyse tekrar yazma (sonsuz yeniden içe aktarımı önler).
            if (imp.clipAnimations != null && imp.clipAnimations.Length > 0) return;

            var klipler = imp.defaultClipAnimations;
            foreach (var k in klipler)
            {
                k.name = k.name.Replace("Armature|", "").Replace(' ', '_');
                // UAL1 döngüleri "_Loop" ile biter; Cinevva kliplerinde ise tek seferlik olanlar adlarından bellidir.
                bool dongu = k.name.EndsWith("_Loop")
                             || (assetPath.Contains("/Cinevva/") && !TekSeferlikRegex.IsMatch(k.name));
                k.loopTime = dongu;
                k.loopPose = false;

                // Yön ve yükseklik koda ait: gövde yönelimi ve Y daima klibe göre sabit.
                k.lockRootRotation = true;
                k.keepOriginalOrientation = true;
                k.lockRootHeightY = true;
                k.keepOriginalPositionY = true;
                k.heightFromFeet = false;
                // XZ: kökün yatay kaymasını klibe göm (in-place); hız kodla sürülür.
                k.lockRootPositionXZ = true;
                k.keepOriginalPositionXZ = false;
            }
            imp.clipAnimations = klipler;
        }
    }
}
