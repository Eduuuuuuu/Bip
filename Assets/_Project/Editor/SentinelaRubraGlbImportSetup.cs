using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SentinelaRubraGlbImportSetup
{
    const string MenuPath = "Bip_project/Personagens/Importar e inserir Sentinela Rubra";
    const string SourcePath = @"C:\Users\FC031.B.05\Downloads\Sentinela_Rubra.glb";
    const string CharacterFolder = "Assets/_Project/Art/Characters/SentinelaRubra";
    const string ModelAssetPath = CharacterFolder + "/Sentinela_Rubra.glb";
    const string EnemyLayerName = "Enemy";
    const string HealthBarName = "EnemyHealthBar";

    [MenuItem(MenuPath)]
    static void ImportarEInserirSentinelaRubra()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de inserir a Sentinela Rubra.");
            return;
        }

        int enemyLayer = LayerMask.NameToLayer(EnemyLayerName);
        if (enemyLayer < 0)
        {
            Debug.LogError("A layer Enemy nao existe. Execute Bip_project/Aula 2/Preparar Combate primeiro.");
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

        GameObject existing = EncontrarNaCena(scene, "Sentinela Rubra");
        if (existing != null)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(existing);
            if (source != prefab)
            {
                Debug.LogError("Ja existe outro objeto chamado Sentinela Rubra na cena. Ele foi preservado; renomeie-o antes de inserir o modelo.", existing);
                return;
            }

            ConfigurarInimigo(existing, enemyLayer, scene);
            Selection.activeGameObject = existing;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.LogWarning("A Sentinela Rubra ja esta na cena; layer Enemy, collider e Health foram atualizados.", existing);
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Importar e inserir Sentinela Rubra");

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (instance == null)
        {
            Debug.LogError("Nao foi possivel instanciar o prefab importado da Sentinela Rubra.");
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RegisterCreatedObjectUndo(instance, "Inserir Sentinela Rubra");
        instance.name = "Sentinela Rubra";

        GameObject forge = EncontrarNaCena(scene, "Zona3_Forja");
        if (forge != null)
        {
            Undo.SetTransformParent(instance.transform, forge.transform, "Agrupar Sentinela Rubra na Forja");
            instance.transform.localPosition = new Vector3(0f, 0f, 2f);
            instance.transform.localRotation = Quaternion.identity;
        }
        else
        {
            instance.transform.position = new Vector3(0f, 0f, 2f);
        }

        ConfigurarInimigo(instance, enemyLayer, scene);

        Selection.activeGameObject = instance;
        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Modelo da Sentinela Rubra inserido na Forja, na layer Enemy, com collider e Health.", instance);
    }

    static bool GarantirPastaPersonagem()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
        {
            Debug.LogError("A pasta Assets/_Project nao existe.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art") &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/_Project", "Art")))
        {
            Debug.LogError("Nao foi possivel criar Assets/_Project/Art.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Characters") &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/_Project/Art", "Characters")))
        {
            Debug.LogError("Nao foi possivel criar Assets/_Project/Art/Characters.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder(CharacterFolder) &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "SentinelaRubra")))
        {
            Debug.LogError("Nao foi possivel criar " + CharacterFolder + ".");
            return false;
        }

        return true;
    }

    static void ConfigurarInimigo(GameObject enemy, int enemyLayer, Scene scene)
    {
        Transform[] transforms = enemy.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Undo.RecordObject(transforms[i].gameObject, "Atribuir layer Enemy");
            transforms[i].gameObject.layer = enemyLayer;
        }

        Health health = enemy.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(enemy);

        EnemyDeath enemyDeath = enemy.GetComponent<EnemyDeath>();
        if (enemyDeath == null)
            enemyDeath = Undo.AddComponent<EnemyDeath>(enemy);

        CapsuleCollider collider = enemy.GetComponent<CapsuleCollider>();
        if (collider == null)
            collider = Undo.AddComponent<CapsuleCollider>(enemy);

        Undo.RecordObject(collider, "Configurar collider da Sentinela Rubra");
        Renderer[] renderers = enemy.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            collider.height = 2f;
            collider.radius = 0.5f;
            collider.center = Vector3.up;
        }
        else
        {
            Bounds bounds = ObterBounds(renderers);
            Vector3 localMin = enemy.transform.InverseTransformPoint(bounds.min);
            Vector3 localMax = enemy.transform.InverseTransformPoint(bounds.max);
            Vector3 localSize = localMax - localMin;
            Vector3 localCenter = (localMin + localMax) * 0.5f;

            collider.center = localCenter;
            collider.height = Mathf.Max(localSize.y, 0.1f);
            collider.radius = Mathf.Clamp(
                Mathf.Min(localSize.x, localSize.z) * 0.5f,
                0.1f,
                collider.height * 0.5f);
            collider.direction = 1;
        }

        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(enemyDeath);
        EditorUtility.SetDirty(collider);
        ConfigurarBarraDeVida(enemy, health, collider, scene);
    }

    static void ConfigurarBarraDeVida(
        GameObject enemy,
        Health health,
        CapsuleCollider enemyCollider,
        Scene scene)
    {
        Transform canvasTransform = enemy.transform.Find(HealthBarName);
        if (canvasTransform == null)
        {
            GameObject existingCanvas = EncontrarNaCena(scene, HealthBarName);
            if (existingCanvas != null)
                canvasTransform = existingCanvas.transform;
        }

        if (canvasTransform == null)
        {
            GameObject canvasObject = new GameObject(HealthBarName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar barra de vida da Sentinela");
            canvasTransform = canvasObject.transform;
        }
        else if (canvasTransform.parent != null)
        {
            Undo.SetTransformParent(canvasTransform, null, "Separar barra da escala do modelo");
        }

        Canvas canvas = canvasTransform.GetComponent<Canvas>();
        if (canvas == null)
            canvas = Undo.AddComponent<Canvas>(canvasTransform.gameObject);

        Undo.RecordObject(canvas, "Configurar canvas da vida da Sentinela");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.enabled = true;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 20;

        RectTransform canvasRect = canvasTransform.GetComponent<RectTransform>();
        Undo.RecordObject(canvasRect, "Posicionar barra de vida da Sentinela");
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.sizeDelta = Vector2.zero;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;
        canvasRect.localPosition = Vector3.zero;
        canvasRect.localScale = Vector3.one;

        Vector3 colliderTop = enemy.transform.TransformPoint(
            enemyCollider.center + Vector3.up * (enemyCollider.height * 0.5f));
        float heightAboveRoot = Mathf.Max(colliderTop.y - enemy.transform.position.y + 0.15f, 0.5f);
        Vector3 followOffset = Vector3.up * heightAboveRoot;

        RectTransform sliderRect = ObterOuCriarRectFilho(canvasRect, "Slider");
        Undo.RecordObject(sliderRect, "Ajustar tamanho da barra de vida da Sentinela");
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(120f, 14f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = Vector2.zero;
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;
        sliderRect.localScale = Vector3.one;
        sliderRect.localRotation = Quaternion.identity;

        Image background = sliderRect.GetComponent<Image>();
        if (background == null)
            background = Undo.AddComponent<Image>(sliderRect.gameObject);
        Undo.RecordObject(background, "Estilizar fundo da barra de vida da Sentinela");
        background.color = new Color(0.04f, 0.04f, 0.04f, 0.9f);
        background.raycastTarget = false;

        RectTransform fillRect = ObterOuCriarRectFilho(sliderRect, "Fill");
        Undo.RecordObject(fillRect, "Ajustar preenchimento da barra de vida da Sentinela");
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        Image fill = fillRect.GetComponent<Image>();
        if (fill == null)
            fill = Undo.AddComponent<Image>(fillRect.gameObject);
        Undo.RecordObject(fill, "Estilizar preenchimento da barra de vida da Sentinela");
        fill.color = Color.red;
        fill.raycastTarget = false;

        Slider slider = sliderRect.GetComponent<Slider>();
        if (slider == null)
            slider = Undo.AddComponent<Slider>(sliderRect.gameObject);
        Undo.RecordObject(slider, "Ligar barra de vida da Sentinela");
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillRect;
        slider.handleRect = null;
        slider.targetGraphic = background;

        HealthBar healthBar = sliderRect.GetComponent<HealthBar>();
        if (healthBar == null)
            healthBar = Undo.AddComponent<HealthBar>(sliderRect.gameObject);

        CanvasGroup visibilityGroup = sliderRect.GetComponent<CanvasGroup>();
        if (visibilityGroup == null)
            visibilityGroup = Undo.AddComponent<CanvasGroup>(sliderRect.gameObject);

        Undo.RecordObject(healthBar, "Ligar barra de vida da Sentinela");
        healthBar.slider = slider;
        healthBar.faceCamera = false;
        healthBar.followTarget = enemy.transform;
        healthBar.followRoot = sliderRect;
        healthBar.followOffset = followOffset;
        healthBar.visibleDistance = 12f;
        healthBar.visibilityGroup = visibilityGroup;
        healthBar.SetHealth(health);
        Undo.RecordObject(visibilityGroup, "Configurar visibilidade da barra da Sentinela");
        visibilityGroup.alpha = 1f;
        visibilityGroup.interactable = false;
        visibilityGroup.blocksRaycasts = false;
        EditorUtility.SetDirty(slider);
        EditorUtility.SetDirty(healthBar);
        EditorUtility.SetDirty(visibilityGroup);
    }

    static RectTransform ObterOuCriarRectFilho(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            GameObject childObject = new GameObject(
                childName,
                typeof(RectTransform),
                typeof(CanvasRenderer));
            Undo.RegisterCreatedObjectUndo(childObject, "Criar " + childName + " da barra de vida");
            Undo.SetTransformParent(childObject.transform, parent, "Vincular " + childName + " da barra de vida");
            child = childObject.transform;
        }

        return child.GetComponent<RectTransform>();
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
