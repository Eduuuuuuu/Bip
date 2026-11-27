using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PersonagensPrefabSetup
{
    const string MenuPath = "Bip_project/Personagens/Criar e inserir placeholders";
    const string BipMenuPath = "Bip_project/Personagens/Inserir placeholder do Bip";
    const string PrefabFolder = "Assets/_Project/Prefabs";

    [MenuItem(MenuPath)]
    static void CriarEInserirPlaceholders()
    {
        Scene cena = SceneManager.GetActiveScene();
        if (!cena.IsValid() || !cena.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de inserir os personagens.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Inserir placeholders dos personagens");

        bool cenaAlterada = false;
        int inseridos = 0;
        int jaExistiam = 0;
        int falhas = 0;
        InserirPersonagem(cena, "Placeholder_Bip", "Bip", "Zona1_Vila",
            new Vector3(0f, 0f, -12f), new Vector3(0.65f, 0.9f, 0.65f),
            new Color(0.72f, 0.72f, 0.72f), ref cenaAlterada, ref inseridos, ref jaExistiam, ref falhas);
        InserirPersonagem(cena, "Placeholder_ArcanoLumen", "Arcano Lumen", "Zona1_Vila",
            new Vector3(0f, 0f, 2f), new Vector3(0.7f, 0.95f, 0.7f),
            new Color(0.55f, 0.75f, 0.9f), ref cenaAlterada, ref inseridos, ref jaExistiam, ref falhas);
        InserirPersonagem(cena, "Placeholder_SentinelaRubra", "Sentinela Rubra", "Zona2_Patio",
            Vector3.zero, new Vector3(0.85f, 1f, 0.85f),
            new Color(0.75f, 0.35f, 0.35f), ref cenaAlterada, ref inseridos, ref jaExistiam, ref falhas);
        InserirPersonagem(cena, "Placeholder_ImperadorRubro", "Imperador Rubro", "Zona3_Forja",
            Vector3.zero, new Vector3(1.1f, 1.25f, 1.1f),
            new Color(0.55f, 0.18f, 0.18f), ref cenaAlterada, ref inseridos, ref jaExistiam, ref falhas);

        FinalizarInsercao(cena, undoGroup, cenaAlterada, inseridos, jaExistiam, falhas);
    }

    [MenuItem(BipMenuPath)]
    static void InserirBipPlaceholder()
    {
        Scene cena = SceneManager.GetActiveScene();
        if (!cena.IsValid() || !cena.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de inserir o Bip.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Inserir placeholder do Bip");

        bool cenaAlterada = false;
        int inseridos = 0;
        int jaExistiam = 0;
        int falhas = 0;
        InserirPersonagem(cena, "Placeholder_Bip", "Bip", "Zona1_Vila",
            new Vector3(0f, 0f, -12f), new Vector3(0.65f, 0.9f, 0.65f),
            new Color(0.72f, 0.72f, 0.72f), ref cenaAlterada, ref inseridos, ref jaExistiam, ref falhas);

        FinalizarInsercao(cena, undoGroup, cenaAlterada, inseridos, jaExistiam, falhas);
    }

    static void FinalizarInsercao(Scene cena, int undoGroup, bool cenaAlterada, int inseridos, int jaExistiam, int falhas)
    {
        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        if (cenaAlterada)
            EditorSceneManager.MarkSceneDirty(cena);

        if (falhas == 0)
            Debug.Log("Inserção concluída: " + inseridos + " personagem(ns) inserido(s), " + jaExistiam + " já existente(s).");
        else
            Debug.LogWarning("Inserção parcial: " + inseridos + " inserido(s), " + jaExistiam + " já existente(s) e " + falhas + " falha(s). Consulte os erros no Console.");
    }

    static void InserirPersonagem(
        Scene cena,
        string prefabName,
        string personagemName,
        string zonaName,
        Vector3 localPosition,
        Vector3 visualScale,
        Color visualColor,
        ref bool cenaAlterada,
        ref int inseridos,
        ref int jaExistiam,
        ref int falhas)
    {
        string assetPath = PrefabFolder + "/" + prefabName + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null)
            {
                Debug.LogError("O asset existente não é um prefab válido: " + assetPath);
                falhas++;
                return;
            }

            prefab = CriarPrefabPlaceholder(assetPath, prefabName, visualScale, visualColor);
            if (prefab == null)
            {
                falhas++;
                return;
            }
        }

        if (EncontrarNaCena(cena, personagemName) != null)
        {
            Debug.LogWarning("Já existe um objeto chamado " + personagemName + " na cena; ele não foi duplicado.");
            jaExistiam++;
            return;
        }

        GameObject instancia = PrefabUtility.InstantiatePrefab(prefab, cena) as GameObject;
        if (instancia == null)
        {
            Debug.LogError("Não foi possível instanciar o prefab: " + assetPath);
            falhas++;
            return;
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Inserir " + personagemName);
        instancia.name = personagemName;
        GameObject zona = EncontrarNaCena(cena, zonaName);
        if (zona != null)
            Undo.SetTransformParent(instancia.transform, zona.transform, "Agrupar " + personagemName);

        if (zona != null)
            instancia.transform.localPosition = localPosition;
        else
            instancia.transform.position = localPosition + new Vector3(0f, 0f, PosicaoZDaZona(zonaName));

        cenaAlterada = true;
        inseridos++;
    }

    static GameObject CriarPrefabPlaceholder(string assetPath, string prefabName, Vector3 visualScale, Color visualColor)
    {
        GameObject raiz = new GameObject(prefabName);
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Visual_Capsula";
        visual.transform.SetParent(raiz.transform, false);
        visual.transform.localPosition = new Vector3(0f, visualScale.y, 0f);
        visual.transform.localScale = visualScale;

        CapsuleCollider collider = visual.GetComponent<CapsuleCollider>();
        if (collider != null)
            Object.DestroyImmediate(collider);

        MaterialPropertyBlock propriedades = new MaterialPropertyBlock();
        propriedades.SetColor("_BaseColor", visualColor);
        propriedades.SetColor("_Color", visualColor);
        visual.GetComponent<Renderer>().SetPropertyBlock(propriedades);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, assetPath, out bool sucesso);
        Object.DestroyImmediate(raiz);
        if (!sucesso || prefab == null)
        {
            Debug.LogError("Não foi possível salvar o prefab placeholder: " + assetPath);
            return null;
        }

        return prefab;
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

    static float PosicaoZDaZona(string zonaName)
    {
        switch (zonaName)
        {
            case "Zona2_Patio":
                return 55f;
            case "Zona3_Forja":
                return 85f;
            default:
                return 0f;
        }
    }
}
