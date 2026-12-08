using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BipAnimationsImportSetup
{
    const string MenuPath = "Bip_project/Personagens/Importar animações do Bip";
    const string SourceFolder = @"C:\Users\FC031.B.05\Downloads\FBX_Animados-20261208T161608Z-1-001\FBX_Animados\Bip_Animation";
    const string DestinationFolder = "Assets/_Project/Art/Characters/Bip/Animations";
    const string CharacterFileName = "Meshy_AI_Cute_Explorer_Robot_20261127_character_unity_humanoid.fbx";
    const string RunningFileName = "Meshy_AI_Cute_Explorer_Robot_20261127_animated_unity_humanoid_Running.fbx";

    [MenuItem(MenuPath)]
    static void ImportarAnimacoes()
    {
        if (!Directory.Exists(SourceFolder))
        {
            Debug.LogError("A pasta de animações não foi encontrada: " + SourceFolder);
            return;
        }

        string[] sourceFiles = Directory.GetFiles(SourceFolder);
        bool foundCharacter = false;
        bool foundRunning = false;
        for (int i = 0; i < sourceFiles.Length; i++)
        {
            string extension = Path.GetExtension(sourceFiles[i]);
            if (!extension.Equals(".fbx", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
                continue;

            foundCharacter |= Path.GetFileName(sourceFiles[i]).Equals(
                CharacterFileName,
                StringComparison.OrdinalIgnoreCase);
            foundRunning |= Path.GetFileName(sourceFiles[i]).Equals(
                RunningFileName,
                StringComparison.OrdinalIgnoreCase);
        }

        if (!foundCharacter || !foundRunning)
        {
            Debug.LogError(
                "A pasta precisa conter o FBX do personagem base e o FBX Running esperado. Nenhum asset foi copiado.");
            return;
        }

        if (!GarantirPastaDestino())
            return;

        for (int i = 0; i < sourceFiles.Length; i++)
        {
            string extension = Path.GetExtension(sourceFiles[i]);
            if (!extension.Equals(".fbx", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
                continue;

            string destination = DestinationFolder + "/" + Path.GetFileName(sourceFiles[i]);
            if (File.Exists(ToAbsolutePath(destination)) &&
                !FilesAreIdentical(sourceFiles[i], ToAbsolutePath(destination)))
            {
                Debug.LogError(
                    "O asset já existe e é diferente do arquivo de origem; foi preservado: " + destination);
                return;
            }
        }

        for (int i = 0; i < sourceFiles.Length; i++)
        {
            string extension = Path.GetExtension(sourceFiles[i]);
            if (!extension.Equals(".fbx", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
                continue;

            string destination = DestinationFolder + "/" + Path.GetFileName(sourceFiles[i]);
            string absoluteDestination = ToAbsolutePath(destination);
            if (!File.Exists(absoluteDestination))
                File.Copy(sourceFiles[i], absoluteDestination);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        string characterPath = DestinationFolder + "/" + CharacterFileName;
        string runningPath = DestinationFolder + "/" + RunningFileName;
        ModelImporter characterImporter = AssetImporter.GetAtPath(characterPath) as ModelImporter;
        ModelImporter runningImporter = AssetImporter.GetAtPath(runningPath) as ModelImporter;
        if (characterImporter == null || runningImporter == null)
        {
            Debug.LogError("O Unity não conseguiu importar os arquivos FBX do Bip.");
            return;
        }

        ConfigureCharacterImporter(characterImporter);
        characterImporter.SaveAndReimport();

        Avatar sourceAvatar = FindAvatar(characterPath);
        if (sourceAvatar == null || !sourceAvatar.isValid || !sourceAvatar.isHuman)
        {
            Debug.LogError(
                "O FBX do personagem base não gerou um Avatar Humanoid válido. Verifique o rig no Model Importer.",
                characterImporter);
            return;
        }

        ConfigureRunningImporter(runningImporter, sourceAvatar);
        runningImporter.SaveAndReimport();

        AnimationClip runningClip = FindRunningClip(runningPath);
        if (runningClip == null)
        {
            Debug.LogError("O FBX Running foi importado, mas nenhum AnimationClip foi encontrado.", runningImporter);
            return;
        }

        Debug.Log(
            "Arquivos do Bip importados como Humanoid. Clipe disponível: " + runningClip.name +
            ". Selecione Bip na cena e execute Bip_project/Aula 1/Criar Animator do Bip para atribuí-lo.",
            runningImporter);
    }

    static void ConfigureCharacterImporter(ModelImporter importer)
    {
        Undo.RecordObject(importer, "Configurar rig Humanoid do Bip");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        EditorUtility.SetDirty(importer);
    }

    static void ConfigureRunningImporter(ModelImporter importer, Avatar sourceAvatar)
    {
        Undo.RecordObject(importer, "Associar animação ao Avatar do Bip");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = sourceAvatar;
        importer.importAnimation = true;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips.Length == 0)
            clips = importer.defaultClipAnimations;

        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loopTime = true;
            clips[i].keepOriginalPositionY = false;
            clips[i].heightFromFeet = true;
        }

        importer.clipAnimations = clips;
        EditorUtility.SetDirty(importer);
    }

    static Avatar FindAvatar(string assetPath)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        for (int i = 0; i < assets.Length; i++)
        {
            Avatar avatar = assets[i] as Avatar;
            if (avatar != null)
                return avatar;
        }

        return null;
    }

    static AnimationClip FindRunningClip(string assetPath)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        for (int i = 0; i < assets.Length; i++)
        {
            AnimationClip clip = assets[i] as AnimationClip;
            if (clip != null && clip.name.IndexOf("run", StringComparison.OrdinalIgnoreCase) >= 0)
                return clip;
        }

        return null;
    }

    static bool GarantirPastaDestino()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Characters/Bip"))
        {
            Debug.LogError("A pasta de assets do Bip não existe.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder(DestinationFolder) &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder(
                "Assets/_Project/Art/Characters/Bip",
                "Animations")))
        {
            Debug.LogError("Não foi possível criar a pasta " + DestinationFolder + ".");
            return false;
        }

        return true;
    }

    static string ToAbsolutePath(string assetPath)
    {
        return Path.Combine(
            Directory.GetParent(Application.dataPath).FullName,
            assetPath.Replace('/', Path.DirectorySeparatorChar));
    }

    static bool FilesAreIdentical(string firstPath, string secondPath)
    {
        using (FileStream first = File.OpenRead(firstPath))
        using (FileStream second = File.OpenRead(secondPath))
        {
            if (first.Length != second.Length)
                return false;

            byte[] firstBuffer = new byte[81920];
            byte[] secondBuffer = new byte[81920];
            int firstRead;
            while ((firstRead = first.Read(firstBuffer, 0, firstBuffer.Length)) > 0)
            {
                int secondRead = second.Read(secondBuffer, 0, secondBuffer.Length);
                if (firstRead != secondRead)
                    return false;

                for (int i = 0; i < firstRead; i++)
                {
                    if (firstBuffer[i] != secondBuffer[i])
                        return false;
                }
            }

            return second.ReadByte() == -1;
        }
    }
}
