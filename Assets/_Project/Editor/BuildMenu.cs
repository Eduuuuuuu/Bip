using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildMenu
{
    const string MenuItemPath = "Bip_project/Build/Beta Windows";
    const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string GameScenePath = "Assets/Scenes/SampleScene.unity";
    const string ProductName = "BIP – A Última Centelha";
    const string ProductVersion = "0.9.0-beta";
    const string BuildFolderPath = "Builds/BIP_Beta_0.9";
    const string BuildFileName = "BIP.exe";

    [MenuItem(MenuItemPath)]
    static void BuildBetaWindows()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Saia do Play Mode antes de gerar o build beta.");
            return;
        }

        if (!EditorSceneManager.SaveOpenScenes())
        {
            Debug.LogWarning("Build cancelado porque uma ou mais cenas abertas não foram salvas.");
            return;
        }

        string[] scenePaths = { MainMenuScenePath, GameScenePath };
        for (int i = 0; i < scenePaths.Length; i++)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePaths[i]) == null)
            {
                Debug.LogError("A cena necessária para o build não foi encontrada: " + scenePaths[i]);
                return;
            }
        }

        if (!BuildPipeline.IsBuildTargetSupported(
                BuildTargetGroup.Standalone,
                BuildTarget.StandaloneWindows64))
        {
            Debug.LogError("O suporte de build Windows 64 bits não está instalado no Unity.");
            return;
        }

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true)
        };

        PlayerSettings.productName = ProductName;
        PlayerSettings.bundleVersion = ProductVersion;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        EditorUserBuildSettings.development = false;

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string buildDirectory = Path.Combine(projectRoot, BuildFolderPath);
        Directory.CreateDirectory(buildDirectory);
        string buildPath = Path.Combine(buildDirectory, BuildFileName);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenePaths,
            locationPathName = buildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError(
                $"Build beta falhou ({summary.result}). Consulte os detalhes do Build Report.",
                report);
            return;
        }

        string duration = summary.totalTime.ToString(@"hh\:mm\:ss\.fff");
        string size = (summary.totalSize / (1024d * 1024d))
            .ToString("F2", CultureInfo.InvariantCulture) + " MiB";
        Debug.Log(
            $"Build beta concluído: {buildPath}\nTempo: {duration}\nTamanho: {size}",
            report);
    }
}
