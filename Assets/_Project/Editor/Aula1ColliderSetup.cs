using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Aula1ColliderSetup
{
    const string MenuPath = "Bip_project/Aula 1/Reduzir Colisões da Arena e da Praça";
    const float HorizontalShrinkFactor = 0.98f;

    [MenuItem(MenuPath, true)]
    static bool PodeReduzirColisoes()
    {
        Scene scene = SceneManager.GetActiveScene();
        return scene.IsValid() && scene.isLoaded && !EditorApplication.isPlaying;
    }

    [MenuItem(MenuPath)]
    static void ReduzirColisoes()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlaying)
        {
            Debug.LogError("Abra a cena da arena e saia do Play Mode antes de reduzir os colliders.");
            return;
        }

        GameObject arena = EncontrarObjeto(scene, "Arena_Circular");
        GameObject praca = EncontrarObjeto(scene, "Praca_Central");
        if (arena == null || praca == null)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Reduzir colisões da arena e da praça");

        if (!ReduzirCollider(arena, true) || !ReduzirCollider(praca, false))
        {
            Undo.RevertAllDownToGroup(undoGroup);
            return;
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Colliders da Arena_Circular e da Praca_Central reduzidos em 2% na horizontal.");
    }

    static bool ReduzirCollider(GameObject target, bool circular)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider == null)
        {
            Renderer targetRenderer = target.GetComponent<Renderer>();
            if (targetRenderer == null)
                targetRenderer = target.GetComponentInChildren<Renderer>(true);
            if (targetRenderer == null)
            {
                Debug.LogError($"O objeto {target.name} não possui collider nem Renderer para ajustar.", target);
                return false;
            }

            Bounds bounds = targetRenderer.bounds;
            Vector3 scale = target.transform.lossyScale;
            Vector3 safeScale = new Vector3(
                Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
                Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
                Mathf.Max(Mathf.Abs(scale.z), 0.0001f));

            if (circular)
            {
                CapsuleCollider capsule = Undo.AddComponent<CapsuleCollider>(target);
                Undo.RecordObject(capsule, "Criar collider da Arena_Circular");
                capsule.direction = 1;
                capsule.center = target.transform.InverseTransformPoint(bounds.center);
                capsule.radius = Mathf.Min(bounds.size.x / safeScale.x, bounds.size.z / safeScale.z) * 0.5f;
                capsule.height = bounds.size.y / safeScale.y;
                collider = capsule;
            }
            else
            {
                BoxCollider box = Undo.AddComponent<BoxCollider>(target);
                Undo.RecordObject(box, "Criar collider da Praca_Central");
                box.center = target.transform.InverseTransformPoint(bounds.center);
                box.size = new Vector3(
                    bounds.size.x / safeScale.x,
                    bounds.size.y / safeScale.y,
                    bounds.size.z / safeScale.z);
                collider = box;
            }
        }

        if (collider is CapsuleCollider capsuleCollider)
        {
            Undo.RecordObject(capsuleCollider, $"Reduzir collider de {target.name}");
            capsuleCollider.radius *= HorizontalShrinkFactor;
            if (capsuleCollider.direction != 1)
                capsuleCollider.height *= HorizontalShrinkFactor;
            EditorUtility.SetDirty(capsuleCollider);
            return true;
        }

        if (collider is SphereCollider sphereCollider)
        {
            Undo.RecordObject(sphereCollider, $"Reduzir collider de {target.name}");
            sphereCollider.radius *= HorizontalShrinkFactor;
            EditorUtility.SetDirty(sphereCollider);
            return true;
        }

        if (collider is BoxCollider boxCollider)
        {
            Undo.RecordObject(boxCollider, $"Reduzir collider de {target.name}");
            Vector3 size = boxCollider.size;
            size.x *= HorizontalShrinkFactor;
            size.z *= HorizontalShrinkFactor;
            boxCollider.size = size;
            EditorUtility.SetDirty(boxCollider);
            return true;
        }

        if (collider is MeshCollider meshCollider)
            return ReduzirMeshCollider(meshCollider);

        Debug.LogError(
            $"O tipo de collider {collider.GetType().Name} de {target.name} não pode ser reduzido automaticamente.",
            collider);
        return false;
    }

    static bool ReduzirMeshCollider(MeshCollider source)
    {
        if (source.sharedMesh == null)
        {
            Debug.LogError("O MeshCollider não possui uma malha atribuída.", source);
            return false;
        }

        GameObject scaledColliderObject = new GameObject(source.gameObject.name + "_ReducedCollider");
        Undo.RegisterCreatedObjectUndo(scaledColliderObject, "Reduzir MeshCollider");
        Undo.SetTransformParent(scaledColliderObject.transform, source.transform, "Agrupar collider reduzido");
        scaledColliderObject.transform.localPosition = Vector3.zero;
        scaledColliderObject.transform.localRotation = Quaternion.identity;
        scaledColliderObject.transform.localScale = new Vector3(HorizontalShrinkFactor, 1f, HorizontalShrinkFactor);
        scaledColliderObject.layer = source.gameObject.layer;

        MeshCollider reduced = Undo.AddComponent<MeshCollider>(scaledColliderObject);
        reduced.sharedMesh = source.sharedMesh;
        reduced.sharedMaterial = source.sharedMaterial;
        reduced.convex = source.convex;
        reduced.cookingOptions = source.cookingOptions;
        reduced.isTrigger = source.isTrigger;
        reduced.enabled = source.enabled;
        reduced.contactOffset = source.contactOffset;

        Undo.DestroyObjectImmediate(source);
        EditorUtility.SetDirty(reduced);
        return true;
    }

    static GameObject EncontrarObjeto(Scene scene, string objectName)
    {
        GameObject result = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j].name != objectName)
                    continue;

                if (result != null)
                {
                    Debug.LogError($"Mais de um objeto chamado {objectName} foi encontrado na cena.", transforms[j]);
                    return null;
                }

                result = transforms[j].gameObject;
            }
        }

        if (result == null)
            Debug.LogError($"Não foi encontrado o objeto {objectName} na cena ativa.");

        return result;
    }
}
