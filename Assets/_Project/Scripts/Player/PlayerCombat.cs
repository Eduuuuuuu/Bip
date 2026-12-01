using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    const int MeleeDamage = 20;
    const float MeleeRadius = 0.8f;
    const float PulseSpeed = 18f;
    const float PulseCooldown = 2f;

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
    float nextPulseTime;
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
        if (attackAction == null || pulseAction == null)
        {
            Debug.LogError("As ações Attack e Pulse precisam existir nas ações globais do Input System.", this);
            enabled = false;
            return;
        }

        attackAction.Enable();
        pulseAction.Enable();
    }

    void Update()
    {
        if (DialogueUI.Instance != null && DialogueUI.Instance.Busy)
            return;

        if (attackAction.WasPressedThisFrame())
        {
            if (animator != null)
                animator.SetTrigger("Attack");
            if (damageOnAttackInput)
                DealMeleeDamage();
        }

        if (pulseAction.WasPressedThisFrame())
            DispararPulso();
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
}
