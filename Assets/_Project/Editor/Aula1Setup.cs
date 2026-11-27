using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Aula1Setup
{
    const string MenuPath = "Bip_project/Aula 1/Montar Greybox";
    const string ConfigurePlayerMenuPath = "Bip_project/Aula 1/Configurar Bip";
    const string CreateAnimatorMenuPath = "Bip_project/Aula 1/Criar Animator do Bip";
    const string PlazaColliderMenuPath = "Bip_project/Aula 1/Converter Praça Central para Box Collider";
    const string BipAnimatorControllerPath = "Assets/_Project/Art/Characters/Bip.controller";
    const string PlayerTag = "Player";
    const string PlayerLayer = "Player";
    static readonly Color Grey = new Color(0.5f, 0.5f, 0.5f);

    [MenuItem(MenuPath)]
    static void MontarGreybox()
    {
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Montar Greybox da Aula 1");

        GameObject zona1 = CriarZona("Zona1_Vila", Vector3.zero);
        CriarCubo(zona1.transform, "Chao_Zona1", new Vector3(0f, -0.1f, 0f), new Vector3(40f, 0.2f, 40f));
        GameObject pracaCentral = CriarCilindro(zona1.transform, "Praca_Central", new Vector3(0f, 0.05f, 0f), 16f, 0.1f);
        SubstituirCapsulePorBoxCollider(pracaCentral);

        CriarCubo(zona1.transform, "Corredor_Zona2", new Vector3(0f, -0.1f, 30f), new Vector3(6f, 0.2f, 20f));
        CriarCubo(zona1.transform, "Parede_Corredor_Esquerda", new Vector3(-3.15f, 1.25f, 30f), new Vector3(0.3f, 2.5f, 20f));
        CriarCubo(zona1.transform, "Parede_Corredor_Direita", new Vector3(3.15f, 1.25f, 30f), new Vector3(0.3f, 2.5f, 20f));

        GameObject zona2 = CriarZona("Zona2_Patio", new Vector3(0f, 0f, 55f));
        CriarCubo(zona2.transform, "Chao_Zona2", new Vector3(0f, -0.1f, 0f), new Vector3(50f, 0.2f, 30f));
        CriarCubo(zona2.transform, "Muro_Esquerdo", new Vector3(-24.5f, 1.5f, 0f), new Vector3(1f, 3f, 30f));
        CriarCubo(zona2.transform, "Muro_Direito", new Vector3(24.5f, 1.5f, 0f), new Vector3(1f, 3f, 30f));

        CriarMuroComPortao(zona2.transform, "Muro_Entrada", -14.5f, false);
        CriarMuroComPortao(zona2.transform, "Muro_Forja", 14.5f, true);

        float[] caixasEsquerda = { -17f, -10f, -5f, 5f, 10f };
        float[] caixasDireita = { -10f, -5f, 5f, 10f, 17f };
        for (int i = 0; i < 10; i++)
        {
            float x = i < 5 ? caixasEsquerda[i] : caixasDireita[i - 5];
            float z = i < 5 ? -6f : 6f;
            CriarCubo(zona2.transform, "Caixa_" + (i + 1).ToString("00"),
                new Vector3(x, 0.75f, z), Vector3.one * 1.5f);
        }

        GameObject zona3 = CriarZona("Zona3_Forja", new Vector3(0f, 0f, 85f));
        CriarCilindro(zona3.transform, "Arena_Circular", new Vector3(0f, 0.05f, 0f), 30f, 0.1f);
        Vector3[] pilares =
        {
            new Vector3(-10f, 2.5f, -10f),
            new Vector3(-10f, 2.5f, 10f),
            new Vector3(10f, 2.5f, -10f),
            new Vector3(10f, 2.5f, 10f)
        };
        for (int i = 0; i < pilares.Length; i++)
            CriarCubo(zona3.transform, "Pilar_" + (i + 1).ToString("00"), pilares[i], new Vector3(2f, 5f, 2f));

        AjustarLuzDirecional();
        CriarLuzDaForja(zona3.transform);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Greybox da Aula 1 criado na cena aberta.");
    }

    [MenuItem(ConfigurePlayerMenuPath, true)]
    static bool PodeConfigurarBip()
    {
        GameObject selecionado = Selection.activeGameObject;
        return selecionado != null && !EditorUtility.IsPersistent(selecionado);
    }

    [MenuItem(ConfigurePlayerMenuPath)]
    static void ConfigurarBip()
    {
        GameObject selecionado = Selection.activeGameObject;
        if (selecionado == null || EditorUtility.IsPersistent(selecionado))
        {
            Debug.LogError("Selecione um objeto da cena para configurar como Bip.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Bip");

        if (!TentarGarantirTagELayerPlayer(out int playerLayer))
            return;

        Undo.RecordObject(selecionado, "Configurar Bip");
        selecionado.tag = PlayerTag;
        selecionado.layer = playerLayer;

        CharacterController controller = selecionado.GetComponent<CharacterController>();
        if (controller == null)
            controller = Undo.AddComponent<CharacterController>(selecionado);
        Undo.RecordObject(controller, "Ajustar CharacterController do Bip");
        AjustarControllerAoModelo(selecionado.transform, controller);

        PlayerMovement movement = selecionado.GetComponent<PlayerMovement>();
        if (movement == null)
            movement = Undo.AddComponent<PlayerMovement>(selecionado);

        Camera cameraPrincipal = Camera.main;
        if (cameraPrincipal == null)
        {
            Debug.LogError("Nenhuma câmera com a tag MainCamera foi encontrada; o Bip foi configurado sem acompanhamento de câmera.", selecionado);
        }
        else
        {
            PlayerCameraFollow cameraFollow = cameraPrincipal.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
                cameraFollow = Undo.AddComponent<PlayerCameraFollow>(cameraPrincipal.gameObject);

            Undo.RecordObject(cameraFollow, "Configurar acompanhamento da câmera");
            cameraFollow.target = selecionado.transform;
            cameraFollow.distanceMultiplier = 1.5f;
            cameraFollow.minDistance = 2f;
            cameraFollow.shoulderOffset = 0.18f;
            cameraFollow.verticalOffset = 0.35f;
            cameraFollow.focusHeightRatio = 0.56f;
            cameraFollow.initialPitch = 6f;
            cameraFollow.mouseSensitivity = 0.15f;
            EditorUtility.SetDirty(cameraFollow);

            Undo.RecordObject(movement, "Associar câmera ao movimento do Bip");
            movement.cam = cameraPrincipal;
            EditorUtility.SetDirty(movement);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(selecionado.scene);
        Debug.Log("Bip configurado: tag e layer Player, CharacterController, PlayerMovement e câmera de acompanhamento.", selecionado);
    }

    [MenuItem(PlazaColliderMenuPath, true)]
    static bool PodeConverterColisorDaPraca()
    {
        GameObject selecionado = Selection.activeGameObject;
        return selecionado != null
            && selecionado.name == "Praca_Central"
            && selecionado.GetComponent<CapsuleCollider>() != null;
    }

    [MenuItem(PlazaColliderMenuPath)]
    static void ConverterColisorDaPraca()
    {
        GameObject selecionado = Selection.activeGameObject;
        if (selecionado == null || selecionado.name != "Praca_Central")
        {
            Debug.LogError("Selecione o objeto Praca_Central na Hierarchy.");
            return;
        }

        if (selecionado.GetComponent<CapsuleCollider>() == null)
        {
            Debug.LogWarning("Praca_Central não possui CapsuleCollider para substituir.", selecionado);
            return;
        }

        Undo.SetCurrentGroupName("Converter colisor da Praça Central");
        SubstituirCapsulePorBoxCollider(selecionado);
        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        EditorSceneManager.MarkSceneDirty(selecionado.scene);
        Debug.Log("CapsuleCollider da Praca_Central substituído por BoxCollider.", selecionado);
    }

    static BoxCollider SubstituirCapsulePorBoxCollider(GameObject objeto)
    {
        CapsuleCollider capsule = objeto.GetComponent<CapsuleCollider>();
        if (capsule == null)
            return objeto.GetComponent<BoxCollider>();

        Undo.RecordObject(capsule, "Substituir CapsuleCollider da Praça Central");
        BoxCollider box = Undo.AddComponent<BoxCollider>(objeto);
        Undo.RecordObject(box, "Configurar BoxCollider da Praça Central");

        float diameter = capsule.radius * 2f;
        Vector3 size = Vector3.one * diameter;
        if (capsule.direction == 0)
            size.x = Mathf.Max(capsule.height, diameter);
        else if (capsule.direction == 1)
            size.y = Mathf.Max(capsule.height, diameter);
        else
            size.z = Mathf.Max(capsule.height, diameter);

        box.center = capsule.center;
        box.size = size;
        box.sharedMaterial = capsule.sharedMaterial;
        box.isTrigger = capsule.isTrigger;
        box.enabled = capsule.enabled;
        box.contactOffset = capsule.contactOffset;
        Undo.DestroyObjectImmediate(capsule);
        return box;
    }

    [MenuItem(CreateAnimatorMenuPath, true)]
    static bool PodeCriarAnimatorDoBip()
    {
        GameObject selecionado = Selection.activeGameObject;
        return selecionado != null && !EditorUtility.IsPersistent(selecionado);
    }

    [MenuItem(CreateAnimatorMenuPath)]
    static void CriarAnimatorDoBip()
    {
        GameObject selecionado = Selection.activeGameObject;
        if (selecionado == null || EditorUtility.IsPersistent(selecionado))
        {
            Debug.LogError("Selecione o Bip na cena para criar e atribuir o Animator.");
            return;
        }

        Animator animator = selecionado.GetComponent<Animator>();
        if (animator == null)
            animator = selecionado.GetComponentInChildren<Animator>(true);

        PlayerMovement movement = selecionado.GetComponent<PlayerMovement>();
        if (animator == null || movement == null)
        {
            Debug.LogError("O objeto selecionado precisa ter um PlayerMovement e um Animator nele ou em um filho.", selecionado);
            return;
        }

        string controllerFolder = Path.GetDirectoryName(BipAnimatorControllerPath).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(controllerFolder))
        {
            Debug.LogError("A pasta do controller não existe: " + controllerFolder);
            return;
        }

        List<string> fbxPaths = EncontrarFbxDoBip();
        AnimationClip idleClip = EncontrarClip(fbxPaths, "idle", "parado", "parada", "descanso", "descansando", "ocioso", "inativo");
        AnimationClip walkClip = EncontrarClip(fbxPaths, "walk", "andar", "andando", "caminhar", "caminhada");
        AnimationClip runClip = EncontrarClip(fbxPaths, "run", "correr", "correndo", "corrida");

        AvisarClipAusente(idleClip, "Idle", 0f, fbxPaths);
        AvisarClipAusente(walkClip, "Andar", 0.5f, fbxPaths);
        AvisarClipAusente(runClip, "Correr", 1f, fbxPaths);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BipAnimatorControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(BipAnimatorControllerPath);

        Undo.RecordObject(controller, "Configurar Animator do Bip");
        GarantirParametroSpeed(controller);

        AnimatorControllerLayer[] layers = controller.layers;
        if (layers.Length == 0 || layers[0].stateMachine == null)
        {
            Debug.LogError("O controller não possui uma State Machine válida.", controller);
            return;
        }

        AnimatorStateMachine stateMachine = layers[0].stateMachine;
        Undo.RecordObject(stateMachine, "Configurar Blend Tree do Bip");
        BlendTree blendTree = EncontrarOuCriarBlendTree(BipAnimatorControllerPath, controller);
        Undo.RecordObject(blendTree, "Configurar Blend Tree do Bip");
        blendTree.blendType = BlendTreeType.Simple1D;
        blendTree.blendParameter = "Speed";
        blendTree.useAutomaticThresholds = false;
        blendTree.children = new[]
        {
            CriarFilhoBlendTree(idleClip, 0f),
            CriarFilhoBlendTree(walkClip, 0.5f),
            CriarFilhoBlendTree(runClip, 1f)
        };

        AnimatorState locomotionState = EncontrarEstado(stateMachine, "Locomocao");
        if (locomotionState == null)
        {
            ChildAnimatorState[] states = stateMachine.states;
            if (states.Length == 1 && states[0].state == stateMachine.defaultState
                && states[0].state.name == "New State")
            {
                locomotionState = states[0].state;
                locomotionState.name = "Locomocao";
            }
            else
            {
                locomotionState = stateMachine.AddState("Locomocao");
            }
        }

        Undo.RecordObject(locomotionState, "Configurar Blend Tree do Bip");
        locomotionState.motion = blendTree;
        stateMachine.defaultState = locomotionState;

        EditorUtility.SetDirty(blendTree);
        EditorUtility.SetDirty(stateMachine);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        Undo.RecordObject(animator, "Atribuir Animator Controller do Bip");
        animator.runtimeAnimatorController = controller;
        Undo.RecordObject(movement, "Associar Animator ao movimento do Bip");
        movement.animator = animator;
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(movement);

        EditorSceneManager.MarkSceneDirty(selecionado.scene);
        Debug.Log("Animator do Bip criado/configurado e atribuído ao personagem.", selecionado);
    }

    static List<string> EncontrarFbxDoBip()
    {
        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets" });
        List<string> paths = new List<string>();
        for (int i = 0; i < modelGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(modelGuids[i]);
            if (string.Equals(Path.GetExtension(path), ".fbx", StringComparison.OrdinalIgnoreCase)
                && path.IndexOf("Bip", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                paths.Add(path);
            }
        }

        paths.Sort(StringComparer.OrdinalIgnoreCase);
        if (paths.Count == 0)
            Debug.LogWarning("Nenhum FBX do Bip foi encontrado em Assets; as animações sem clipe permanecerão vazias.");

        return paths;
    }

    static AnimationClip EncontrarClip(List<string> fbxPaths, params string[] variacoes)
    {
        for (int i = 0; i < fbxPaths.Count; i++)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPaths[i]);
            for (int assetIndex = 0; assetIndex < assets.Length; assetIndex++)
            {
                AnimationClip clip = assets[assetIndex] as AnimationClip;
                if (clip == null)
                    continue;

                for (int variationIndex = 0; variationIndex < variacoes.Length; variationIndex++)
                {
                    if (clip.name.IndexOf(variacoes[variationIndex], StringComparison.OrdinalIgnoreCase) >= 0)
                        return clip;
                }
            }
        }

        return null;
    }

    static void AvisarClipAusente(AnimationClip clip, string nome, float threshold, List<string> fbxPaths)
    {
        if (clip != null)
            return;

        string origem = fbxPaths.Count == 0 ? "Nenhum FBX do Bip foi localizado" : "Clipe não encontrado nos FBXs do Bip";
        Debug.LogWarning(origem + ": " + nome + " (Speed " + threshold + ") ficará vazio.");
    }

    static void GarantirParametroSpeed(AnimatorController controller)
    {
        AnimatorControllerParameter[] parameters = controller.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name != "Speed")
                continue;

            if (parameters[i].type != AnimatorControllerParameterType.Float)
            {
                controller.RemoveParameter(i);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            }

            return;
        }

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
    }

    static BlendTree EncontrarOuCriarBlendTree(string controllerPath, AnimatorController controller)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(controllerPath);
        for (int i = 0; i < assets.Length; i++)
        {
            BlendTree existingTree = assets[i] as BlendTree;
            if (existingTree != null && existingTree.name == "Bip_Locomocao")
                return existingTree;
        }

        BlendTree blendTree = new BlendTree { name = "Bip_Locomocao" };
        AssetDatabase.AddObjectToAsset(blendTree, controller);
        return blendTree;
    }

    static ChildMotion CriarFilhoBlendTree(AnimationClip clip, float threshold)
    {
        return new ChildMotion
        {
            motion = clip,
            threshold = threshold,
            timeScale = 1f,
            cycleOffset = 0f,
            mirror = false
        };
    }

    static AnimatorState EncontrarEstado(AnimatorStateMachine stateMachine, string nome)
    {
        ChildAnimatorState[] states = stateMachine.states;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state.name == nome)
                return states[i].state;
        }

        return null;
    }

    static bool TentarGarantirTagELayerPlayer(out int playerLayer)
    {
        playerLayer = -1;
        const string tagManagerPath = "ProjectSettings/TagManager.asset";
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(tagManagerPath);
        if (assets.Length == 0)
        {
            Debug.LogError("Não foi possível carregar ProjectSettings/TagManager.asset.");
            return false;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (tags == null || layers == null)
        {
            Debug.LogError("Não foi possível ler tags e layers do TagManager.");
            return false;
        }

        bool tagExists = false;
        for (int i = 0; i < tags.arraySize; i++)
            tagExists |= tags.GetArrayElementAtIndex(i).stringValue == PlayerTag;

        int emptyLayer = -1;
        for (int i = 8; i < layers.arraySize; i++)
        {
            string layerName = layers.GetArrayElementAtIndex(i).stringValue;
            if (layerName == PlayerLayer)
            {
                playerLayer = i;
                break;
            }

            if (emptyLayer < 0 && string.IsNullOrEmpty(layerName))
                emptyLayer = i;
        }

        if (playerLayer < 0 && emptyLayer < 0)
        {
            Debug.LogError("Não há slots de layer livres para criar a layer Player.");
            return false;
        }

        if (!tagExists || playerLayer < 0)
        {
            Undo.RecordObject(assets[0], "Criar tag e layer Player");
            if (!tagExists)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = PlayerTag;
            }

            if (playerLayer < 0)
            {
                playerLayer = emptyLayer;
                layers.GetArrayElementAtIndex(playerLayer).stringValue = PlayerLayer;
            }

            tagManager.ApplyModifiedProperties();
            EditorUtility.SetDirty(assets[0]);
        }

        return true;
    }

    static void AjustarControllerAoModelo(Transform modelo, CharacterController controller)
    {
        Renderer[] renderers = modelo.GetComponentsInChildren<Renderer>(true);
        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        bool encontrouRenderer = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds bounds = renderers[i].bounds;
            Vector3 extents = bounds.extents;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 worldPoint = bounds.center + new Vector3(
                    (corner & 1) == 0 ? -extents.x : extents.x,
                    (corner & 2) == 0 ? -extents.y : extents.y,
                    (corner & 4) == 0 ? -extents.z : extents.z);
                Vector3 localPoint = modelo.InverseTransformPoint(worldPoint);
                min = Vector3.Min(min, localPoint);
                max = Vector3.Max(max, localPoint);
                encontrouRenderer = true;
            }
        }

        if (!encontrouRenderer)
        {
            min = new Vector3(-0.4f, 0f, -0.4f);
            max = new Vector3(0.4f, 1.8f, 0.4f);
        }

        Vector3 size = max - min;
        float height = Mathf.Max(size.y, 0.2f);
        float radius = Mathf.Max(0.05f, Mathf.Min(Mathf.Max(size.x, size.z) * 0.5f, height * 0.49f));
        controller.center = (min + max) * 0.5f;
        controller.height = height;
        controller.radius = radius;
    }

    static GameObject CriarZona(string nome, Vector3 posicao)
    {
        GameObject zona = new GameObject(nome);
        Undo.RegisterCreatedObjectUndo(zona, "Criar " + nome);
        zona.transform.position = posicao;
        return zona;
    }

    static GameObject CriarCubo(Transform pai, string nome, Vector3 posicao, Vector3 escala)
    {
        return CriarPrimitivo(pai, nome, PrimitiveType.Cube, posicao, escala);
    }

    static GameObject CriarCilindro(Transform pai, string nome, Vector3 posicao, float diametro, float altura)
    {
        return CriarPrimitivo(pai, nome, PrimitiveType.Cylinder, posicao,
            new Vector3(diametro, altura * 0.5f, diametro));
    }

    static GameObject CriarPrimitivo(Transform pai, string nome, PrimitiveType tipo, Vector3 posicao, Vector3 escala)
    {
        GameObject objeto = GameObject.CreatePrimitive(tipo);
        Undo.RegisterCreatedObjectUndo(objeto, "Criar " + nome);
        Undo.SetTransformParent(objeto.transform, pai, "Agrupar " + nome);
        objeto.name = nome;
        objeto.transform.localPosition = posicao;
        objeto.transform.localRotation = Quaternion.identity;
        objeto.transform.localScale = escala;

        MaterialPropertyBlock propriedades = new MaterialPropertyBlock();
        propriedades.SetColor("_BaseColor", Grey);
        propriedades.SetColor("_Color", Grey);
        objeto.GetComponent<Renderer>().SetPropertyBlock(propriedades);
        return objeto;
    }

    static void CriarMuroComPortao(Transform pai, string nome, float z, bool criarLintel)
    {
        CriarCubo(pai, nome + "_Esquerda", new Vector3(-14f, 1.5f, z), new Vector3(22f, 3f, 1f));
        CriarCubo(pai, nome + "_Direita", new Vector3(14f, 1.5f, z), new Vector3(22f, 3f, 1f));
        if (criarLintel)
            CriarCubo(pai, "Lintel_Portao_Forja", new Vector3(0f, 2.8f, z), new Vector3(6f, 0.4f, 1f));
    }

    static void AjustarLuzDirecional()
    {
        Light[] luzes = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        Light luzDirecional = null;
        for (int i = 0; i < luzes.Length; i++)
        {
            if (luzes[i].type == LightType.Directional)
            {
                luzDirecional = luzes[i];
                break;
            }
        }

        if (luzDirecional == null)
        {
            GameObject objeto = new GameObject("Directional Light");
            Undo.RegisterCreatedObjectUndo(objeto, "Criar luz direcional");
            luzDirecional = Undo.AddComponent<Light>(objeto);
            luzDirecional.type = LightType.Directional;
            objeto.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        Undo.RecordObject(luzDirecional, "Ajustar luz direcional");
        luzDirecional.color = new Color(0.75f, 0.85f, 1f);
        EditorUtility.SetDirty(luzDirecional);
    }

    static void CriarLuzDaForja(Transform forja)
    {
        GameObject objeto = new GameObject("Luz_Vermelha_Forja");
        Undo.RegisterCreatedObjectUndo(objeto, "Criar luz vermelha da Forja");
        Undo.SetTransformParent(objeto.transform, forja, "Agrupar luz da Forja");
        objeto.transform.localPosition = new Vector3(0f, 4f, 0f);

        Light luz = Undo.AddComponent<Light>(objeto);
        luz.type = LightType.Point;
        luz.color = Color.red;
        luz.intensity = 5f;
        luz.range = 20f;
    }
}
