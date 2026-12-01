using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ArcanoLumenGlbImportSetup
{
    const string MenuPath = "Bip_project/Personagens/Importar e inserir Arcano Lumen real";
    const string SourcePath = @"C:\Users\FC031.B.05\Downloads\Arcano_Lumen.glb";
    const string CharacterFolder = "Assets/_Project/Art/Characters/ArcanoLumen";
    const string ModelAssetPath = CharacterFolder + "/Arcano_Lumen.glb";
    const string PlaceholderAssetPath = "Assets/_Project/Prefabs/Placeholder_ArcanoLumen.prefab";

    [MenuItem(MenuPath)]
    static void ImportarEInserirArcanoLumen()
    {
        Scene cena = SceneManager.GetActiveScene();
        if (!cena.IsValid() || !cena.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de inserir o Arcano Lumen.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(CharacterFolder))
        {
            string parentFolder = "Assets/_Project/Art/Characters";
            if (!AssetDatabase.IsValidFolder(parentFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Characters");

            string folderGuid = AssetDatabase.CreateFolder(parentFolder, "ArcanoLumen");
            if (string.IsNullOrEmpty(folderGuid))
            {
                Debug.LogError("Nao foi possivel criar a pasta " + CharacterFolder + ".");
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
                Debug.LogError("O arquivo do modelo nao foi encontrado: " + SourcePath);
                return;
            }

            File.Copy(SourcePath, modelFilePath);
        }

        AssetDatabase.ImportAsset(
            ModelAssetPath,
            ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
        if (prefab == null)
        {
            Debug.LogError("O modelo ainda nao foi convertido em prefab. Aguarde o Unity resolver o pacote glTFast e execute o menu novamente.");
            return;
        }

        GameObject existente = EncontrarNaCena(cena, "Arcano Lumen");
        if (existente != null)
        {
            GameObject origem = PrefabUtility.GetCorrespondingObjectFromSource(existente);
            if (origem == prefab)
            {
                GarantirColisao(existente);
                Selection.activeGameObject = existente;
                EditorSceneManager.MarkSceneDirty(cena);
                Debug.LogWarning("O prefab real do Arcano Lumen ja esta inserido nesta cena; colisao garantida.", existente);
                return;
            }

            GameObject placeholder = AssetDatabase.LoadAssetAtPath<GameObject>(PlaceholderAssetPath);
            if (origem != placeholder && placeholder != null)
            {
                Debug.LogError("Ja existe outro objeto chamado Arcano Lumen na cena. Ele foi preservado; renomeie-o ou remova-o antes de inserir o modelo real.", existente);
                return;
            }
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Importar e inserir Arcano Lumen real");

        GameObject instancia = PrefabUtility.InstantiatePrefab(prefab, cena) as GameObject;
        if (instancia == null)
        {
            Debug.LogError("Nao foi possivel instanciar o prefab importado do Arcano Lumen.");
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Inserir Arcano Lumen real");
        if (existente != null)
            Undo.DestroyObjectImmediate(existente);

        instancia.name = "Arcano Lumen";

        GameObject vila = EncontrarNaCena(cena, "Zona1_Vila");
        if (vila != null)
        {
            Undo.SetTransformParent(instancia.transform, vila.transform, "Agrupar Arcano Lumen na Vila");
            instancia.transform.localPosition = new Vector3(0f, 0f, 2f);
        }
        else
        {
            instancia.transform.position = new Vector3(0f, 0f, 2f);
        }

        GarantirColisao(instancia);

        Selection.activeGameObject = instancia;
        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(cena);
        Debug.Log("Prefab real do Arcano Lumen importado e inserido na cena.", instancia);
    }

    static void GarantirColisao(GameObject personagem)
    {
        CapsuleCollider collider = personagem.GetComponent<CapsuleCollider>();
        if (collider == null)
            collider = Undo.AddComponent<CapsuleCollider>(personagem);

        Undo.RecordObject(collider, "Configurar colisao do Arcano Lumen");

        Renderer[] renderers = personagem.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            collider.height = 2f;
            collider.radius = 0.5f;
            collider.center = Vector3.up;
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Vector3 localMin = personagem.transform.InverseTransformPoint(bounds.min);
        Vector3 localMax = personagem.transform.InverseTransformPoint(bounds.max);
        Vector3 localSize = localMax - localMin;
        Vector3 localCenter = (localMin + localMax) * 0.5f;

        collider.center = localCenter;
        collider.height = Mathf.Max(localSize.y, 0.1f);
        collider.radius = Mathf.Clamp(Mathf.Min(localSize.x, localSize.z) * 0.5f, 0.1f, collider.height * 0.5f);
        collider.direction = 1;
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
