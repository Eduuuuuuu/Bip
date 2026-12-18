using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class BossController : MonoBehaviour, IStunnable
{
    const string BossGateObjectName = "Portao_Corredor_Boss";
    const float MinimumWakeUpDistance = 16f;

    [Header("Referências")]
    public Animator animator;
    public Health health;
    public HealthBar bossHealthBar;
    public GameObject bossNameLabel;
    public NavMeshAgent agent;
    public Transform player;

    [Header("Movimento")]
    public float chaseSpeed = 4.2f;

    [Header("Escudo e investida")]
    public float shieldRange = 4f;
    public float chargeRange = 10f;
    public float chargeSpeed = 16f;
    public float chargeCooldown = 6f;

    [Header("Espinhos e dano")]
    public float spikeCooldown = 8f;
    public int shieldDamage = 25;
    public int chargeDamage = 40;

    [Header("Invocação")]
    public GameObject spikePrefab;
    public GameObject guardPrefab;
    public GameObject corePrefab;
    public Transform[] summonPoints;

    [Header("Despertar")]
    public float wakeUpDistance = MinimumWakeUpDistance;
    public float awakenTime = 2f;

    public int Phase { get; private set; } = 1;
    public bool CanBeStunned { get; set; }
    public bool Summoned { get; set; }
    public float NextCharge { get; set; }
    public float NextSpikes { get; set; }

    IState currentState;
    Health playerHealth;
    readonly List<Health> summonedSentinels = new List<Health>();
    bool guardingSummonedSentinels;

    void Awake()
    {
        wakeUpDistance = Mathf.Max(MinimumWakeUpDistance, wakeUpDistance);

        EnemyDeath genericDeath = GetComponent<EnemyDeath>();
        if (genericDeath != null)
            genericDeath.enabled = false;

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);
        if (animator != null)
            animator.applyRootMotion = false;
        if (health == null)
            health = GetComponent<Health>();
        if (bossHealthBar != null)
        {
            bossHealthBar.hideWhenEmpty = true;
            bossHealthBar.PrepararPreenchimentoManual();
            if (health != null)
                bossHealthBar.SetHealth(health);
            bossHealthBar.gameObject.SetActive(false);
        }
        if (bossNameLabel != null)
            bossNameLabel.SetActive(false);
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.speed = chaseSpeed;
            agent.updateRotation = false;
        }
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        ResolvePlayerHealth();
        if (health == null)
            Debug.LogError("BossController precisa de um componente Health.", this);

        GarantirControladorDoPortao();
        ChangeState(new SleepState(this));
    }

    void OnEnable()
    {
        if (health == null)
            return;

        health.OnChanged.AddListener(OnHealthChanged);
        health.OnDeath.AddListener(OnBossDeath);
        OnHealthChanged(health.Current, health.maxHealth);
    }

    void OnDisable()
    {
        if (health == null)
            return;

        health.OnChanged.RemoveListener(OnHealthChanged);
        health.OnDeath.RemoveListener(OnBossDeath);
    }

    void Update()
    {
#if UNITY_EDITOR
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.f2Key.wasPressedThisFrame && health != null)
                health.TakeDamage(50);
            if (keyboard.f3Key.wasPressedThisFrame)
                TryStun();
        }
#endif

        UpdateSummonedSentinelGuard();
        currentState?.Tick();
    }

    public void ChangeState(IState next)
    {
        if (next == null)
        {
            Debug.LogError("BossController não pode mudar para um estado nulo.", this);
            return;
        }

        if (ReferenceEquals(currentState, next))
            return;

        currentState?.Exit();
        currentState = next;
        Debug.Log($"{name}: {currentState.GetType().Name}", this);
        currentState.Enter();
    }

    public bool IsPlayerWithinWakeUpDistance()
    {
        if (player == null)
            return false;

        Vector3 offset = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        float distance = Mathf.Max(0f, wakeUpDistance);
        return offset.sqrMagnitude <= distance * distance;
    }

    void GarantirControladorDoPortao()
    {
        GameObject gate = GameObject.Find(BossGateObjectName);
        if (gate != null && gate.GetComponent<BossGateController>() == null)
            gate.AddComponent<BossGateController>();
    }

    public void RegisterSummonedSentinel(Health sentinelHealth)
    {
        if (sentinelHealth == null)
        {
            Debug.LogError("Não é possível registrar uma Sentinela sem Health.", this);
            return;
        }

        if (summonedSentinels.Contains(sentinelHealth))
            return;

        summonedSentinels.Add(sentinelHealth);
        guardingSummonedSentinels = true;
        if (health != null)
            health.invulnerable = true;
    }

    public void SetBossHealthBarVisible(bool visible)
    {
        bool show = visible && health != null && health.Current > 0;
        if (bossHealthBar != null)
            bossHealthBar.gameObject.SetActive(show);
        if (bossNameLabel != null)
            bossNameLabel.SetActive(show);
    }

    public void TryStun()
    {
        if (CanBeStunned)
            ChangeState(new StunState(this));
    }

    public void FacePlayer()
    {
        if (player == null)
            return;

        Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    public void HitPlayer(int damage, float range)
    {
        if (damage <= 0 || range < 0f || player == null || playerHealth == null)
            return;

        Vector3 offset = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        if (offset.sqrMagnitude <= range * range)
            playerHealth.TakeDamage(damage);
    }

    public void HitPlayerOnContact(int damage)
    {
        if (damage > 0 && player != null && playerHealth != null)
            playerHealth.TakeDamage(damage);
    }

    internal bool IsCurrentState(IState state)
    {
        return ReferenceEquals(currentState, state);
    }

    void OnHealthChanged(int current, int maximum)
    {
        if (Phase != 1 || current <= 0 || maximum <= 0 || current > maximum * 0.5f)
            return;

        Phase = 2;
        ChangeState(new RoarState(this));
    }

    void OnBossDeath()
    {
        CanBeStunned = false;
        SetBossHealthBarVisible(false);
        ChangeState(new DeathState(this));
    }

    void UpdateSummonedSentinelGuard()
    {
        if (!guardingSummonedSentinels)
            return;

        for (int i = 0; i < summonedSentinels.Count; i++)
        {
            Health sentinel = summonedSentinels[i];
            if (sentinel != null && sentinel.gameObject.activeInHierarchy && sentinel.Current > 0)
                return;
        }

        guardingSummonedSentinels = false;
        if (health != null)
            health.invulnerable = false;
    }

    void ResolvePlayerHealth()
    {
        if (player == null)
            return;

        playerHealth = player.GetComponent<Health>();
        if (playerHealth == null)
            playerHealth = player.GetComponentInChildren<Health>(true);
        if (playerHealth == null)
            playerHealth = player.GetComponentInParent<Health>();

        if (playerHealth == null)
            Debug.LogError("O Player precisa de um componente Health.", player);
    }

    void OnValidate()
    {
        chaseSpeed = Mathf.Max(0f, chaseSpeed);
        shieldRange = Mathf.Max(0f, shieldRange);
        chargeRange = Mathf.Max(0f, chargeRange);
        chargeSpeed = Mathf.Max(0f, chargeSpeed);
        chargeCooldown = Mathf.Max(0f, chargeCooldown);
        spikeCooldown = Mathf.Max(0f, spikeCooldown);
        shieldDamage = Mathf.Max(0, shieldDamage);
        chargeDamage = Mathf.Max(0, chargeDamage);
        wakeUpDistance = Mathf.Max(MinimumWakeUpDistance, wakeUpDistance);
        awakenTime = Mathf.Max(0f, awakenTime);
    }
}
