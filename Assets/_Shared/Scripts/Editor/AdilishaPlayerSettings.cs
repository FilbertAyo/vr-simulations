using UnityEditor;
using UnityEngine;

namespace Adilisha.Shared.Editor
{
    /// <summary>
    /// One-click configuration for Unity's built-in splash screen so it
    /// carries Adilisha branding. On a Pro license the whole splash is
    /// disabled; on Personal the "Made with Unity" mark cannot be removed
    /// but is minimised (small, below our logo, minimum 2s).
    /// </summary>
    public static class AdilishaPlayerSettings
    {
        private const string SplashLogoPath = "Assets/_Shared/Art/Brand/adilisha-splash.png";
        private const string BrandLogoLightPath = "Assets/_Shared/Art/Brand/adilisha-logo-light.png";

        private static readonly Color s_navy = new(0.06f, 0.09f, 0.16f);

        [MenuItem("Adilisha/Player/Configure Splash (Adilisha branding)")]
        public static void ConfigureSplash()
        {
            EnsureSpriteImport(SplashLogoPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SplashLogoPath);
            if (sprite == null)
            {
                Debug.LogError($"[Adilisha] Could not load splash sprite at {SplashLogoPath}. " +
                               $"Reimport failed. Re-run this menu after Unity finishes importing.");
                return;
            }

            PlayerSettings.SplashScreen.backgroundColor = s_navy;
            PlayerSettings.SplashScreen.overlayOpacity = 1f;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.blurBackgroundImage = false;
            PlayerSettings.SplashScreen.background = null;
            PlayerSettings.SplashScreen.backgroundPortrait = null;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;

            var adilishaLogo = PlayerSettings.SplashScreenLogo.Create(2f, sprite);
            PlayerSettings.SplashScreen.logos = new[] { adilishaLogo };

            var proDisabled = TryDisableSplash();

            var msg = proDisabled
                ? "Splash disabled entirely (Unity Pro detected). The build now goes straight from Adilisha loader to the scene."
                : "Splash configured with Adilisha branding. The 'Made with Unity' mark stays under the Unity Personal license, but Adilisha shows first and larger; overall splash is ~2 seconds.";
            Debug.Log("[Adilisha] " + msg);
            EditorUtility.DisplayDialog("Adilisha Splash", msg, "OK");
        }

        [MenuItem("Adilisha/Player/Open Splash Settings")]
        public static void OpenSplashSettings()
        {
            SettingsService.OpenProjectSettings("Project/Player");
        }

        [MenuItem("Adilisha/Player/Set Company \u0026 Product Name")]
        public static void SetIdentity()
        {
            PlayerSettings.companyName = "Adilisha STEM Labs";
            if (string.IsNullOrEmpty(PlayerSettings.productName) ||
                PlayerSettings.productName == "DefaultCompany" ||
                PlayerSettings.productName.Equals("Build-Circuit", System.StringComparison.OrdinalIgnoreCase))
            {
                PlayerSettings.productName = "Adilisha Virtual Lab";
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Adilisha] Company={PlayerSettings.companyName}, Product={PlayerSettings.productName}");
        }

        private static void EnsureSpriteImport(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            var changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        private static bool TryDisableSplash()
        {
            try
            {
                PlayerSettings.SplashScreen.show = false;
                return !PlayerSettings.SplashScreen.show;
            }
            catch
            {
                return false;
            }
        }
    }
}
