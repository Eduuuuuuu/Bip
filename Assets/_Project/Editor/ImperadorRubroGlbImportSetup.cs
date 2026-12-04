using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ImperadorRubroGlbImportSetup
{
    const string MenuPath = "Bip_project/Personagens/Importar e inserir Imperador Rubro";
    const string SourcePath = @"C:\Users\FC031.B.05\Downloads\Imperador_Rubro.glb";
    const string CharacterFolder = "Assets/_Project/Art/Characters/ImperadorRubro";
    const string ModelAssetPath = CharacterFolder + "/Imperador_Rubro.glb";
    const string EnemyLayerName = "Enemy";
    const string BossName = "Imperador Rubro";

    [MenuItem(MenuPath)]
    static void ImportarEInserirImperadorRubro()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de inserir o Imperador Rubro.");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Saia do Play Mode antes de inserir o Imperador Rubro.");
            return;
        }

        int enemyLayer = LayerMask.NameToLayer(EnemyLayerName);
        if (enemyLayer < 0)
        {
            Debug.LogError("A layer Enemy não existe. Prepare o combate antes de inserir o boss.");
            return;
        }

        if (!GarantirPastaPersonagem())
            return;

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

        AssetDatabase.ImportAsset(
            ModelAssetPath,
            ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
        if (modelPrefab == null)
        {
            Debug.LogError(
                "O GLB ainda não foi convertido em prefab. Aguarde o Unity resolver o pacote glTFast e execute o menu novamente.");
            return;
        }

        GameObject existing = EncontrarNaCena(scene, BossName);
        if (existing != null)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(existing);
            if (source != modelPrefab)
            {
                Debug.LogError(
                    "Já existe outro objeto chamado Imperador Rubro na cena. Ele foi preservado; renomeie-o antes de inserir o modelo.",
                    existing);
                return;
            }

            ConfigurarBoss(existing, enemyLayer);
            Selection.activeGameObject = existing;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.LogWarning(
                "O Imperador Rubro já estava na cena; layer Enemy, collider e Health foram atualizados.",
                existing);
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Importar e inserir Imperador Rubro");

        GameObject instance = PrefabUtility.InstantiatePrefab(modelPrefab, scene) as GameObject;
        if (instance == null)
        {
            Debug.LogError("Não foi possível instanciar o modelo importado do Imperador Rubro.");
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RegisterCreatedObjectUndo(instance, "Inserir Imperador Rubro");
        Undo.RecordObject(instance, "Nomear Imperador Rubro");
        instance.name = BossName;

        GameObject forge = EncontrarNaCena(scene, "Zona3_Forja");
        if (forge != null)
        {
            Undo.SetTransformParent(instance.transform, forge.transform, "Agrupar boss na Forja");
            Undo.RecordObject(instance.transform, "Posicionar Imperador Rubro na Forja");
            instance.transform.localPosition = new Vector3(0f, 0f, 2f);
            instance.transform.localRotation = Quaternion.identity;
        }
        else
        {
            Undo.RecordObject(instance.transform, "Posicionar Imperador Rubro");
            instance.transform.position = new Vector3(0f, 0f, 2f);
            instance.transform.rotation = Quaternion.identity;
            Debug.LogWarning("Zona3_Forja não foi encontrada; o Imperador Rubro foi colocado em (0, 0, 2).");
        }

        ConfigurarBoss(instance, enemyLayer);

        Selection.activeGameObject = instance;
        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log(
            "Imperador Rubro inserido com collider, Health e layer Enemy. A vida máxima está no padrão de 100.",
            instance);
    }

    static bool GarantirPastaPersonagem()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
        {
            Debug.LogError("A pasta Assets/_Project não existe.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art") &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/_Project", "Art")))
        {
            Debug.LogError("Não foi possível criar Assets/_Project/Art.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Characters") &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/_Project/Art", "Characters")))
        {
            Debug.LogError("Não foi possível criar Assets/_Project/Art/Characters.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder(CharacterFolder) &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder(
                "Assets/_Project/Art/Characters",
                "ImperadorRubro")))
        {
            Debug.LogError("Não foi possível criar " + CharacterFolder + ".");
            return false;
        }

        return true;
    }

    static void ConfigurarBoss(GameObject boss, int enemyLayer)
    {
        Transform[] transforms = boss.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Undo.RecordObject(transforms[i].gameObject, "Atribuir layer Enemy ao boss");
            transforms[i].gameObject.layer = enemyLayer;
        }

        Health health = boss.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(boss);
        Undo.RecordObject(health, "Configurar Health do Imperador Rubro");
        health.maxHealth = Mathf.Max(1, health.maxHealth);

        EnemyDeath deathHandler = boss.GetComponent<EnemyDeath>();
        if (deathHandler == null)
            deathHandler = Undo.AddComponent<EnemyDeath>(boss);
        Undo.RecordObject(deathHandler, "Configurar morte do Imperador Rubro");
        deathHandler.enabled = true;

        CapsuleCollider collider = boss.GetComponent<CapsuleCollider>();
        if (collider == null)
            collider = Undo.AddComponent<CapsuleCollider>(boss);
        Undo.RecordObject(collider, "Configurar collider do Imperador Rubro");
        collider.isTrigger = false;
        collider.direction = 1;
        collider.enabled = true;

        Renderer[] renderers = boss.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            collider.height = 2f;
            collider.radius = 0.5f;
            collider.center = Vector3.up;
        }
        else
        {
            Bounds bounds = ObterBounds(renderers);
            Vector3 localMin = boss.transform.InverseTransformPoint(bounds.min);
            Vector3 localMax = boss.transform.InverseTransformPoint(bounds.max);
            Vector3 localSize = new Vector3(
                Mathf.Abs(localMax.x - localMin.x),
                Mathf.Abs(localMax.y - localMin.y),
                Mathf.Abs(localMax.z - localMin.z));

            collider.center = (localMin + localMax) * 0.5f;
            collider.height = Mathf.Max(localSize.y, 0.1f);
            collider.radius = Mathf.Clamp(
                Mathf.Min(localSize.x, localSize.z) * 0.5f,
                0.1f,
                collider.height * 0.5f);
        }

        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(deathHandler);
        EditorUtility.SetDirty(collider);
    }

    static Bounds ObterBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static GameObject EncontrarNaCena(Scene scene, string objectName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j].name == objectName)
                    return transforms[j].gameObject;
            }
        }

        return null;
    }
}
