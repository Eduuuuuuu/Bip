using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.AI.Navigation;

public static class Aula3Setup
{
    const string MenuPath = "Bip_project/Aula 3/Gerar NavMesh";
    const string RoutesMenuPath = "Bip_project/Aula 3/Criar Rotas e Sentinelas";
    const string NavMeshObjectName = "NavMesh";
    const string BoxPrefix = "Caixa_";
    const string EnemyTag = "Enemy";
    const string EnemyLayer = "Enemy";
    const string HealthBarSuffix = "_HealthBarCanvas";

    [MenuItem(MenuPath)]
    static void GerarNavMesh()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de gerar o NavMesh.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Gerar NavMesh da cena");

        GameObject navMeshObject = EncontrarNaCena(scene, NavMeshObjectName);
        if (navMeshObject == null)
        {
            navMeshObject = new GameObject(NavMeshObjectName);
            Undo.RegisterCreatedObjectUndo(navMeshObject, "Criar objeto NavMesh");
        }

        NavMeshSurface surface = navMeshObject.GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = Undo.AddComponent<NavMeshSurface>(navMeshObject);

        Undo.RecordObject(surface, "Configurar e gerar NavMesh");
        surface.collectObjects = CollectObjects.All;

        int configuredBoxes = 0;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                GameObject sceneObject = transforms[j].gameObject;
                if (!sceneObject.name.StartsWith(BoxPrefix, StringComparison.Ordinal))
                    continue;

                NavMeshObstacle obstacle = sceneObject.GetComponent<NavMeshObstacle>();
                if (obstacle == null)
                    obstacle = Undo.AddComponent<NavMeshObstacle>(sceneObject);

                Undo.RecordObject(obstacle, "Configurar obstaculo NavMesh");
                obstacle.carving = true;
                EditorUtility.SetDirty(obstacle);
                configuredBoxes++;
            }
        }

        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "NavMesh gerada com Collect Objects: All. Caixas configuradas: " + configuredBoxes + ".",
            navMeshObject);
    }

    [MenuItem(RoutesMenuPath)]
    static void CriarRotasESentinelas()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar as rotas e sentinelas.");
            return;
        }

        GameObject[] selected = Selection.gameObjects;
        GameObject sentinelA = Selection.activeGameObject;
        if (selected == null || selected.Length != 2 || sentinelA == null ||
            (selected[0] != sentinelA && selected[1] != sentinelA))
        {
            Debug.LogError("Selecione exatamente duas sentinelas. O objeto ativo da seleção será Sentinela_A.");
            return;
        }

        GameObject sentinelB = selected[0] == sentinelA ? selected[1] : selected[0];
        if (!PertenceACena(sentinelA, scene) || !PertenceACena(sentinelB, scene))
        {
            Debug.LogError("As duas sentinelas selecionadas precisam pertencer à cena aberta.");
            return;
        }

        if (sentinelA.transform.IsChildOf(sentinelB.transform) ||
            sentinelB.transform.IsChildOf(sentinelA.transform))
        {
            Debug.LogError("Selecione dois objetos independentes, não um objeto e seu filho.");
            return;
        }

        Transform patio = EncontrarPatio(scene);
        if (patio == null)
        {
            Debug.LogError("Não foi encontrado um objeto Zona2_Patio na cena.");
            return;
        }

        int enemyLayer = LayerMask.NameToLayer(EnemyLayer);
        if (enemyLayer < 0)
        {
            Debug.LogError("A layer Enemy não existe no projeto.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar rotas e sentinelas");
        if (!GarantirTagEnemy())
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Transform routeA = CriarOuAjustarRota(scene, patio, "Route_A");
        Transform routeB = CriarOuAjustarRota(scene, patio, "Route_B");
        Transform firstWaypointA = CriarOuAjustarWaypoint(routeA, "WP_A1", new Vector3(-18f, 0.05f, -9f));
        CriarOuAjustarWaypoint(routeA, "WP_A2", new Vector3(-18f, 0.05f, 9f));
        CriarOuAjustarWaypoint(routeA, "WP_A3", new Vector3(-9f, 0.05f, 9f));
        CriarOuAjustarWaypoint(routeA, "WP_A4", new Vector3(-9f, 0.05f, -9f));

        Transform firstWaypointB = CriarOuAjustarWaypoint(routeB, "WP_B1", new Vector3(-4f, 0.05f, -9f));
        CriarOuAjustarWaypoint(routeB, "WP_B2", new Vector3(4f, 0.05f, 0f));
        CriarOuAjustarWaypoint(routeB, "WP_B3", new Vector3(-4f, 0.05f, 9f));

        ConfigurarSentinela(sentinelA, "Sentinela_A", firstWaypointA.position, routeA, enemyLayer);
        ConfigurarSentinela(sentinelB, "Sentinela_B", firstWaypointB.position, routeB, enemyLayer);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.objects = new UnityEngine.Object[] { sentinelA, sentinelB };
        Selection.activeGameObject = sentinelA;
        Debug.Log("Rotas criadas em Zona2_Patio e sentinelas configuradas com 60 de vida.", sentinelA);
    }

    static bool PertenceACena(GameObject gameObject, Scene scene)
    {
        return gameObject != null &&
               !EditorUtility.IsPersistent(gameObject) &&
               gameObject.scene == scene;
    }

    static Transform EncontrarPatio(Scene scene)
    {
        Transform fallback = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                Transform candidate = transforms[j];
                if (candidate.name != "Zona2_Patio")
                    continue;

                if (fallback == null)
                    fallback = candidate;
                if (candidate.Find("Chao_Zona2") != null)
                    return candidate;
            }
        }

        return fallback;
    }

    static Transform CriarOuAjustarRota(Scene scene, Transform patio, string routeName)
    {
        Transform route = patio.Find(routeName);
        if (route == null)
        {
            GameObject existing = EncontrarNaCena(scene, routeName);
            if (existing != null)
                route = existing.transform;
        }

        if (route == null)
        {
            GameObject routeObject = new GameObject(routeName);
            Undo.RegisterCreatedObjectUndo(routeObject, "Criar " + routeName);
            Undo.SetTransformParent(routeObject.transform, patio, "Vincular " + routeName + " ao pátio");
            route = routeObject.transform;
        }
        else if (route.parent != patio)
        {
            Undo.SetTransformParent(route, patio, "Vincular " + routeName + " ao pátio");
        }

        Undo.RecordObject(route, "Posicionar " + routeName);
        route.localPosition = Vector3.zero;
        route.localRotation = Quaternion.identity;
        route.localScale = Vector3.one;
        return route;
    }

    static Transform CriarOuAjustarWaypoint(Transform route, string waypointName, Vector3 localPosition)
    {
        Transform waypoint = route.Find(waypointName);
        if (waypoint == null)
        {
            GameObject waypointObject = new GameObject(waypointName);
            Undo.RegisterCreatedObjectUndo(waypointObject, "Criar " + waypointName);
            Undo.SetTransformParent(waypointObject.transform, route, "Vincular " + waypointName + " à rota");
            waypoint = waypointObject.transform;
        }

        Undo.RecordObject(waypoint, "Posicionar " + waypointName);
        waypoint.localPosition = localPosition;
        waypoint.localRotation = Quaternion.identity;
        waypoint.localScale = Vector3.one;
        return waypoint;
    }

    static void ConfigurarSentinela(
        GameObject sentinel,
        string sentinelName,
        Vector3 position,
        Transform patrolRoute,
        int enemyLayer)
    {
        Undo.RecordObject(sentinel, "Configurar " + sentinelName);
        Undo.RecordObject(sentinel.transform, "Posicionar " + sentinelName);
        sentinel.name = sentinelName;
        sentinel.tag = EnemyTag;
        sentinel.transform.position = position;
        sentinel.transform.rotation = Quaternion.identity;

        Transform[] transforms = sentinel.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Undo.RecordObject(transforms[i].gameObject, "Atribuir layer Enemy");
            transforms[i].gameObject.layer = enemyLayer;
        }

        NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
        if (agent == null)
            agent = Undo.AddComponent<NavMeshAgent>(sentinel);
        Undo.RecordObject(agent, "Configurar NavMeshAgent da sentinela");
        agent.enabled = true;

        Health health = sentinel.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(sentinel);
        Undo.RecordObject(health, "Configurar vida da sentinela");
        health.maxHealth = 60;

        CapsuleCollider collider = sentinel.GetComponent<CapsuleCollider>();
        if (collider == null)
            collider = Undo.AddComponent<CapsuleCollider>(sentinel);
        ConfigurarCollider(sentinel, collider);

        Undo.RecordObject(agent, "Ajustar NavMeshAgent à sentinela");
        agent.height = collider.height;
        agent.radius = collider.radius;
        agent.baseOffset = collider.height * 0.5f - collider.center.y;

        EnemyDeath deathHandler = sentinel.GetComponent<EnemyDeath>();
        if (deathHandler == null)
            deathHandler = Undo.AddComponent<EnemyDeath>(sentinel);
        Undo.RecordObject(deathHandler, "Configurar morte da sentinela");
        deathHandler.enabled = true;

        ConfigurarBarraDeVida(sentinel, health, collider, sentinel.scene);

        SentinelAI previousAI = sentinel.GetComponent<SentinelAI>();
        if (previousAI != null)
        {
            Undo.RecordObject(previousAI, "Desativar IA anterior da sentinela");
            previousAI.enabled = false;
            EditorUtility.SetDirty(previousAI);
        }

        GuardAI guardAI = sentinel.GetComponent<GuardAI>();
        if (guardAI == null)
            guardAI = Undo.AddComponent<GuardAI>(sentinel);
        Undo.RecordObject(guardAI, "Configurar IA da sentinela");
        guardAI.agent = agent;
        guardAI.patrolRoute = patrolRoute;
        guardAI.viewDistance = 12f;
        guardAI.viewAngle = 60f;
        guardAI.eyeHeight = 1.5f;
        guardAI.obstacleMask = Physics.DefaultRaycastLayers;
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0)
            guardAI.obstacleMask.value &= ~(1 << playerLayer);
        guardAI.patrolSpeed = 2f;
        guardAI.chaseSpeed = 4.5f;
        guardAI.suspicionDuration = 1f;
        guardAI.suspicionLostSightDuration = 2f;
        guardAI.chaseLostSightDuration = 4f;
        guardAI.attackEnterRange = 2f;
        guardAI.attackExitRange = 2.5f;
        guardAI.attackDamage = 10;
        guardAI.attackInterval = 1.5f;
        guardAI.enabled = true;

        EditorUtility.SetDirty(sentinel);
        EditorUtility.SetDirty(agent);
        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(collider);
        EditorUtility.SetDirty(deathHandler);
        EditorUtility.SetDirty(guardAI);
    }

    static void ConfigurarCollider(GameObject sentinel, CapsuleCollider collider)
    {
        Undo.RecordObject(collider, "Configurar collider da sentinela");
        collider.isTrigger = false;
        collider.direction = 1;
        collider.enabled = true;

        Renderer[] renderers = sentinel.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            collider.height = 2f;
            collider.radius = 0.5f;
            collider.center = Vector3.up;
            return;
        }

        Bounds bounds = ObterBounds(renderers);
        Vector3 localMin = sentinel.transform.InverseTransformPoint(bounds.min);
        Vector3 localMax = sentinel.transform.InverseTransformPoint(bounds.max);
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
        EditorUtility.SetDirty(collider);
    }

    static void ConfigurarBarraDeVida(
        GameObject sentinel,
        Health health,
        CapsuleCollider collider,
        Scene scene)
    {
        string canvasName = sentinel.name + HealthBarSuffix;
        HealthBar existingHealthBar = EncontrarHealthBarDoAlvo(scene, sentinel.transform);
        Canvas existingCanvas = existingHealthBar != null
            ? existingHealthBar.GetComponentInParent<Canvas>()
            : null;
        GameObject canvasObject = existingCanvas != null
            ? existingCanvas.gameObject
            : EncontrarNaCena(scene, canvasName);
        RectTransform existingSliderRect = existingHealthBar != null
            ? existingHealthBar.followRoot as RectTransform
            : null;
        if (existingSliderRect == null && existingHealthBar != null)
            existingSliderRect = existingHealthBar.transform as RectTransform;

        if (canvasObject == null)
        {
            canvasObject = new GameObject(canvasName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar barra de vida da sentinela");
        }
        else if (canvasObject.transform.parent != null)
        {
            Undo.SetTransformParent(
                canvasObject.transform,
                null,
                "Separar barra da escala da sentinela");
        }

        Undo.RecordObject(canvasObject, "Nomear canvas da barra da sentinela");
        canvasObject.name = canvasName;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
            canvas = Undo.AddComponent<Canvas>(canvasObject);
        Undo.RecordObject(canvas, "Configurar canvas da barra da sentinela");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 20;
        canvas.enabled = true;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
        Undo.RecordObject(scaler, "Configurar escala da barra da sentinela");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        Undo.RecordObject(canvasRect, "Ajustar canvas da barra da sentinela");
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.sizeDelta = Vector2.zero;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;
        canvasRect.localPosition = Vector3.zero;
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one;

        RectTransform sliderRect = existingSliderRect != null
            ? existingSliderRect
            : ObterOuCriarRectFilho(canvasRect, "HealthBar_Slider");
        Undo.RecordObject(sliderRect.gameObject, "Nomear barra da sentinela");
        sliderRect.gameObject.name = "HealthBar_Slider";
        Undo.RecordObject(sliderRect, "Ajustar tamanho da barra da sentinela");
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(120f, 14f);
        sliderRect.anchoredPosition = Vector2.zero;
        sliderRect.localScale = Vector3.one;

        Image background = sliderRect.GetComponent<Image>();
        if (background == null)
            background = Undo.AddComponent<Image>(sliderRect.gameObject);
        Undo.RecordObject(background, "Estilizar fundo da barra da sentinela");
        background.color = new Color(0.04f, 0.04f, 0.04f, 0.9f);
        background.raycastTarget = false;

        RectTransform fillRect = ObterOuCriarRectFilho(sliderRect, "Fill");
        Undo.RecordObject(fillRect, "Ajustar preenchimento da barra da sentinela");
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        Image fill = fillRect.GetComponent<Image>();
        if (fill == null)
            fill = Undo.AddComponent<Image>(fillRect.gameObject);
        Undo.RecordObject(fill, "Estilizar preenchimento da barra da sentinela");
        fill.color = Color.red;
        fill.raycastTarget = false;

        Slider slider = sliderRect.GetComponent<Slider>();
        if (slider == null)
            slider = Undo.AddComponent<Slider>(sliderRect.gameObject);
        Undo.RecordObject(slider, "Ligar slider da sentinela");
        slider.transition = Selectable.Transition.None;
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

        Vector3 colliderTop = sentinel.transform.TransformPoint(
            collider.center + Vector3.up * (collider.height * 0.5f));
        Vector3 followOffset = Vector3.up *
            Mathf.Max(colliderTop.y - sentinel.transform.position.y + 0.15f, 0.5f);
        Undo.RecordObject(healthBar, "Ligar barra ao Health da sentinela");
        healthBar.slider = slider;
        healthBar.faceCamera = false;
        healthBar.followTarget = sentinel.transform;
        healthBar.followRoot = sliderRect;
        healthBar.followOffset = followOffset;
        healthBar.visibleDistance = 12f;
        healthBar.visibilityGroup = visibilityGroup;
        healthBar.SetHealth(health);

        Undo.RecordObject(visibilityGroup, "Configurar visibilidade da barra da sentinela");
        visibilityGroup.alpha = 1f;
        visibilityGroup.interactable = false;
        visibilityGroup.blocksRaycasts = false;

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(scaler);
        EditorUtility.SetDirty(slider);
        EditorUtility.SetDirty(healthBar);
        EditorUtility.SetDirty(visibilityGroup);
    }

    static HealthBar EncontrarHealthBarDoAlvo(Scene scene, Transform target)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            HealthBar[] healthBars = roots[i].GetComponentsInChildren<HealthBar>(true);
            for (int j = 0; j < healthBars.Length; j++)
            {
                if (healthBars[j].followTarget == target)
                    return healthBars[j];
            }
        }

        return null;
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
            Undo.RegisterCreatedObjectUndo(childObject, "Criar " + childName + " da barra");
            Undo.SetTransformParent(childObject.transform, parent, "Vincular " + childName + " da barra");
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

    static bool GarantirTagEnemy()
    {
        const string tagManagerPath = "ProjectSettings/TagManager.asset";
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(tagManagerPath);
        if (assets.Length == 0)
        {
            Debug.LogError("Não foi possível carregar ProjectSettings/TagManager.asset.");
            return false;
        }

        Undo.RecordObject(assets[0], "Criar tag Enemy");
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        if (tags == null)
        {
            Debug.LogError("Não foi possível acessar a lista de tags do projeto.");
            return false;
        }

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == EnemyTag)
                return true;
        }

        int emptyIndex = -1;
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (string.IsNullOrEmpty(tags.GetArrayElementAtIndex(i).stringValue))
            {
                emptyIndex = i;
                break;
            }
        }

        if (emptyIndex < 0)
        {
            emptyIndex = tags.arraySize;
            tags.InsertArrayElementAtIndex(emptyIndex);
        }

        tags.GetArrayElementAtIndex(emptyIndex).stringValue = EnemyTag;
        tagManager.ApplyModifiedProperties();
        EditorUtility.SetDirty(assets[0]);
        return true;
    }

    static GameObject EncontrarNaCena(Scene scene, string objectName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == objectName)
                return roots[i];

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
