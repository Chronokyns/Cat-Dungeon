using System.IO;
using UnityEditor;
using UnityEngine;

namespace PawsAndPanic.EditorTools
{
    /// <summary>
    /// Automatically rebuilds all PAWS & PANIC prefabs and scenes when the project version bumps
    /// or any expected scene is missing, then runs full QA verification.
    /// </summary>
    [InitializeOnLoad]
    public static class PawsAndPanicAutoSetup
    {
        private const string BuildVersion = "v13_ui_audio_combat_catnip";
        private const string SessionFlagKey = "PawsAndPanic_AutoSetup_" + BuildVersion;

        static PawsAndPanicAutoSetup()
        {
            if (Application.isBatchMode) return;
            if (SessionState.GetBool(SessionFlagKey, false)) return;

            string stampPath = Path.Combine(Application.dataPath, "Scenes", ".paws_build_version");
            string area1Path = Path.Combine(Application.dataPath, "Scenes", $"{GameManager.SceneArea1}.unity");
            string area5Path = Path.Combine(Application.dataPath, "Scenes", $"{GameManager.SceneArea5}.unity");

            bool upToDate = File.Exists(area1Path)
                         && File.Exists(area5Path)
                         && File.Exists(stampPath)
                         && File.ReadAllText(stampPath).Trim() == BuildVersion;
            if (upToDate) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (SessionState.GetBool(SessionFlagKey, false)) return;
                SessionState.SetBool(SessionFlagKey, true);

                PawsAndPanicSceneBuilder.BuildAll();
                PawsAndPanicValidator.ValidateAll();
                File.WriteAllText(stampPath, BuildVersion);
            };
        }
    }
}
