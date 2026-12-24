using UnityEditor;

namespace GanimiKava.EditorTools
{
    /// <summary>
    /// First-import defaults for Mixamo files: Humanoid rig, looping movement clips. Only applied the first time,
    /// so a non-human model (elephant, cart) can be changed in the Inspector and stays changed.
    /// </summary>
    public sealed class ArtImportRules : AssetPostprocessor
    {
        private bool IsCharacterArt =>
            assetPath.StartsWith("Assets/_Project/Art/Animations/") || assetPath.StartsWith("Assets/_Project/Art/Keys/units/");

        private void OnPreprocessModel()
        {
            var importer = (ModelImporter)assetImporter;
            if (!IsCharacterArt || !importer.importSettingsMissing) return;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }

        private void OnPreprocessAnimation()
        {
            var importer = (ModelImporter)assetImporter;
            if (!IsCharacterArt || !importer.importSettingsMissing) return;

            var slot = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = slot;
                clip.loopTime = slot == "idle" || slot == "walk" || slot == "run" || slot == "sprint"
                    || slot == "crouch_idle" || slot == "crouch_walk";
            }
            importer.clipAnimations = clips;
        }
    }
}
