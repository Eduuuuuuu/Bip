using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Aula2Setup
{
    const string MenuPath = "Bip_project/Aula 2/Criar Barra de Vida";
    const string DialogueMenuPath = "Bip_project/Aula 2/Criar Falas do Lumen";
    const string DialogueUiMenuPath = "Bip_project/Aula 2/Criar Caixa de Diálogo";
    const string ConfigureLumenMenuPath = "Bip_project/Aula 2/Configurar Lumen";
    const string PrepareCombatMenuPath = "Bip_project/Aula 2/Preparar Combate";
    const string DataFolder = "Assets/_Project/Data";
    const string DialogueAssetPath = DataFolder + "/Lumen_Intro.asset";
    const string CanvasName = "Canvas_BarraDeVida_Bip";
    const string DialoguePanelName = "DialoguePanel";
    const string InteractPromptName = "InteractPromptText";
    const string EnemyLayerName = "Enemy";
    const string LightPulsePrefabPath = "Assets/_Project/Prefabs/LightPulse.prefab";
    const string LightPulseMaterialPath = "Assets/_Project/Materials/LightPulse.mat";
    const string BipAnimatorControllerPath = "Assets/_Project/Art/Characters/Bip.controller";

    [MenuItem(MenuPath)]
    static void CriarBarraDeVida()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar a barra de vida.");
            return;
        }

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        if (players == null || players.Length == 0)
        {
            Debug.LogError("Nenhum objeto com a tag Player foi encontrado na cena.");
            return;
        }

        GameObject bip = EncontrarBip(players);
        if (bip == null)
            bip = players[0];

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar barra de vida do Bip");

        Health health = bip.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(bip);

        Canvas canvas = EncontrarCanvasNaCena();
        if (canvas == null)
            canvas = CriarCanvas();

        Slider slider = CriarOuEncontrarSlider(canvas);
        HealthBar healthBar = slider.gameObject.GetComponent<HealthBar>();
        if (healthBar == null)
            healthBar = Undo.AddComponent<HealthBar>(slider.gameObject);

        Undo.RecordObject(healthBar, "Ligar barra de vida ao Bip");
        healthBar.slider = slider;
        healthBar.SetHealth(health);
        EditorUtility.SetDirty(healthBar);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Barra de vida criada e ligada ao Bip.", bip);
    }

    [MenuItem(DialogueMenuPath)]
    static void CriarFalasDoLumen()
    {
        if (!AssetDatabase.IsValidFolder(DataFolder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                AssetDatabase.CreateFolder("Assets", "_Project");

            AssetDatabase.CreateFolder("Assets/_Project", "Data");
        }

        DialogueData dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(DialogueAssetPath);
        if (dialogue == null)
        {
            dialogue = ScriptableObject.CreateInstance<DialogueData>();
            AssetDatabase.CreateAsset(dialogue, DialogueAssetPath);
        }

        Undo.RecordObject(dialogue, "Criar falas do Arcano Lumen");
        dialogue.speakerName = "Arcano Lumen";
        dialogue.unlocksLightPulse = true;
        dialogue.lines = new List<string>
        {
            "Bip! Você ainda brilha azul.",
            "O Imperador Rubro roubou o Núcleo Aurora.",
            "Leve o Pulso de Luz. Use quando ele baixar a guarda."
        };

        EditorUtility.SetDirty(dialogue);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = dialogue;
        Debug.Log("Dados de diálogo do Arcano Lumen criados em " + DialogueAssetPath + ".", dialogue);
    }

    [MenuItem(DialogueUiMenuPath)]
    static void CriarCaixaDeDialogo()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar a caixa de diálogo.");
            return;
        }

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        GameObject bip = EncontrarBip(players);
        PlayerMovement playerMovement = bip != null ? bip.GetComponent<PlayerMovement>() : null;
        if (playerMovement == null)
        {
            Debug.LogError("O objeto Bip com tag Player e PlayerMovement precisa existir na cena. Configure o Bip antes de criar a caixa.");
            return;
        }

        TMP_FontAsset font = ObterFonteTMP();
        if (font == null)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar caixa de diálogo");

        Canvas canvas = EncontrarCanvasNaCena();
        if (canvas == null)
            canvas = CriarCanvas();
        GarantirEventSystem();

        GameObject panelObject = EncontrarFilho(canvas.transform, DialoguePanelName);
        if (panelObject == null)
        {
            panelObject = new GameObject(DialoguePanelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(panelObject, "Criar painel de diálogo");
            Undo.SetTransformParent(panelObject.transform, canvas.transform, "Vincular painel de diálogo");
        }

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        Undo.RecordObject(panelRect, "Posicionar painel de diálogo");
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.right;
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 36f);
        panelRect.sizeDelta = new Vector2(-120f, 240f);

        Image panelImage = panelObject.GetComponent<Image>();
        if (panelImage == null)
            panelImage = Undo.AddComponent<Image>(panelObject);
        Undo.RecordObject(panelImage, "Estilizar painel de diálogo");
        panelImage.color = new Color(0.04f, 0.05f, 0.08f, 0.9f);
        panelImage.raycastTarget = false;

        TMP_Text nameText = CriarOuEncontrarTexto(panelObject.transform, "NameText", font, 32f);
        RectTransform nameRect = nameText.rectTransform;
        Undo.RecordObject(nameRect, "Posicionar nome do falante");
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = Vector2.one;
        nameRect.pivot = new Vector2(0f, 1f);
        nameRect.anchoredPosition = new Vector2(28f, -22f);
        nameRect.sizeDelta = new Vector2(-56f, 46f);

        TMP_Text lineText = CriarOuEncontrarTexto(panelObject.transform, "LineText", font, 26f);
        RectTransform lineRect = lineText.rectTransform;
        Undo.RecordObject(lineRect, "Posicionar fala do diálogo");
        lineRect.anchorMin = Vector2.zero;
        lineRect.anchorMax = Vector2.one;
        lineRect.offsetMin = new Vector2(28f, 22f);
        lineRect.offsetMax = new Vector2(-28f, -76f);

        DialogueUI dialogueUI = canvas.GetComponentInChildren<DialogueUI>(true);
        if (dialogueUI == null)
        {
            GameObject dialogueObject = new GameObject("DialogueUI", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(dialogueObject, "Criar controlador do diálogo");
            Undo.SetTransformParent(dialogueObject.transform, canvas.transform, "Vincular controlador do diálogo");
            dialogueUI = Undo.AddComponent<DialogueUI>(dialogueObject);
        }

        Undo.RecordObject(dialogueUI, "Ligar referências da caixa de diálogo");
        dialogueUI.dialoguePanel = panelObject;
        dialogueUI.nameText = nameText;
        dialogueUI.lineText = lineText;
        dialogueUI.playerMovement = playerMovement;
        EditorUtility.SetDirty(dialogueUI);

        Undo.RecordObject(panelObject, "Iniciar painel de diálogo fechado");
        panelObject.SetActive(false);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Caixa de diálogo criada e ligada ao Bip.", dialogueUI);
    }

    [MenuItem(ConfigureLumenMenuPath, true)]
    static bool PodeConfigurarLumen()
    {
        GameObject selecionado = Selection.activeGameObject;
        return selecionado != null && !EditorUtility.IsPersistent(selecionado);
    }

    [MenuItem(ConfigureLumenMenuPath)]
    static void ConfigurarLumen()
    {
        GameObject selecionado = Selection.activeGameObject;
        if (selecionado == null || EditorUtility.IsPersistent(selecionado))
        {
            Debug.LogError("Selecione o objeto Arcano Lumen na Hierarchy.");
            return;
        }

        Scene scene = selecionado.scene;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("O objeto selecionado precisa pertencer a uma cena aberta.");
            return;
        }

        DialogueData dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(DialogueAssetPath);
        if (dialogue == null)
        {
            Debug.LogError("O asset Lumen_Intro não existe. Execute primeiro Bip_project/Aula 2/Criar Falas do Lumen.");
            return;
        }

        if (Object.FindAnyObjectByType<DialogueUI>() == null)
        {
            Debug.LogError("A caixa de diálogo não existe na cena. Execute primeiro Bip_project/Aula 2/Criar Caixa de Diálogo.");
            return;
        }

        TMP_FontAsset font = ObterFonteTMP();
        if (font == null)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Arcano Lumen");

        SphereCollider trigger = selecionado.GetComponent<SphereCollider>();
        if (trigger == null)
            trigger = Undo.AddComponent<SphereCollider>(selecionado);
        Undo.RecordObject(trigger, "Configurar trigger do Arcano Lumen");
        trigger.isTrigger = true;
        trigger.radius = 2.5f;
        trigger.center = Vector3.up;

        Rigidbody rigidbody = selecionado.GetComponent<Rigidbody>();
        if (rigidbody == null)
        {
            rigidbody = Undo.AddComponent<Rigidbody>(selecionado);
            Undo.RecordObject(rigidbody, "Manter Arcano Lumen estático");
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
        }

        Canvas canvas = EncontrarCanvasNaCena();
        if (canvas == null)
            canvas = CriarCanvas();
        GarantirEventSystem();

        TMP_Text prompt = CriarOuEncontrarTexto(
            canvas.transform,
            InteractPromptName,
            font,
            30f,
            TextAlignmentOptions.Center);
        Undo.RecordObject(prompt, "Configurar aviso de interação");
        prompt.text = "Pressione E para conversar";
        RectTransform promptRect = prompt.rectTransform;
        Undo.RecordObject(promptRect, "Posicionar aviso de interação");
        promptRect.anchorMin = new Vector2(0.5f, 0f);
        promptRect.anchorMax = new Vector2(0.5f, 0f);
        promptRect.pivot = new Vector2(0.5f, 0f);
        promptRect.anchoredPosition = new Vector2(0f, 70f);
        promptRect.sizeDelta = new Vector2(560f, 60f);

        Undo.RecordObject(prompt.gameObject, "Iniciar aviso de interação desligado");
        prompt.gameObject.SetActive(false);

        Interactable interactable = selecionado.GetComponent<Interactable>();
        if (interactable == null)
            interactable = Undo.AddComponent<Interactable>(selecionado);
        Undo.RecordObject(interactable, "Ligar interação do Arcano Lumen");
        interactable.promptText = prompt;
        interactable.dialogue = dialogue;
        EditorUtility.SetDirty(interactable);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = selecionado;
        Debug.Log("Arcano Lumen configurado com trigger e diálogo.", selecionado);
    }

    [MenuItem(PrepareCombatMenuPath)]
    static void PrepararCombate()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de preparar o combate.");
            return;
        }

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        GameObject bip = EncontrarBip(players);
        if (bip == null)
        {
            Debug.LogError("Nenhum objeto Bip com a tag Player foi encontrado na cena.");
            return;
        }

        Animator animator = bip.GetComponentInChildren<Animator>(true);
        bool damageOnAttackInput = !HasMeleeDamageAnimationEvent(animator);
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Preparar combate do Bip");
        if (!TentarGarantirEnemyLayer(out int enemyLayer))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        GameObject lightPulsePrefab = CriarOuCarregarPrefabLightPulse();
        if (lightPulsePrefab == null ||
            (animator != null && !TentarGarantirAttackTrigger(animator)))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Transform hitPoint = CriarOuAjustarPonto(bip.transform, "HitPoint", new Vector3(0f, 1.2f, 1f));
        Transform firePoint = CriarFirePoint(bip.transform);

        GameObject combatObject = animator != null ? animator.gameObject : bip;
        PlayerCombat combat = combatObject.GetComponent<PlayerCombat>();
        if (combat == null)
            combat = Undo.AddComponent<PlayerCombat>(combatObject);

        Undo.RecordObject(combat, "Ligar referências do combate do Bip");
        combat.animator = animator;
        combat.hitPoint = hitPoint;
        combat.firePoint = firePoint;
        combat.lightPulsePrefab = lightPulsePrefab;
        combat.enemyLayers = 1 << enemyLayer;
        combat.damageOnAttackInput = damageOnAttackInput;
        EditorUtility.SetDirty(combat);

        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = combatObject;
        string attackMode = damageOnAttackInput
            ? "sem animação de ataque configurada: dano corpo a corpo direto ao pressionar Attack"
            : "com Animator: dano sincronizado pelo Animation Event DealMeleeDamage";
        Debug.Log("Combate do Bip preparado (" + attackMode + ") com Pulso de Luz.", combatObject);
    }

    static bool TentarGarantirEnemyLayer(out int enemyLayer)
    {
        enemyLayer = -1;
        const string tagManagerPath = "ProjectSettings/TagManager.asset";
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(tagManagerPath);
        if (assets.Length == 0)
        {
            Debug.LogError("Não foi possível carregar ProjectSettings/TagManager.asset.");
            return false;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (layers == null)
        {
            Debug.LogError("Não foi possível ler as layers do TagManager.");
            return false;
        }

        int emptyLayer = -1;
        for (int i = 8; i < layers.arraySize; i++)
        {
            string layerName = layers.GetArrayElementAtIndex(i).stringValue;
            if (layerName == EnemyLayerName)
            {
                enemyLayer = i;
                return true;
            }

            if (emptyLayer < 0 && string.IsNullOrEmpty(layerName))
                emptyLayer = i;
        }

        if (emptyLayer < 0)
        {
            Debug.LogError("Não há slots de layer livres para criar a layer Enemy.");
            return false;
        }

        Undo.RecordObject(assets[0], "Criar layer Enemy");
        layers.GetArrayElementAtIndex(emptyLayer).stringValue = EnemyLayerName;
        tagManager.ApplyModifiedProperties();
        EditorUtility.SetDirty(assets[0]);
        enemyLayer = emptyLayer;
        return true;
    }

    static bool TentarGarantirAttackTrigger(Animator animator)
    {
        RuntimeAnimatorController runtimeController = animator.runtimeAnimatorController;
        AnimatorController controller = runtimeController as AnimatorController;
        AnimatorOverrideController overrideController = runtimeController as AnimatorOverrideController;
        if (controller == null && overrideController != null)
            controller = overrideController.runtimeAnimatorController as AnimatorController;

        if (controller == null && runtimeController != null)
        {
            Debug.LogError("O Animator do Bip precisa usar um AnimatorController para configurar o trigger Attack.", animator);
            return false;
        }

        if (controller == null)
        {
            if (!GarantirPasta("Assets/_Project/Art/Characters"))
                return false;

            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BipAnimatorControllerPath);
            UnityEngine.Object existingAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(BipAnimatorControllerPath);
            if (controller == null && existingAsset != null)
            {
                Debug.LogError("Já existe um asset incompatível em " + BipAnimatorControllerPath + ".", existingAsset);
                return false;
            }

            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(BipAnimatorControllerPath);
                if (controller == null)
                {
                    Debug.LogError("Não foi possível criar o AnimatorController do Bip.");
                    return false;
                }
            }

            if (animator.runtimeAnimatorController == null)
            {
                Undo.RecordObject(animator, "Atribuir AnimatorController de combate ao Bip");
                animator.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(animator);
            }
        }

        Undo.RecordObject(controller, "Configurar parâmetros do combate no Animator");
        GarantirParametroAnimator(controller, "Speed", AnimatorControllerParameterType.Float);
        GarantirParametroAnimator(controller, "Attack", AnimatorControllerParameterType.Trigger);
        EditorUtility.SetDirty(controller);
        return true;
    }

    static bool HasMeleeDamageAnimationEvent(Animator animator)
    {
        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller == null)
            return false;

        AnimationClip[] clips = controller.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clips[i]);
            for (int j = 0; j < events.Length; j++)
            {
                if (events[j].functionName == nameof(PlayerCombat.DealMeleeDamage))
                    return true;
            }
        }

        return false;
    }

    static void GarantirParametroAnimator(
        AnimatorController controller,
        string parameterName,
        AnimatorControllerParameterType parameterType)
    {
        AnimatorControllerParameter[] parameters = controller.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name != parameterName)
                continue;

            if (parameters[i].type != parameterType)
            {
                controller.RemoveParameter(i);
                controller.AddParameter(parameterName, parameterType);
            }
            return;
        }

        controller.AddParameter(parameterName, parameterType);
    }

    static Transform CriarOuAjustarPonto(Transform parent, string pointName, Vector3 localPosition)
    {
        Transform point = parent.Find(pointName);
        if (point == null)
        {
            GameObject pointObject = new GameObject(pointName);
            Undo.RegisterCreatedObjectUndo(pointObject, "Criar " + pointName + " do Bip");
            Undo.SetTransformParent(pointObject.transform, parent, "Vincular " + pointName + " ao Bip");
            point = pointObject.transform;
        }

        Undo.RecordObject(point, "Posicionar " + pointName + " do Bip");
        point.localPosition = localPosition;
        point.localRotation = Quaternion.identity;
        point.localScale = Vector3.one;
        return point;
    }

    static Transform CriarFirePoint(Transform bip)
    {
        Renderer[] renderers = bip.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return CriarOuAjustarPonto(bip, "FirePoint", new Vector3(0f, 1.2f, 0.5f));

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Vector3 forward = bip.forward;
        Vector3 extents = bounds.extents;
        float forwardExtent =
            Mathf.Abs(forward.x) * extents.x +
            Mathf.Abs(forward.y) * extents.y +
            Mathf.Abs(forward.z) * extents.z;
        Vector3 worldPosition = bounds.center + forward * (forwardExtent + 0.25f);

        Transform point = CriarOuAjustarPonto(bip, "FirePoint", Vector3.zero);
        Undo.RecordObject(point, "Posicionar FirePoint do Bip");
        point.position = worldPosition;
        point.rotation = bip.rotation;
        return point;
    }

    static GameObject CriarOuCarregarPrefabLightPulse()
    {
        if (!GarantirPasta("Assets/_Project/Prefabs") ||
            !GarantirPasta("Assets/_Project/Materials"))
            return null;

        GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LightPulsePrefabPath);
        if (existingPrefab != null)
        {
            SphereCollider sphere = existingPrefab.GetComponent<SphereCollider>();
            if (existingPrefab.GetComponent<LightPulse>() == null ||
                existingPrefab.GetComponent<Rigidbody>() == null ||
                sphere == null || !sphere.isTrigger)
            {
                Debug.LogError("O prefab existente em " + LightPulsePrefabPath + " não está configurado como LightPulse.", existingPrefab);
                return null;
            }

            return existingPrefab;
        }

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(LightPulsePrefabPath) != null)
        {
            Debug.LogError("Já existe um asset incompatível em " + LightPulsePrefabPath + ".");
            return null;
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(LightPulseMaterialPath);
        if (material == null)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(LightPulseMaterialPath) != null)
            {
                Debug.LogError("Já existe um asset incompatível em " + LightPulseMaterialPath + ".");
                return null;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("Não foi possível localizar o shader Universal Render Pipeline/Lit.");
                return null;
            }

            material = new Material(shader);
            Color cyan = new Color(0f, 1f, 1f, 1f);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", cyan);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", cyan * 3f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            AssetDatabase.CreateAsset(material, LightPulseMaterialPath);
        }

        GameObject pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pulse.name = "LightPulse";
        pulse.transform.localScale = Vector3.one * 0.4f;
        pulse.GetComponent<Renderer>().sharedMaterial = material;

        SphereCollider collider = pulse.GetComponent<SphereCollider>();
        collider.isTrigger = true;

        Rigidbody body = pulse.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        pulse.AddComponent<LightPulse>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(pulse, LightPulsePrefabPath, out bool success);
        UnityEngine.Object.DestroyImmediate(pulse);
        if (!success || prefab == null)
        {
            Debug.LogError("Não foi possível salvar o prefab LightPulse em " + LightPulsePrefabPath + ".");
            return null;
        }

        return prefab;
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

    static GameObject EncontrarFilho(Transform parent, string childName)
    {
        Transform[] children = parent.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].name == childName)
                return children[i].gameObject;
        }
        return null;
    }

    static TMP_Text CriarOuEncontrarTexto(
        Transform parent,
        string objectName,
        TMP_FontAsset font,
        float fontSize,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        GameObject textObject = EncontrarFilho(parent, objectName);
        if (textObject == null)
        {
            textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer));
            Undo.RegisterCreatedObjectUndo(textObject, "Criar texto " + objectName);
            Undo.SetTransformParent(textObject.transform, parent, "Vincular texto " + objectName);
        }

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        if (text == null)
            text = Undo.AddComponent<TextMeshProUGUI>(textObject);

        Undo.RecordObject(text, "Configurar texto " + objectName);
        text.font = font;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
        return text;
    }

    static TMP_FontAsset ObterFonteTMP()
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font != null)
            return font;

        TMP_PackageResourceImporter.ImportResources(true, false, false);
        AssetDatabase.Refresh();
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            Debug.LogError("Não foi possível importar os recursos essenciais do TextMeshPro.");

        return font;
    }

    static void GarantirEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Criar EventSystem");
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
            Undo.DestroyObjectImmediate(legacyModule);

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            inputModule = Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);

        EditorUtility.SetDirty(inputModule);
    }

    static GameObject EncontrarBip(GameObject[] players)
    {
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].name == "Bip")
                return players[i];
        }
        return null;
    }

    static Canvas EncontrarCanvasNaCena()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i].gameObject.name == CanvasName)
                return canvases[i];
        }
        return null;
    }

    static Canvas CriarCanvas()
    {
        GameObject canvasObject = new GameObject(
            CanvasName,
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas da barra de vida");

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        GarantirEventSystem();

        return canvas;
    }

    static Slider CriarOuEncontrarSlider(Canvas canvas)
    {
        Slider[] sliders = canvas.GetComponentsInChildren<Slider>(true);
        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i].gameObject.name == "HealthBar_Slider")
            {
                Slider sliderExistente = sliders[i];
                Undo.RecordObject(sliderExistente, "Ajustar margem da barra de vida");

                Image fundoExistente = sliderExistente.GetComponent<Image>();
                if (fundoExistente != null)
                    fundoExistente.color = new Color(0.12f, 0.12f, 0.12f, 1f);

                RectTransform areaExistente = sliderExistente.transform.Find("Fill Area") as RectTransform;
                if (areaExistente != null)
                {
                    Undo.RecordObject(areaExistente, "Ajustar margem lateral da barra de vida");
                    areaExistente.anchorMin = Vector2.zero;
                    areaExistente.anchorMax = Vector2.one;
                    areaExistente.offsetMin = new Vector2(2f, 2f);
                    areaExistente.offsetMax = new Vector2(-2f, -2f);
                }

                RectTransform preenchimentoExistente = sliderExistente.transform.Find("Fill Area/Fill") as RectTransform;
                if (preenchimentoExistente != null)
                {
                    Undo.RecordObject(preenchimentoExistente, "Ajustar preenchimento vermelho");
                    sliderExistente.fillRect = preenchimentoExistente;
                    Image preenchimentoImagem = preenchimentoExistente.GetComponent<Image>();
                    if (preenchimentoImagem != null)
                        preenchimentoImagem.color = new Color(1f, 0f, 0f, 1f);
                }

                sliderExistente.transition = Selectable.Transition.None;
                sliderExistente.minValue = 0f;
                sliderExistente.maxValue = 1f;
                return sliderExistente;
            }
        }

        GameObject sliderObject = new GameObject("HealthBar_Slider",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Slider));
        Undo.RegisterCreatedObjectUndo(sliderObject, "Criar Slider de vida");
        Undo.SetTransformParent(sliderObject.transform, canvas.transform, "Posicionar Slider de vida");

        RectTransform rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(40f, -40f);
        rect.sizeDelta = new Vector2(300f, 28f);

        Image background = sliderObject.GetComponent<Image>();
        background.color = new Color(0.12f, 0.12f, 0.12f, 1f);

        GameObject fillArea = new GameObject("Fill Area",
            typeof(RectTransform),
            typeof(Image));
        Undo.RegisterCreatedObjectUndo(fillArea, "Criar area de preenchimento");
        Undo.SetTransformParent(fillArea.transform, sliderObject.transform, "Vincular area de preenchimento");

        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(2f, 2f);
        fillAreaRect.offsetMax = new Vector2(-2f, -2f);

        GameObject fill = new GameObject("Fill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        Undo.RegisterCreatedObjectUndo(fill, "Criar preenchimento da barra");
        Undo.SetTransformParent(fill.transform, fillArea.transform, "Vincular preenchimento");

        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImage = fill.GetComponent<Image>();
        fillImage.color = new Color(1f, 0f, 0f, 1f);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.fillRect = fillRect;
        slider.targetGraphic = background;

        GameObject handleArea = new GameObject("Handle Area",
            typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(handleArea, "Criar area sem handle");
        Undo.SetTransformParent(handleArea.transform, sliderObject.transform, "Vincular area do handle");
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = Vector2.zero;
        handleAreaRect.offsetMax = Vector2.zero;

        return slider;
    }
}
