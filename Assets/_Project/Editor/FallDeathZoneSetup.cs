using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FallDeathZoneSetup
{
    const string MenuPath = "Bip_project/Mundo/Criar Zona de Morte por Queda";
    const string ZoneName = "ZonaMortePorQueda";
    const float FallDepth = 20f;
    const float ZoneHeight = 10f;
    const float HorizontalMargin = 100f;

    [MenuItem(MenuPath)]
    static void CriarZonaDeMorte()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar a zona de morte por queda.");
            return;
        }

        if (!TentarObterLimitesDaCena(scene, out Bounds mapBounds))
        {
            Debug.LogError("Não foi possível encontrar renderers ou colliders do mapa na cena.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar zona de morte por queda");

        GameObject zone = EncontrarNaCena(scene, ZoneName);
        if (zone == null)
        {
            zone = new GameObject(ZoneName);
            Undo.RegisterCreatedObjectUndo(zone, "Criar zona de morte por queda");
        }
        else if (zone.transform.parent != null)
        {
            Undo.SetTransformParent(zone.transform, null, "Separar zona de morte do mapa");
        }

        Undo.RecordObject(zone.transform, "Posicionar zona de morte");
        float top = mapBounds.min.y - FallDepth;
        zone.transform.SetPositionAndRotation(
            new Vector3(mapBounds.center.x, top - ZoneHeight * 0.5f, mapBounds.center.z),
            Quaternion.identity);
        zone.transform.localScale = Vector3.one;

        BoxCollider trigger = zone.GetComponent<BoxCollider>();
        if (trigger == null)
            trigger = Undo.AddComponent<BoxCollider>(zone);
        Undo.RecordObject(trigger, "Dimensionar zona de morte");
        trigger.isTrigger = true;
        trigger.center = Vector3.zero;
        trigger.size = new Vector3(
            mapBounds.size.x + HorizontalMargin * 2f,
            ZoneHeight,
            mapBounds.size.z + HorizontalMargin * 2f);

        Rigidbody body = zone.GetComponent<Rigidbody>();
        if (body == null)
            body = Undo.AddComponent<Rigidbody>(zone);
        Undo.RecordObject(body, "Configurar Rigidbody da zona de morte");
        body.isKinematic = true;
        body.useGravity = false;

        FallDeathZone fallDeathZone = zone.GetComponent<FallDeathZone>();
        if (fallDeathZone == null)
            fallDeathZone = Undo.AddComponent<FallDeathZone>(zone);
        EditorUtility.SetDirty(fallDeathZone);

        EditorUtility.SetDirty(zone.transform);
        EditorUtility.SetDirty(trigger);
        EditorUtility.SetDirty(body);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = zone;
        Debug.Log("Zona de morte por queda criada abaixo do mapa.", zone);
    }

    static bool TentarObterLimitesDaCena(Scene scene, out Bounds bounds)
    {
        bounds = default;
        bool foundBounds = false;
        GameObject[] roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            Renderer[] renderers = roots[i].GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < renderers.Length; j++)
            {
                Renderer renderer = renderers[j];
                if (renderer == null || !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy || IsPlayer(renderer.transform))
                    continue;

                AdicionarLimites(renderer.bounds, ref bounds, ref foundBounds);
            }
        }

        if (foundBounds)
            return true;

        for (int i = 0; i < roots.Length; i++)
        {
            Collider[] colliders = roots[i].GetComponentsInChildren<Collider>(true);
            for (int j = 0; j < colliders.Length; j++)
            {
                Collider collider = colliders[j];
                if (collider == null || !collider.enabled || collider.isTrigger ||
                    !collider.gameObject.activeInHierarchy || IsPlayer(collider.transform))
                    continue;

                AdicionarLimites(collider.bounds, ref bounds, ref foundBounds);
            }
        }

        return foundBounds;
    }

    static void AdicionarLimites(Bounds itemBounds, ref Bounds bounds, ref bool foundBounds)
    {
        if (!foundBounds)
        {
            bounds = itemBounds;
            foundBounds = true;
        }
        else
        {
            bounds.Encapsulate(itemBounds);
        }
    }

    static bool IsPlayer(Transform target)
    {
        while (target != null)
        {
            if (target.CompareTag("Player"))
                return true;
            target = target.parent;
        }

        return false;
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
