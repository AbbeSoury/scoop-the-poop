using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScoopThePoop.EditorTools
{
    /// <summary>Menu « Scoop the Poop » : créer le jeu pour Windows ou Mac, effacer la sauvegarde.</summary>
    static class ScoopMenu
    {
        const string Scene = "Assets/Scenes/Main.unity";

        // à l'ouverture du projet, affiche la scène du jeu plutôt qu'une scène vide sans nom
        [InitializeOnLoadMethod]
        static void OpenMainScene()
        {
            if (Application.isBatchMode || SessionState.GetBool("scoop.opened", false)) return;
            SessionState.SetBool("scoop.opened", true);
            EditorApplication.delayCall += () =>
            {
                var s = EditorSceneManager.GetActiveScene();
                if (!EditorApplication.isPlayingOrWillChangePlaymode && string.IsNullOrEmpty(s.path) && !s.isDirty && File.Exists(Scene)) EditorSceneManager.OpenScene(Scene);
            };
        }

        [MenuItem("Scoop the Poop/Créer le jeu pour Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ScoopThePoop.exe");

        [MenuItem("Scoop the Poop/Créer le jeu pour Mac")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/Mac/ScoopThePoop.app");

        [MenuItem("Scoop the Poop/Effacer la sauvegarde")]
        static void ClearSave() => PlayerPrefs.DeleteKey("scoop.save");

        static void Build(BuildTarget target, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                Debug.LogError($"Le module {target} manque : Unity Hub > Installs > roue dentée > Add modules.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport r = BuildPipeline.BuildPlayer(new[] { Scene }, path, target, BuildOptions.None);
            bool ok = r.summary.result == BuildResult.Succeeded;
            if (ok) Debug.Log("Jeu créé : " + path); else Debug.LogError("La création du jeu a échoué, voir les erreurs au-dessus.");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
            else if (ok) EditorUtility.RevealInFinder(path);
        }
    }
}
