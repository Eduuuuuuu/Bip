using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class Aula4BossGateSetup
{
    const string MenuPath = "Bip_project/Aula 4/Criar Portão do Corredor do Boss";
    const string CorridorName = "Corredor_Boss";
    const string GateName = "Portao_Corredor_Boss";
    const string MetalMaterialPath = "Assets/_Project/Materials/BossGateMetal.mat";
    const string RedMaterialPath = "Assets/_Project/Materials/BossSpikeRed.mat";
    const string CyanMaterialPath = "Assets/_Project/Materials/BossNucleoCyan.mat";
    const float GateDepth = 0.45f;
    static readonly string[] SentinelNames =
    {
        "Sentinela_A",
        "Sentinela_B",
        "Sentinela_C",
        "Sentinela_D"
    };

    [MenuItem(MenuPath, true)]
    static bool PodeCriarPortao()
    {
        Scene scene = SceneManager.GetActiveScene();
        return !EditorApplication.isPlaying &&
            EncontrarNaCena(scene, CorridorName) != null &&
            EncontrarPlayerNaCena(scene) != null &&
            TryEncontrarSentinelas(scene, out _);
    }

    [MenuItem(MenuPath)]
    static void CriarPortao()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlaying)
        {
            Debug.LogError("Abra a cena do corredor e saia do Play Mode antes de criar o portão.");
            return;
        }

        GameObject corridor = EncontrarNaCena(scene, CorridorName);
        GameObject player = EncontrarPlayerNaCena(scene);
        if (corridor == null || player == null ||
            !TryEncontrarSentinelas(scene, out Health[] sentinels))
        {
            Debug.LogError("A cena precisa conter Corredor_Boss, o Player e Health nos objetos Sentinela_A/B/C/D.");
            return;
        }

        if (!TryGetCorridorBounds(corridor, out Bounds corridorBounds))
        {
            Debug.LogError("Corredor_Boss precisa ter Renderer ou Collider para dimensionar o portão.", corridor);
            return;
        }

        Material metalMaterial = ObterMaterialMetal();
        if (metalMaterial == null)
            return;
        Material redMaterial = AssetDatabase.LoadAssetAtPath<Material>(RedMaterialPath);
        Material cyanMaterial = AssetDatabase.LoadAssetAtPath<Material>(CyanMaterialPath);

        Vector3 corridorRight = Vector3.ProjectOnPlane(corridor.transform.right, Vector3.up).normalized;
        Vector3 corridorForward = Vector3.ProjectOnPlane(corridor.transform.forward, Vector3.up).normalized;
        if (corridorRight.sqrMagnitude < 0.001f || corridorForward.sqrMagnitude < 0.001f)
        {
            Debug.LogError("Não foi possível determinar a orientação horizontal de Corredor_Boss.", corridor);
            return;
        }

        Vector3 lengthAxis = GetProjectedSize(corridorBounds, corridorRight) >=
            GetProjectedSize(corridorBounds, corridorForward)
            ? corridorRight
            : corridorForward;
        Vector3 widthAxis = Vector3.Cross(Vector3.up, lengthAxis).normalized;

        float centerAlongLength = Vector3.Dot(corridorBounds.center, lengthAxis);
        float halfLength = GetProjectedSize(corridorBounds, lengthAxis) * 0.5f;
        float minAlongLength = centerAlongLength - halfLength;
        float maxAlongLength = centerAlongLength + halfLength;
        float playerAlongLength = Vector3.Dot(player.transform.position, lengthAxis);
        bool startAtMin = Mathf.Abs(playerAlongLength - minAlongLength) <=
            Mathf.Abs(playerAlongLength - maxAlongLength);
        float gateAlongLength = startAtMin
            ? minAlongLength + GateDepth * 0.5f
            : maxAlongLength - GateDepth * 0.5f;

        float gateWidth = Mathf.Max(2.5f, GetProjectedSize(corridorBounds, widthAxis) - 0.25f);
        float gateHeight = Mathf.Clamp(corridorBounds.size.y * 0.9f, 3f, 8f);
        Vector3 gatePosition = corridorBounds.center +
            lengthAxis * (gateAlongLength - centerAlongLength);
        gatePosition.y = corridorBounds.min.y + gateHeight * 0.5f + 0.03f;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar portão do corredor do boss");

        GameObject gate = EncontrarNaCena(scene, GateName);
        if (gate == null)
        {
            gate = new GameObject(GateName);
            Undo.RegisterCreatedObjectUndo(gate, "Criar portão do corredor do boss");
        }

        Undo.RecordObject(gate.transform, "Posicionar portão do boss");
        gate.transform.SetPositionAndRotation(
            gatePosition,
            Quaternion.LookRotation(lengthAxis, Vector3.up));
        gate.transform.localScale = Vector3.one;

        CriarEstruturaDoPortao(gate.transform, gateWidth, gateHeight, metalMaterial, redMaterial, cyanMaterial);
        ConfigurarObstaculoNavMesh(gate, gateWidth, gateHeight);
        ConfigurarControladorPortao(gate, sentinels);

        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = gate;
        Debug.Log("Portão fechado criado no início de Corredor_Boss.", gate);
    }

    static void ConfigurarControladorPortao(GameObject gate, Health[] sentinels)
    {
        BossGateController gateController = gate.GetComponent<BossGateController>();
        if (gateController == null)
            gateController = Undo.AddComponent<BossGateController>(gate);

        Undo.RecordObject(gateController, "Ligar portão às quatro sentinelas");
        gateController.sentinels = sentinels;
        EditorUtility.SetDirty(gateController);
    }

    static void ConfigurarObstaculoNavMesh(GameObject gate, float width, float height)
    {
        NavMeshObstacle obstacle = gate.GetComponent<NavMeshObstacle>();
        if (obstacle == null)
            obstacle = Undo.AddComponent<NavMeshObstacle>(gate);

        Undo.RecordObject(obstacle, "Bloquear NavMesh com o portão");
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = new Vector3(0f, height * 0.5f, 0f);
        obstacle.size = new Vector3(width, height, GateDepth);
        obstacle.carving = true;
        obstacle.enabled = true;
        EditorUtility.SetDirty(obstacle);
    }

    static void CriarEstruturaDoPortao(
        Transform parent,
        float width,
        float height,
        Material metalMaterial,
        Material redMaterial,
        Material cyanMaterial)
    {
        float postWidth = Mathf.Clamp(width * 0.06f, 0.22f, 0.45f);
        float halfWidth = width * 0.5f;
        Vector3 postSize = new Vector3(postWidth, height, GateDepth);
        CriarCubo(parent, "Pilar_Esquerdo", new Vector3(-halfWidth + postWidth * 0.5f, height * 0.5f, 0f), postSize, metalMaterial);
        CriarCubo(parent, "Pilar_Direito", new Vector3(halfWidth - postWidth * 0.5f, height * 0.5f, 0f), postSize, metalMaterial);
        CriarCubo(parent, "Travessa_Superior", new Vector3(0f, height - postWidth * 0.5f, 0f), new Vector3(width, postWidth, GateDepth), metalMaterial);
        CriarCubo(parent, "Travessa_Inferior", new Vector3(0f, postWidth * 0.5f, 0f), new Vector3(width, postWidth, GateDepth), metalMaterial);
        CriarCubo(parent, "Travessa_Central", new Vector3(0f, height * 0.52f, 0f), new Vector3(width - postWidth, postWidth * 0.65f, GateDepth), redMaterial != null ? redMaterial : metalMaterial);

        float innerWidth = width - postWidth * 2f;
        int barCount = Mathf.Max(3, Mathf.CeilToInt(innerWidth / 0.65f));
        float barWidth = Mathf.Clamp(width * 0.025f, 0.08f, 0.15f);
        float barHeight = height - postWidth * 2f;
        for (int i = 1; i <= barCount; i++)
        {
            float x = -innerWidth * 0.5f + innerWidth * i / (barCount + 1f);
            CriarCubo(
                parent,
                "Barra_Vertical_" + i,
                new Vector3(x, height * 0.5f, 0f),
                new Vector3(barWidth, barHeight, GateDepth * 0.7f),
                metalMaterial);
        }

        CriarCubo(
            parent,
            "Emblema_Central",
            new Vector3(0f, height * 0.74f, 0f),
            new Vector3(postWidth * 1.4f, postWidth * 1.4f, GateDepth * 1.15f),
            cyanMaterial != null ? cyanMaterial : metalMaterial);
    }

    static GameObject CriarCubo(
        Transform parent,
        string objectName,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        Transform child = parent.Find(objectName);
        GameObject cube;
        if (child == null)
        {
            cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = objectName;
            Undo.RegisterCreatedObjectUndo(cube, "Criar peça do portão");
            Undo.SetTransformParent(cube.transform, parent, "Adicionar peça ao portão");
        }
        else
        {
            cube = child.gameObject;
        }

        Undo.RecordObject(cube.transform, "Ajustar peça do portão");
        cube.transform.localPosition = localPosition;
        cube.transform.localRotation = Quaternion.identity;
        cube.transform.localScale = localScale;

        BoxCollider boxCollider = cube.GetComponent<BoxCollider>();
        if (boxCollider == null)
            boxCollider = Undo.AddComponent<BoxCollider>(cube);
        Undo.RecordObject(boxCollider, "Configurar colisão do portão");
        boxCollider.isTrigger = false;
        boxCollider.enabled = true;

        MeshRenderer meshRenderer = cube.GetComponent<MeshRenderer>();
        if (meshRenderer == null)
        {
            Debug.LogError("Uma peça do portão perdeu seu MeshRenderer.", cube);
            return cube;
        }

        Undo.RecordObject(meshRenderer, "Aplicar material ao portão");
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        EditorUtility.SetDirty(meshRenderer);
        return cube;
    }

    static Material ObterMaterialMetal()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MetalMaterialPath);
        if (material != null)
            return material;

        UnityEngine.Object existingAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MetalMaterialPath);
        if (existingAsset != null)
        {
            Debug.LogError("Já existe um asset incompatível em " + MetalMaterialPath + ".", existingAsset);
            return null;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("Não foi possível localizar o shader Universal Render Pipeline/Lit.");
            return null;
        }

        material = new Material(shader)
        {
            name = "BossGateMetal"
        };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", new Color(0.075f, 0.09f, 0.11f, 1f));
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0.82f);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.48f);
        AssetDatabase.CreateAsset(material, MetalMaterialPath);
        EditorUtility.SetDirty(material);
        return material;
    }

    static bool TryGetCorridorBounds(GameObject corridor, out Bounds bounds)
    {
        Renderer[] renderers = corridor.GetComponentsInChildren<Renderer>(true);
        Collider[] colliders = corridor.GetComponentsInChildren<Collider>(true);
        bool found = false;
        bounds = default;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            if (!found)
            {
                bounds = renderers[i].bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null)
                continue;

            if (!found)
            {
                bounds = colliders[i].bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(colliders[i].bounds);
            }
        }

        return found && bounds.size.y > 0.1f;
    }

    static float GetProjectedSize(Bounds bounds, Vector3 axis)
    {
        Vector3 extents = bounds.extents;
        return 2f * (
            Mathf.Abs(axis.x) * extents.x +
            Mathf.Abs(axis.y) * extents.y +
            Mathf.Abs(axis.z) * extents.z);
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

    static bool TryEncontrarSentinelas(Scene scene, out Health[] sentinels)
    {
        sentinels = new Health[SentinelNames.Length];
        if (!scene.IsValid() || !scene.isLoaded)
            return false;

        for (int i = 0; i < SentinelNames.Length; i++)
        {
            GameObject sentinel = EncontrarNaCena(scene, SentinelNames[i]);
            if (sentinel == null)
                return false;

            sentinels[i] = sentinel.GetComponent<Health>();
            if (sentinels[i] == null)
                return false;
        }

        return true;
    }

    static GameObject EncontrarNaCena(Scene scene, string objectName)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return null;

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
