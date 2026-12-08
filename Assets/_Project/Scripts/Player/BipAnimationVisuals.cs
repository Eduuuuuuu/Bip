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
    const int RunScaleCalibrationSamples = 6;
    const int RunScaleCalibrationMaxFrames = 12;

    bool hasCurrentState;
    bool isMoving;
    bool hasLoggedRunAdjustment;
    bool hasHeightReference;
    bool runScaleCalibrated;
    bool animatorCullingModeChanged;
    float idleGroundOffset;
    float idleReferenceHeight;
    float footGroundOffset;
    float runScaleFactor = 1f;
    float accumulatedRunHeight;
    float averageRunHeight;
    float lastFootCorrection;
    int runScaleSampleCount;
    int runScaleCalibrationFrameCount;
    Vector3 animatedModelBasePosition;
    Vector3 animatedModelBaseScale;
    Transform leftFoot;
    Transform rightFoot;
    Mesh calibrationMesh;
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

        if (animator != null && animator.isHuman)
        {
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform lowestFoot = ObterPeMaisBaixo();
            if (lowestFoot != null && hasHeightReference)
            {
                footGroundOffset = lowestFoot.position.y -
                    (transform.position.y + idleGroundOffset);
            }
            else
            {
                Debug.LogError("BipAnimationVisuals não encontrou os ossos dos pés do Bip.", this);
            }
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

        if (!runScaleCalibrated && !CalibrarEscalaDaCorrida())
            return;

        animatedModelRoot.localScale = animatedModelBaseScale * runScaleFactor;
        AlinharPesAoChao();
        if (!hasLoggedRunAdjustment)
        {
            Debug.Log(
                "Bip corrida: altura parada=" + idleReferenceHeight.ToString("F3") +
                " m, altura amostrada=" + averageRunHeight.ToString("F3") +
                " m, fator fixo=" + runScaleFactor.ToString("F3") +
                ", escala corrida=" + animatedModelRoot.localScale +
                ", correção dos pés=" + lastFootCorrection.ToString("F3") + " m.",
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
        runScaleCalibrated = false;
        runScaleFactor = 1f;
        accumulatedRunHeight = 0f;
        averageRunHeight = 0f;
        runScaleSampleCount = 0;
        runScaleCalibrationFrameCount = 0;

        if (animatedModelRoot != null)
        {
            animatedModelRoot.localPosition = animatedModelBasePosition;
            animatedModelRoot.localScale = animatedModelBaseScale;
        }

        DefinirRenderers(idleRenderers, true);
        DefinirRenderers(animatedRenderers, false);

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

    bool CalibrarEscalaDaCorrida()
    {
        runScaleCalibrationFrameCount++;
        if (TentarObterLimitesMalhaAnimada(
                animatedRenderers,
                calibrationMesh,
                out float bottom,
                out float top))
        {
            accumulatedRunHeight += top - bottom;
            runScaleSampleCount++;
        }

        if (runScaleSampleCount < RunScaleCalibrationSamples &&
            runScaleCalibrationFrameCount < RunScaleCalibrationMaxFrames)
            return false;

        if (!hasHeightReference || runScaleSampleCount == 0)
        {
            Debug.LogError(
                "BipAnimationVisuals não conseguiu calibrar a altura da corrida; será usada a escala base.",
                this);
            runScaleFactor = 1f;
        }
        else
        {
            averageRunHeight = accumulatedRunHeight / runScaleSampleCount;
            float scaleFactor = idleReferenceHeight / averageRunHeight;
            if (float.IsNaN(scaleFactor) || float.IsInfinity(scaleFactor) || scaleFactor <= 0f)
            {
                Debug.LogError("BipAnimationVisuals calculou um fator de escala inválido.", this);
                runScaleFactor = 1f;
            }
            else
            {
                runScaleFactor = Mathf.Clamp(scaleFactor, 0.5f, 3f);
                if (!Mathf.Approximately(runScaleFactor, scaleFactor))
                {
                    Debug.LogWarning(
                        "A calibração da corrida atingiu o limite de escala. Fator calculado=" +
                        scaleFactor.ToString("F3") + ".",
                        this);
                }
            }
        }

        runScaleCalibrated = true;
        RestaurarCullingDoAnimator();
        DefinirRenderers(idleRenderers, false);
        DefinirRenderers(animatedRenderers, true);
        return true;
    }

    void AlinharPesAoChao()
    {
        if (animatedModelRoot == null || !hasHeightReference)
            return;

        Transform lowestFoot = ObterPeMaisBaixo();
        if (lowestFoot == null)
            return;

        float targetFootY = transform.position.y + idleGroundOffset +
            footGroundOffset * runScaleFactor;
        lastFootCorrection = targetFootY - lowestFoot.position.y;
        animatedModelRoot.position += Vector3.up * lastFootCorrection;
    }

    Transform ObterPeMaisBaixo()
    {
        if (leftFoot == null)
            return rightFoot;
        if (rightFoot == null)
            return leftFoot;

        return leftFoot.position.y <= rightFoot.position.y ? leftFoot : rightFoot;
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

    static bool TentarObterLimitesMalhaAnimada(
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
            Bounds bounds = bakedMesh.bounds;
            Matrix4x4 localToWorld = skinnedRenderer.transform.localToWorldMatrix;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 localPoint = new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                float worldY = localToWorld.MultiplyPoint3x4(localPoint).y;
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
