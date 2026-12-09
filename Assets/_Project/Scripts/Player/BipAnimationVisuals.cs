using System.Collections.Generic;
using UnityEngine;

public class BipAnimationVisuals : MonoBehaviour
{
    [Header("Referências")]
    public Animator animator;
    public Transform animatedModelRoot;
    public Renderer[] idleRenderers;
    public Renderer[] animatedRenderers;

    static readonly int SpeedParameter = Animator.StringToHash("Speed");
    const float MovementThreshold = 0.01f;
    const float MaxRunScaleFactor = 1.45f;
    const float RunGroundContactOffset = 0.1f;
    const int RunPositionCalibrationSamples = 6;
    const int RunPositionCalibrationMaxFrames = 12;

    bool hasCurrentState;
    bool isMoving;
    bool hasLoggedRunAdjustment;
    bool hasHeightReference;
    bool runPositionCalibrated;
    bool hasRunPosition;
    bool animatorCullingModeChanged;
    float idleGroundOffset;
    float idleReferenceHeight;
    float runScaleFactor = 1f;
    float accumulatedRunHeight;
    float averageRunHeight;
    float lastGroundCorrection;
    int runPositionSampleCount;
    int runPositionCalibrationFrameCount;
    Vector3 animatedModelBasePosition;
    Vector3 animatedModelBaseScale;
    Vector3 animatedModelRunPosition;
    Transform hips;
    Transform[] animatedChildTransforms;
    Vector3[] animatedChildBaseScales;
    float hipsBaseLocalY;
    Mesh calibrationMesh;
    readonly List<Vector3> bakedVertices = new List<Vector3>(4096);
    AnimatorCullingMode originalAnimatorCullingMode;

    void Awake()
    {
        if (animator == null)
            Debug.LogError("BipAnimationVisuals precisa de um Animator.", this);
        if (animatedModelRoot == null)
            Debug.LogError("BipAnimationVisuals precisa da raiz do modelo animado.", this);
        else
        {
            animatedModelBasePosition = animatedModelRoot.localPosition;
            animatedModelBaseScale = animatedModelRoot.localScale;
            Transform[] modelTransforms = animatedModelRoot.GetComponentsInChildren<Transform>(true);
            animatedChildTransforms = new Transform[Mathf.Max(0, modelTransforms.Length - 1)];
            animatedChildBaseScales = new Vector3[animatedChildTransforms.Length];
            int childIndex = 0;
            for (int i = 0; i < modelTransforms.Length; i++)
            {
                if (modelTransforms[i] == animatedModelRoot)
                    continue;

                animatedChildTransforms[childIndex] = modelTransforms[i];
                animatedChildBaseScales[childIndex] = modelTransforms[i].localScale;
                childIndex++;
            }
        }

        if (animator != null && animator.isHuman)
        {
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips != null)
                hipsBaseLocalY = hips.localPosition.y;
        }

        calibrationMesh = new Mesh
        {
            name = "BipRunScaleCalibration",
            hideFlags = HideFlags.HideAndDontSave
        };

        if (TentarObterLimitesVerticais(idleRenderers, out float idleBottom, out float idleTop))
        {
            idleGroundOffset = idleBottom - transform.position.y;
            idleReferenceHeight = idleTop - idleBottom;
            hasHeightReference = idleReferenceHeight > 0.001f;
        }
        else
        {
            Debug.LogError("BipAnimationVisuals não encontrou os limites do modelo parado.", this);
        }

        Debug.Log(
            "BipAnimationVisuals pronto: humanoide=" + (animator != null && animator.isHuman) +
            ", altura parada=" + idleReferenceHeight.ToString("F3") + " m" +
            ", renderers parado=" + (idleRenderers != null ? idleRenderers.Length : 0) +
            ", renderers corrida=" + (animatedRenderers != null ? animatedRenderers.Length : 0) +
            ", escala Bip=" + transform.localScale +
            ", escala base do rig=" + animatedModelBaseScale,
            this);

        AtualizarVisual(animator != null && animator.GetFloat(SpeedParameter) > MovementThreshold, true);
    }

    void LateUpdate()
    {
        bool moving = animator != null && animator.GetFloat(SpeedParameter) > MovementThreshold;
        AtualizarVisual(moving, false);
        if (!moving || animatedModelRoot == null)
            return;

        if (!runPositionCalibrated)
        {
            animatedModelRoot.localScale = animatedModelBaseScale;
            StabilizarPoseVertical();
            if (!CalibrarPosicaoDaCorrida())
                return;
        }

        animatedModelRoot.localScale = animatedModelBaseScale * runScaleFactor;
        StabilizarPoseVertical();
        if (!hasRunPosition)
            AlinharModeloAnimadoAoChao();
        else
            animatedModelRoot.localPosition = animatedModelRunPosition;
        StabilizarPoseVertical();
        if (!hasLoggedRunAdjustment)
        {
            Debug.Log(
                "Bip corrida: altura parada=" + idleReferenceHeight.ToString("F3") +
                " m, altura da pose estabilizada=" + averageRunHeight.ToString("F3") +
                " m, fator de escala=" + runScaleFactor.ToString("F3") +
                ", escala fixa=" + animatedModelRoot.localScale +
                ", correção fixa do chão=" + lastGroundCorrection.ToString("F3") + " m.",
                this);
            hasLoggedRunAdjustment = true;
        }
    }

    void AtualizarVisual(bool moving, bool force)
    {
        if (!force && hasCurrentState && isMoving == moving)
            return;

        isMoving = moving;
        hasCurrentState = true;
        hasLoggedRunAdjustment = false;

        if (animatedModelRoot != null)
        {
            animatedModelRoot.localPosition = animatedModelBasePosition;
            animatedModelRoot.localScale = animatedModelBaseScale;
        }

        DefinirRenderers(idleRenderers, !moving || !runPositionCalibrated);
        DefinirRenderers(animatedRenderers, moving && runPositionCalibrated);

        if (moving && animator != null && !animatorCullingModeChanged)
        {
            originalAnimatorCullingMode = animator.cullingMode;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animatorCullingModeChanged = true;
        }
        else if (!moving)
        {
            RestaurarCullingDoAnimator();
        }
    }

    bool CalibrarPosicaoDaCorrida()
    {
        runPositionCalibrationFrameCount++;
        if (TentarObterLimitesMalhaAnimada(
                animatedRenderers,
                calibrationMesh,
                out float bottom,
                out float top))
        {
            accumulatedRunHeight += top - bottom;
            runPositionSampleCount++;
        }

        if (runPositionSampleCount < RunPositionCalibrationSamples &&
            runPositionCalibrationFrameCount < RunPositionCalibrationMaxFrames)
            return false;

        if (!hasHeightReference || runPositionSampleCount == 0)
        {
            Debug.LogError(
                "BipAnimationVisuals não conseguiu calibrar a posição da corrida; será usada a escala base.",
                this);
        }
        else
        {
            averageRunHeight = accumulatedRunHeight / runPositionSampleCount;
            float scaleFactor = idleReferenceHeight / averageRunHeight;
            if (float.IsNaN(scaleFactor) || float.IsInfinity(scaleFactor) || scaleFactor <= 0f)
            {
                Debug.LogError("BipAnimationVisuals calculou um fator de escala inválido; será usada a escala base.", this);
                runScaleFactor = 1f;
            }
            else
            {
                runScaleFactor = Mathf.Clamp(scaleFactor, 0.5f, MaxRunScaleFactor);
                if (!Mathf.Approximately(runScaleFactor, scaleFactor))
                {
                    Debug.LogWarning(
                        "A escala da corrida foi limitada para evitar aumentar demais o Bip. " +
                        "Fator calculado=" + scaleFactor.ToString("F3") +
                        ", fator aplicado=" + runScaleFactor.ToString("F3") + ".",
                        this);
                }
            }
        }

        runPositionCalibrated = true;
        RestaurarCullingDoAnimator();
        DefinirRenderers(idleRenderers, false);
        DefinirRenderers(animatedRenderers, true);
        return true;
    }

    void AlinharModeloAnimadoAoChao()
    {
        if (animatedModelRoot == null || !hasHeightReference)
            return;

        float targetBottom = transform.position.y + idleGroundOffset - RunGroundContactOffset;
        if (!TentarObterLimitesMalhaAnimada(
                animatedRenderers,
                calibrationMesh,
                out float animatedBottom,
                out _))
        {
            Debug.LogError("BipAnimationVisuals não conseguiu medir a malha animada para alinhá-la ao chão.", this);
            return;
        }

        lastGroundCorrection = Mathf.Min(0f, targetBottom - animatedBottom);
        animatedModelRoot.position += Vector3.up * lastGroundCorrection;
        animatedModelRunPosition = animatedModelRoot.localPosition;
        hasRunPosition = true;
        if (TentarObterLimitesMalhaAnimada(
                animatedRenderers,
                calibrationMesh,
                out float bottomAfterCorrection,
                out _))
        {
            Debug.Log(
                "Bip alinhamento inicial: alvo Y=" + targetBottom.ToString("F3") +
                " m, malha Y=" + bottomAfterCorrection.ToString("F3") +
                " m, folga=" + (bottomAfterCorrection - targetBottom).ToString("F3") +
                " m, Bip Y=" + transform.position.y.ToString("F3") +
                " m, raiz visual Y=" + animatedModelRoot.position.y.ToString("F3") + " m.",
                this);
        }
    }

    void StabilizarPoseVertical()
    {
        if (animatedChildTransforms != null)
        {
            for (int i = 0; i < animatedChildTransforms.Length; i++)
            {
                Transform child = animatedChildTransforms[i];
                if (child != null && child.localScale != animatedChildBaseScales[i])
                    child.localScale = animatedChildBaseScales[i];
            }
        }

        if (hips != null)
        {
            Vector3 hipsPosition = hips.localPosition;
            if (!Mathf.Approximately(hipsPosition.y, hipsBaseLocalY))
            {
                hipsPosition.y = hipsBaseLocalY;
                hips.localPosition = hipsPosition;
            }
        }
    }

    void OnDestroy()
    {
        RestaurarCullingDoAnimator();
        if (calibrationMesh == null)
            return;

        if (Application.isPlaying)
            Destroy(calibrationMesh);
        else
            DestroyImmediate(calibrationMesh);
    }

    void RestaurarCullingDoAnimator()
    {
        if (!animatorCullingModeChanged || animator == null)
            return;

        animator.cullingMode = originalAnimatorCullingMode;
        animatorCullingModeChanged = false;
    }

    bool TentarObterLimitesMalhaAnimada(
        Renderer[] renderers,
        Mesh bakedMesh,
        out float bottom,
        out float top)
    {
        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;
        bottom = 0f;
        top = 0f;
        if (renderers == null || bakedMesh == null)
            return false;

        bool foundMesh = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            SkinnedMeshRenderer skinnedRenderer = renderers[i] as SkinnedMeshRenderer;
            if (skinnedRenderer == null || skinnedRenderer.sharedMesh == null)
                continue;

            bakedMesh.Clear();
            skinnedRenderer.BakeMesh(bakedMesh);
            bakedVertices.Clear();
            bakedMesh.GetVertices(bakedVertices);
            Matrix4x4 localToWorld = skinnedRenderer.transform.localToWorldMatrix;
            for (int vertex = 0; vertex < bakedVertices.Count; vertex++)
            {
                float worldY = localToWorld.MultiplyPoint3x4(bakedVertices[vertex]).y;
                minY = Mathf.Min(minY, worldY);
                maxY = Mathf.Max(maxY, worldY);
            }

            foundMesh = true;
        }

        if (!foundMesh || float.IsInfinity(minY) || float.IsInfinity(maxY))
            return false;

        bottom = minY;
        top = maxY;
        return top - bottom > 0.001f;
    }

    static bool TentarObterLimitesVerticais(
        Renderer[] renderers,
        out float bottom,
        out float top,
        bool includeDisabled = false)
    {
        bottom = float.PositiveInfinity;
        top = float.NegativeInfinity;
        if (renderers == null)
            return false;

        bool foundRenderer = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || (!includeDisabled && !renderer.enabled))
                continue;

            bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            top = Mathf.Max(top, renderer.bounds.max.y);
            foundRenderer = true;
        }

        return foundRenderer && !float.IsInfinity(bottom) && !float.IsInfinity(top);
    }

    static void DefinirRenderers(Renderer[] renderers, bool enabled)
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = enabled;
        }
    }
}
