using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BipGlbImportSetup
{
    const string MenuPath = "Bip_project/Personagens/Importar e inserir Bip real";
    const string SourcePath = @"C:\Users\FC031.B.05\Downloads\Bip.glb";
    const string CharacterFolder = "Assets/_Project/Art/Characters/Bip";
    const string ModelAssetPath = CharacterFolder + "/Bip.glb";
    const string PlaceholderAssetPath = "Assets/_Project/Prefabs/Placeholder_Bip.prefab";

    [MenuItem(MenuPath)]
    static void ImportarEInserirBip()
    {
        Scene cena = SceneManager.GetActiveScene();
        if (!cena.IsValid() || !cena.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de inserir o Bip.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(CharacterFolder))
        {
            string folderGuid = AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "Bip");
            if (string.IsNullOrEmpty(folderGuid))
            {
                Debug.LogError("Não foi possível criar a pasta " + CharacterFolder + ".");
                return;
            }
        }

        string modelFilePath = Path.Combine(
            Directory.GetParent(Application.dataPath).FullName,
            ModelAssetPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(modelFilePath))
        {
            if (!File.Exists(SourcePath))
            {
                Debug.LogError("O arquivo do modelo não foi encontrado: " + SourcePath);
                return;
            }

            File.Copy(SourcePath, modelFilePath);
        }

        AssetDatabase.ImportAsset(ModelAssetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
        if (prefab == null)
        {
            Debug.LogError("O modelo ainda não foi convertido em prefab. Aguarde o Unity resolver o pacote glTFast e execute o menu novamente.");
            return;
        }

        GameObject existente = EncontrarNaCena(cena, "Bip");
        if (existente != null)
        {
            GameObject origem = PrefabUtility.GetCorrespondingObjectFromSource(existente);
            if (origem == prefab)
            {
                Selection.activeGameObject = existente;
                Debug.LogWarning("O prefab real do Bip já está inserido nesta cena.", existente);
                return;
            }

            GameObject placeholder = AssetDatabase.LoadAssetAtPath<GameObject>(PlaceholderAssetPath);
            if (origem != placeholder || placeholder == null)
            {
                Debug.LogError("Já existe outro objeto chamado Bip na cena. Ele foi preservado; renomeie-o ou remova-o antes de inserir o modelo real.", existente);
                return;
            }
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Importar e inserir Bip real");

        GameObject instancia = PrefabUtility.InstantiatePrefab(prefab, cena) as GameObject;
        if (instancia == null)
        {
            Debug.LogError("Não foi possível instanciar o prefab importado do Bip.");
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Inserir Bip real");
        if (existente != null)
            Undo.DestroyObjectImmediate(existente);

        instancia.name = "Bip";

        GameObject vila = EncontrarNaCena(cena, "Zona1_Vila");
        if (vila != null)
        {
            Undo.SetTransformParent(instancia.transform, vila.transform, "Agrupar Bip na Vila");
            instancia.transform.localPosition = new Vector3(0f, 0f, -12f);
        }
        else
        {
            instancia.transform.position = new Vector3(0f, 0f, -12f);
        }

        Selection.activeGameObject = instancia;
        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(cena);
        Debug.Log("Prefab real do Bip importado e inserido na cena. Se necessário, use também Bip_project/Aula 1/Configurar Bip.", instancia);
    }

    static GameObject EncontrarNaCena(Scene cena, string nome)
    {
        GameObject[] raizes = cena.GetRootGameObjects();
        for (int i = 0; i < raizes.Length; i++)
        {
            Transform[] transforms = raizes[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j].name == nome)
                    return transforms[j].gameObject;
            }
        }

        return null;
    }
}
