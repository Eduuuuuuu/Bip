using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PlayerCombat : MonoBehaviour
{
    const int MeleeDamage = 20;
    const float MeleeRadius = 0.8f;
    const float PulseSpeed = 18f;
    const float PulseCooldown = 2f;
    const float LaserChargeDuration = 5f;
    const float LaserDuration = 3f;
    const float LaserDamageInterval = 0.5f;
    const float LaserRange = 20f;
    const int LaserDamage = 10;
    const float LaserDiameter = 0.24f;
    static readonly Color PulseColor = new Color(0f, 1f, 1f, 1f);

    [Header("Referências")]
    public Animator animator;
    public Transform hitPoint;
    public Transform firePoint;
    public GameObject lightPulsePrefab;

    [Header("Alvos")]
    public LayerMask enemyLayers;

    [Header("Ataque")]
    public bool damageOnAttackInput;

    InputAction attackAction;
    InputAction pulseAction;
    InputAction laserAction;
    float nextPulseTime;
    float laserChargeStartedAt;
    float laserEndsAt;
    float nextLaserDamageAt;
    bool isChargingLaser;
    bool isLaserActive;
    Transform playerRoot;
    Transform laserBeam;
    Material laserMaterial;
    ParticleSystem laserChargeEffect;
    Material laserChargeMaterial;
    readonly RaycastHit[] laserHits = new RaycastHit[32];
    readonly HashSet<Health> damagedTargets = new HashSet<Health>();

    void Awake()
    {
        animator = animator != null ? animator : GetComponentInChildren<Animator>(true);
        if (animator == null)
            damageOnAttackInput = true;

        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Configure as ações globais do Input System para usar o combate.", this);
            enabled = false;
            return;
        }

        attackAction = actions.FindAction("Attack", false);
        pulseAction = actions.FindAction("Pulse", false);
        laserAction = actions.FindAction("Laser", false);
        if (attackAction == null || pulseAction == null || laserAction == null)
        {
            Debug.LogError("As ações Attack, Pulse e Laser precisam existir nas ações globais do Input System.", this);
            enabled = false;
            return;
        }

        attackAction.Enable();
        pulseAction.Enable();
        laserAction.Enable();

        playerRoot = transform;
        Transform current = transform;
        while (current != null)
        {
            if (current.CompareTag("Player"))
            {
                playerRoot = current;
                break;
            }

            current = current.parent;
        }

        CriarLaserVisual();
        CriarEfeitoDeCarga();
    }

    void Update()
    {
        if (DialogueUI.Instance != null && DialogueUI.Instance.Busy)
        {
            isChargingLaser = false;
            PararEfeitoDeCarga();
            PararLaser();
            return;
        }

        if (attackAction.WasPressedThisFrame())
        {
            if (animator != null)
                animator.SetTrigger("Attack");
            if (damageOnAttackInput)
                DealMeleeDamage();
        }

        if (pulseAction.WasPressedThisFrame())
            DispararPulso();

        AtualizarCarregamentoLaser();
        AtualizarLaser();
    }

    void OnDisable()
    {
        isChargingLaser = false;
        PararEfeitoDeCarga();
        PararLaser();
    }

    void OnDestroy()
    {
        if (laserMaterial != null)
            Destroy(laserMaterial);
        if (laserChargeMaterial != null)
            Destroy(laserChargeMaterial);
        if (laserBeam != null)
            Destroy(laserBeam.gameObject);
        if (laserChargeEffect != null)
            Destroy(laserChargeEffect.gameObject);
    }

    public void DealMeleeDamage()
    {
        if (hitPoint == null)
        {
            Debug.LogError("PlayerCombat precisa de um HitPoint atribuído.", this);
            return;
        }

        if (enemyLayers.value == 0)
        {
            Debug.LogError("PlayerCombat precisa ter a layer Enemy configurada.", this);
            return;
        }

        Collider[] colliders = Physics.OverlapSphere(
            hitPoint.position,
            MeleeRadius,
            enemyLayers,
            QueryTriggerInteraction.Collide);

        damagedTargets.Clear();
        for (int i = 0; i < colliders.Length; i++)
        {
            Health health = colliders[i].GetComponentInParent<Health>();
            if (health != null && damagedTargets.Add(health))
                health.TakeDamage(MeleeDamage);
        }
    }

    void DispararPulso()
    {
        if (!QuestFlags.HasLightPulse || Time.time < nextPulseTime)
            return;

        if (firePoint == null || lightPulsePrefab == null)
        {
            Debug.LogError("PlayerCombat precisa de FirePoint e do prefab LightPulse.", this);
            return;
        }

        if (!lightPulsePrefab.TryGetComponent<LightPulse>(out _) ||
            !lightPulsePrefab.TryGetComponent<Rigidbody>(out _))
        {
            Debug.LogError("O prefab LightPulse precisa ter LightPulse e Rigidbody.", lightPulsePrefab);
            return;
        }

        GameObject pulse = Instantiate(lightPulsePrefab, firePoint.position, firePoint.rotation);
        Rigidbody body = pulse.GetComponent<Rigidbody>();
        body.linearVelocity = firePoint.forward * PulseSpeed;
        nextPulseTime = Time.time + PulseCooldown;
    }

    void AtualizarCarregamentoLaser()
    {
        if (laserAction.WasPressedThisFrame() && QuestFlags.HasLightPulse)
        {
            isChargingLaser = true;
            laserChargeStartedAt = Time.time;
            laserChargeEffect?.Play();
        }

        if (!isChargingLaser)
            return;

        if (!laserAction.IsPressed())
        {
            isChargingLaser = false;
            PararEfeitoDeCarga();
            return;
        }

        if (Time.time - laserChargeStartedAt < LaserChargeDuration)
            return;

        isChargingLaser = false;
        PararEfeitoDeCarga();
        DispararLaser();
    }

    void DispararLaser()
    {
        if (firePoint == null)
        {
            Debug.LogError("PlayerCombat precisa de FirePoint para disparar o laser.", this);
            return;
        }

        if (laserBeam == null)
        {
            Debug.LogError("PlayerCombat não conseguiu criar o visual do laser.", this);
            return;
        }

        isLaserActive = true;
        laserEndsAt = Time.time + LaserDuration;
        nextLaserDamageAt = Time.time + LaserDamageInterval;
        laserBeam.gameObject.SetActive(true);
    }

    void AtualizarLaser()
    {
        if (!isLaserActive || firePoint == null || laserBeam == null)
            return;

        Vector3 origin = firePoint.position;
        Vector3 direction = firePoint.forward;
        Vector3 endpoint = origin + direction * LaserRange;
        Collider hitCollider = null;
        float nearestDistance = LaserRange;

        int hitCount = Physics.RaycastNonAlloc(
            origin,
            direction,
            laserHits,
            LaserRange,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider candidate = laserHits[i].collider;
            if (candidate == null || IsPlayerCollider(candidate))
                continue;

            if (laserHits[i].distance >= nearestDistance)
                continue;

            nearestDistance = laserHits[i].distance;
            endpoint = laserHits[i].point;
            hitCollider = candidate;
        }

        Vector3 beamDirection = endpoint - origin;
        float beamLength = beamDirection.magnitude;
        laserBeam.position = origin + beamDirection * 0.5f;
        laserBeam.localScale = new Vector3(
            LaserDiameter,
            Mathf.Max(beamLength, 0.01f) * 0.5f,
            LaserDiameter);
        if (beamLength > 0.001f)
            laserBeam.rotation = Quaternion.FromToRotation(Vector3.up, beamDirection / beamLength);

        while (nextLaserDamageAt <= laserEndsAt && Time.time >= nextLaserDamageAt)
        {
            Health health = hitCollider != null
                ? hitCollider.GetComponentInParent<Health>()
                : null;
            if (health != null)
                health.TakeDamage(LaserDamage);

            nextLaserDamageAt += LaserDamageInterval;
        }

        if (Time.time >= laserEndsAt)
            PararLaser();
    }

    bool IsPlayerCollider(Collider collider)
    {
        Transform colliderTransform = collider.transform;
        return colliderTransform == playerRoot || colliderTransform.IsChildOf(playerRoot);
    }

    void CriarLaserVisual()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("Não foi encontrado um shader para renderizar o laser.", this);
            return;
        }

        GameObject laserObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        laserObject.name = "LaserBeam";
        Collider beamCollider = laserObject.GetComponent<Collider>();
        if (beamCollider != null)
            beamCollider.enabled = false;

        laserBeam = laserObject.transform;
        laserBeam.localScale = new Vector3(LaserDiameter, 0.01f, LaserDiameter);
        laserMaterial = new Material(shader);
        ConfigurarMaterialDeEfeito(laserMaterial);
        Renderer beamRenderer = laserObject.GetComponent<Renderer>();
        beamRenderer.sharedMaterial = laserMaterial;
        beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
        beamRenderer.receiveShadows = false;
        laserObject.SetActive(false);
    }

    void CriarEfeitoDeCarga()
    {
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (particleShader == null)
        {
            Debug.LogError("Não foi encontrado um shader compatível com as partículas do laser.", this);
            return;
        }

        GameObject effectObject = new GameObject("LaserChargeEffect");
        effectObject.transform.SetParent(playerRoot, false);
        Vector3 bodySize = ObterDimensoesDoCorpo(out Vector3 bodyCenter);
        effectObject.transform.localPosition = bodyCenter;
        effectObject.transform.localRotation = Quaternion.identity;

        laserChargeEffect = effectObject.AddComponent<ParticleSystem>();
        laserChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = laserChargeEffect.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
        main.startColor = PulseColor;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;

        ParticleSystem.EmissionModule emission = laserChargeEffect.emission;
        emission.rateOverTime = 28f;

        ParticleSystem.ShapeModule shape = laserChargeEffect.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = bodySize;
        shape.randomDirectionAmount = 1f;
        shape.alignToDirection = true;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = laserChargeEffect.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(PulseColor, 0f),
                new GradientColorKey(PulseColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer particleRenderer = laserChargeEffect.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        laserChargeMaterial = new Material(particleShader);
        ConfigurarMaterialDeEfeito(laserChargeMaterial);
        particleRenderer.sharedMaterial = laserChargeMaterial;
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        laserChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    Vector3 ObterDimensoesDoCorpo(out Vector3 center)
    {
        Renderer[] renderers = playerRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            center = Vector3.up * 0.9f;
            return new Vector3(0.7f, 1.5f, 0.7f);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Vector3 extents = bounds.extents;
        Vector3 localMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 localMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 worldPoint = bounds.center + new Vector3(
                (corner & 1) == 0 ? -extents.x : extents.x,
                (corner & 2) == 0 ? -extents.y : extents.y,
                (corner & 4) == 0 ? -extents.z : extents.z);
            Vector3 localPoint = playerRoot.InverseTransformPoint(worldPoint);
            localMin = Vector3.Min(localMin, localPoint);
            localMax = Vector3.Max(localMax, localPoint);
        }

        center = (localMin + localMax) * 0.5f;
        Vector3 size = localMax - localMin;
        return new Vector3(
            Mathf.Max(size.x, 0.2f),
            Mathf.Max(size.y, 0.2f),
            Mathf.Max(size.z, 0.2f));
    }

    static void ConfigurarMaterialDeEfeito(Material material)
    {
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", PulseColor);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", PulseColor);
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", PulseColor * 3f);
        }
    }

    void PararEfeitoDeCarga()
    {
        if (laserChargeEffect != null)
            laserChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void PararLaser()
    {
        isLaserActive = false;
        if (laserBeam != null)
            laserBeam.gameObject.SetActive(false);
    }
}
