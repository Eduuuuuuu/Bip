using System;
using System.IO;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class Aula4Setup
{
    const string MenuPath = "Bip_project/Aula 4/Montar Boss";
    const string PrefabFolder = "Assets/_Project/Prefabs";
    const string MaterialFolder = "Assets/_Project/Materials";
    const string BossCharacterFolder = "Assets/_Project/Art/Characters/ImperadorRubro";
    const string BossControllerPath = BossCharacterFolder + "/Boss.controller";
    const string SpikeMarkerPrefabPath = PrefabFolder + "/SpikeMarker.prefab";
    const string NucleoPrefabPath = PrefabFolder + "/Nucleo.prefab";
    const string SpikeMaterialPath = MaterialFolder + "/BossSpikeRed.mat";
    const string NucleoMaterialPath = MaterialFolder + "/BossNucleoCyan.mat";
    const string SentinelPrefabPath = PrefabFolder + "/Sentinela.prefab";
    const string NavMeshObjectName = "NavMesh";
    const string ForgeName = "Zona3_Forja";
    const float SummonPointOffset = 3.5f;

    static readonly string[] AnimatorTriggers =
    {
        "Awaken",
        "Strike",
        "Charge",
        "Stunned",
        "Roar",
        "Slam",
        "Summon",
        "Death"
    };

    [MenuItem(MenuPath, true)]
    static bool PodeMontarBoss()
    {
        GameObject selected = Selection.activeGameObject;
        return selected != null &&
            !EditorUtility.IsPersistent(selected) &&
            !EditorApplication.isPlaying;
    }

    [MenuItem(MenuPath)]
    static void MontarBoss()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject boss = Selection.activeGameObject;
        if (!scene.IsValid() || !scene.isLoaded ||
            boss == null || EditorUtility.IsPersistent(boss) || boss.scene != scene)
        {
            Debug.LogError("Selecione o boss na Hierarchy de uma cena aberta.");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Saia do Play Mode antes de montar o boss.");
            return;
        }

        GameObject player = EncontrarPlayerNaCena(scene);
        if (player == null)
        {
            Debug.LogError("A cena precisa conter um objeto com a tag Player.");
            return;
        }

        GameObject sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        if (sentinelPrefab == null)
        {
            Debug.LogError("O prefab Sentinela não foi encontrado em " + SentinelPrefabPath + ".");
            return;
        }

        if (!GarantirPasta(PrefabFolder) ||
            !GarantirPasta(MaterialFolder) ||
            !GarantirPasta(BossCharacterFolder))
            return;

        Material spikeMaterial = CriarOuConfigurarMaterial(
            SpikeMaterialPath,
            new Color(0.8f, 0.025f, 0.025f, 1f),
            false);
        Material nucleoMaterial = CriarOuConfigurarMaterial(
            NucleoMaterialPath,
            new Color(0f, 1f, 1f, 1f),
            true);
        if (spikeMaterial == null || nucleoMaterial == null)
            return;

        GameObject spikePrefab = CriarPrefabSpikeMarker(spikeMaterial);
        GameObject nucleoPrefab = CriarPrefabNucleo(nucleoMaterial);
        if (spikePrefab == null || nucleoPrefab == null)
            return;

        AnimatorController animatorController = CriarOuConfigurarAnimatorController();
        if (animatorController == null)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Montar boss da Aula 4");

        Health health = boss.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(boss);
        Undo.RecordObject(health, "Configurar vida do boss");
        health.maxHealth = 500;
        EditorUtility.SetDirty(health);

        NavMeshAgent agent = boss.GetComponent<NavMeshAgent>();
        if (agent == null)
            agent = Undo.AddComponent<NavMeshAgent>(boss);
        Undo.RecordObject(agent, "Configurar NavMeshAgent do boss");
        agent.speed = 4.2f;
        agent.enabled = true;
        EditorUtility.SetDirty(agent);

        CapsuleCollider capsule = boss.GetComponent<CapsuleCollider>();
        if (capsule == null)
            capsule = Undo.AddComponent<CapsuleCollider>(boss);
        AjustarCapsuleCollider(boss, capsule);

        Animator animator = boss.GetComponentInChildren<Animator>(true);
        if (animator == null)
            animator = Undo.AddComponent<Animator>(boss);
        Undo.RecordObject(animator, "Configurar Animator do boss");
        animator.runtimeAnimatorController = animatorController;
        EditorUtility.SetDirty(animator);

        Transform[] summonPoints = CriarSummonPoints(scene, boss.transform);
        BossController bossController = boss.GetComponent<BossController>();
        if (bossController == null)
            bossController = Undo.AddComponent<BossController>(boss);
        Undo.RecordObject(bossController, "Ligar referências do boss");
        bossController.animator = animator;
        bossController.health = health;
        bossController.shieldDamage = 25;
        bossController.chargeDamage = 40;
        bossController.wakeUpDistance = 16f;
        bossController.agent = agent;
        bossController.player = player.transform;
        bossController.spikePrefab = spikePrefab;
        bossController.corePrefab = nucleoPrefab;
        bossController.guardPrefab = sentinelPrefab;
        bossController.summonPoints = summonPoints;
        EditorUtility.SetDirty(bossController);

        RecriarNavMesh(scene);
        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Boss configurado com vida, animações, prefabs, pontos de invocação e NavMesh atualizado.", boss);
    }

    static Material CriarOuConfigurarMaterial(string path, Color color, bool emissive)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        UnityEngine.Object existingAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
        if (material == null && existingAsset != null)
        {
            Debug.LogError("Já existe um asset incompatível em " + path + ".", existingAsset);
            return null;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("Não foi possível localizar o shader Universal Render Pipeline/Lit.");
            return null;
        }

        if (material == null)
        {
            material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            Undo.RecordObject(material, "Atualizar material do boss");
            material.shader = shader;
        }

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        if (emissive && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 3f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject CriarPrefabSpikeMarker(Material material)
    {
        if (!ValidarDestinoPrefab(SpikeMarkerPrefabPath))
            return null;

        GameObject marker = new GameObject("SpikeMarker");
        GameObject warning = CriarVisualPrimitivo(
            marker.transform,
            PrimitiveType.Cylinder,
            "Warning",
            Vector3.zero,
            new Vector3(1.3f, 0.06f, 1.3f),
            material);
        GameObject spikes = new GameObject("Spikes");
        spikes.transform.SetParent(marker.transform, false);
        CriarSpikes(spikes.transform, material);
        spikes.SetActive(false);

        SpikeMarker spikeMarker = marker.AddComponent<SpikeMarker>();
        spikeMarker.warningVisual = warning;
        spikeMarker.spikeVisual = spikes;

        GameObject prefab = SalvarPrefabTemporario(marker, SpikeMarkerPrefabPath);
        if (prefab == null)
            Debug.LogError("Não foi possível criar o prefab SpikeMarker.");
        return prefab;
    }

    static void CriarSpikes(Transform parent, Material material)
    {
        const int spikeCount = 5;
        for (int i = 0; i < spikeCount; i++)
        {
            float angle = i * Mathf.PI * 2f / spikeCount;
            Vector3 position = new Vector3(Mathf.Cos(angle) * 0.35f, 0.45f, Mathf.Sin(angle) * 0.35f);
            GameObject spike = CriarVisualPrimitivo(
                parent,
                PrimitiveType.Capsule,
                "Spike_" + (i + 1),
                position,
                new Vector3(0.14f, 0.35f, 0.14f),
                material);
            spike.transform.localRotation = Quaternion.Euler(
                Mathf.Sin(angle) * 12f,
                0f,
                -Mathf.Cos(angle) * 12f);
        }
    }

    static GameObject CriarPrefabNucleo(Material material)
    {
        if (!ValidarDestinoPrefab(NucleoPrefabPath))
            return null;

        GameObject nucleo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        nucleo.name = "Nucleo";
        nucleo.transform.localScale = Vector3.one * 0.5f;
        nucleo.GetComponent<Renderer>().sharedMaterial = material;

        GameObject prefab = SalvarPrefabTemporario(nucleo, NucleoPrefabPath);
        if (prefab == null)
            Debug.LogError("Não foi possível criar o prefab Nucleo.");
        return prefab;
    }

    static GameObject CriarVisualPrimitivo(
        Transform parent,
        PrimitiveType primitive,
        string objectName,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject visual = GameObject.CreatePrimitive(primitive);
        visual.name = objectName;
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = localPosition;
        visual.transform.localScale = localScale;
        visual.GetComponent<Renderer>().sharedMaterial = material;

        Collider collider = visual.GetComponent<Collider>();
        if (collider != null)
            UnityEngine.Object.DestroyImmediate(collider);
        return visual;
    }

    static GameObject SalvarPrefabTemporario(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
        UnityEngine.Object.DestroyImmediate(root);
        return success ? prefab : null;
    }

    static bool ValidarDestinoPrefab(string path)
    {
        UnityEngine.Object existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
        if (existing != null && !(existing is GameObject))
        {
            Debug.LogError("Já existe um asset incompatível em " + path + ".", existing);
            return false;
        }

        return true;
    }

    static AnimatorController CriarOuConfigurarAnimatorController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossControllerPath);
        UnityEngine.Object existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(BossControllerPath);
        if (controller == null && existing != null)
        {
            Debug.LogError("Já existe um asset incompatível em " + BossControllerPath + ".", existing);
            return null;
        }

        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(BossControllerPath);
        if (controller == null)
        {
            Debug.LogError("Não foi possível criar " + BossControllerPath + ".");
            return null;
        }

        AnimatorControllerLayer[] layers = controller.layers;
        if (layers.Length == 0)
        {
            controller.AddLayer("Base Layer");
            layers = controller.layers;
        }

        Undo.RegisterCompleteObjectUndo(controller, "Configurar Animator Controller do boss");
        AnimatorStateMachine stateMachine = layers[0].stateMachine;
        AnimatorStateTransition[] anyTransitions = stateMachine.anyStateTransitions;
        for (int i = 0; i < anyTransitions.Length; i++)
            stateMachine.RemoveAnyStateTransition(anyTransitions[i]);

        ChildAnimatorState[] oldStates = stateMachine.states;
        for (int i = 0; i < oldStates.Length; i++)
            stateMachine.RemoveState(oldStates[i].state);

        controller.parameters = new AnimatorControllerParameter[0];
        AnimatorState idleState = stateMachine.AddState("Idle");
        stateMachine.defaultState = idleState;

        for (int i = 0; i < AnimatorTriggers.Length; i++)
        {
            string triggerName = AnimatorTriggers[i];
            controller.AddParameter(triggerName, AnimatorControllerParameterType.Trigger);

            AnimatorState state = stateMachine.AddState(triggerName);
            AnimationClip clip = EncontrarClipe(triggerName);
            if (clip != null)
            {
                state.motion = clip;
            }
            else
            {
                Debug.LogWarning(
                    "Boss.controller: nenhum clipe correspondente a " + triggerName +
                    " foi encontrado; o estado ficará vazio.",
                    controller);
            }

            AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(state);
            transition.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0.05f;
            transition.canTransitionToSelf = false;
        }

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(stateMachine);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static AnimationClip EncontrarClipe(string triggerName)
    {
        string[] assetGuids = AssetDatabase.FindAssets("", new[] { BossCharacterFolder });
        string normalizedTrigger = NormalizarNome(triggerName);
        AnimationClip partialMatch = null;

        for (int i = 0; i < assetGuids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(assetGuids[i]);
            string extension = Path.GetExtension(assetPath);
            if (!string.Equals(extension, ".fbx", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(extension, ".glb", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(extension, ".anim", StringComparison.OrdinalIgnoreCase))
                continue;

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int j = 0; j < assets.Length; j++)
            {
                AnimationClip clip = assets[j] as AnimationClip;
                if (clip == null)
                    continue;

                string normalizedClipName = NormalizarNome(clip.name);
                if (normalizedClipName == normalizedTrigger)
                    return clip;
                if (normalizedClipName.EndsWith(normalizedTrigger, StringComparison.Ordinal) &&
                    partialMatch == null)
                    partialMatch = clip;
            }
        }

        return partialMatch;
    }

    static string NormalizarNome(string value)
    {
        StringBuilder normalized = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (char.IsLetterOrDigit(character))
                normalized.Append(char.ToLowerInvariant(character));
        }

        return normalized.ToString();
    }

    static Transform[] CriarSummonPoints(Scene scene, Transform boss)
    {
        GameObject forge = EncontrarNaCena(scene, ForgeName);
        Transform parent = forge != null ? forge.transform : boss.parent;
        Vector3 right = Vector3.ProjectOnPlane(boss.right, Vector3.up).normalized;
        if (right.sqrMagnitude < 0.001f)
            right = Vector3.right;

        Vector3 center = boss.position;
        Transform first = CriarOuAtualizarSummonPoint(
            scene,
            "SummonPoint_1",
            parent,
            center - right * SummonPointOffset,
            boss.rotation);
        Transform second = CriarOuAtualizarSummonPoint(
            scene,
            "SummonPoint_2",
            parent,
            center + right * SummonPointOffset,
            boss.rotation);

        if (forge == null)
            Debug.LogWarning("Zona3_Forja não foi encontrada; os SummonPoints ficaram junto ao boss.", boss);
        return new[] { first, second };
    }

    static Transform CriarOuAtualizarSummonPoint(
        Scene scene,
        string pointName,
        Transform parent,
        Vector3 position,
        Quaternion rotation)
    {
        GameObject point = EncontrarNaCena(scene, pointName);
        if (point == null)
        {
            point = new GameObject(pointName);
            Undo.RegisterCreatedObjectUndo(point, "Criar " + pointName);
        }

        if (point.transform.parent != parent)
            Undo.SetTransformParent(point.transform, parent, "Agrupar " + pointName);
        Undo.RecordObject(point.transform, "Posicionar " + pointName);
        point.transform.SetPositionAndRotation(position, rotation);
        EditorUtility.SetDirty(point);
        return point.transform;
    }

    static void AjustarCapsuleCollider(GameObject boss, CapsuleCollider capsule)
    {
        Undo.RecordObject(capsule, "Ajustar CapsuleCollider do boss");
        capsule.isTrigger = false;
        capsule.direction = 1;
        capsule.enabled = true;

        Renderer[] renderers = boss.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            capsule.height = 2f;
            capsule.radius = 0.5f;
            capsule.center = Vector3.up;
        }
        else
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            Vector3 min = Vector3.one * float.MaxValue;
            Vector3 max = Vector3.one * float.MinValue;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 worldPoint = bounds.center + new Vector3(
                    (corner & 1) == 0 ? -bounds.extents.x : bounds.extents.x,
                    (corner & 2) == 0 ? -bounds.extents.y : bounds.extents.y,
                    (corner & 4) == 0 ? -bounds.extents.z : bounds.extents.z);
                Vector3 localPoint = boss.transform.InverseTransformPoint(worldPoint);
                min = Vector3.Min(min, localPoint);
                max = Vector3.Max(max, localPoint);
            }

            Vector3 size = max - min;
            capsule.center = (min + max) * 0.5f;
            capsule.height = Mathf.Max(size.y, 0.2f);
            capsule.radius = Mathf.Clamp(
                Mathf.Min(size.x, size.z) * 0.5f,
                0.1f,
                capsule.height * 0.5f);
        }

        EditorUtility.SetDirty(capsule);
    }

    static void RecriarNavMesh(Scene scene)
    {
        GameObject navMeshObject = EncontrarNaCena(scene, NavMeshObjectName);
        if (navMeshObject == null)
        {
            navMeshObject = new GameObject(NavMeshObjectName);
            Undo.RegisterCreatedObjectUndo(navMeshObject, "Criar objeto NavMesh");
        }

        NavMeshSurface surface = navMeshObject.GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = Undo.AddComponent<NavMeshSurface>(navMeshObject);

        Undo.RecordObject(surface, "Refazer NavMesh da cena");
        surface.collectObjects = CollectObjects.All;
        surface.enabled = true;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);
    }

    static bool GarantirPasta(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
            return true;

        string parentFolder = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);
        if (!GarantirPasta(parentFolder))
            return false;

        if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parentFolder, folderName)) &&
            !AssetDatabase.IsValidFolder(folderPath))
        {
            Debug.LogError("Não foi possível criar a pasta " + folderPath + ".");
            return false;
        }

        return true;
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

    static GameObject EncontrarPlayerNaCena(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j].gameObject.CompareTag("Player"))
                    return transforms[j].gameObject;
            }
        }

        return null;
    }
}
