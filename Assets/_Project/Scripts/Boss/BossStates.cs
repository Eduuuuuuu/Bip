using UnityEngine;
using UnityEngine.AI;

public class SleepState : BossState
{
    public SleepState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.health != null)
            boss.health.invulnerable = true;
    }

    protected override void OnTick()
    {
        if (!boss.IsPlayerWithinWakeUpDistance())
            return;

        Go(new AwakenState(boss));
    }
}

public class AwakenState : BossState
{
    public AwakenState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.health != null)
        {
            boss.health.Heal(boss.health.maxHealth);
            boss.health.invulnerable = true;
        }
        boss.SetBossHealthBarVisible(true);
        if (boss.bossHealthBar != null && boss.health != null)
            boss.bossHealthBar.SetHealth(boss.health);
        if (boss.animator != null)
            boss.animator.SetTrigger("Awaken");
        if (boss.agent != null)
            boss.agent.isStopped = true;

        ChaseAfter(boss.awakenTime);
    }

    protected override void OnExit()
    {
        if (boss.health != null)
            boss.health.invulnerable = false;
        if (boss.agent != null)
            boss.agent.isStopped = false;
    }
}

public class ChaseState : BossState
{
    const float DestinationUpdateDistance = 0.5f;
    const float ShieldAttackInterval = 1.4f;

    Vector3 lastPlayerPosition;
    bool hasPathAttempt;
    bool warnedIncompletePath;
    float nextShieldAttackTime;
    readonly NavMeshPath chasePath = new NavMeshPath();

    public ChaseState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = false;
            boss.agent.stoppingDistance = Mathf.Min(
                1.5f,
                Mathf.Max(0.5f, boss.shieldRange * 0.35f));
        }
        nextShieldAttackTime = Time.time;
        hasPathAttempt = false;
        warnedIncompletePath = false;
    }

    protected override void OnTick()
    {
        if (boss.player == null)
            return;

        boss.FacePlayer();
        UpdateDestination();

        float distance = Vector3.ProjectOnPlane(
            boss.player.position - boss.transform.position,
            Vector3.up).magnitude;

        if (distance <= boss.shieldRange && Time.time >= nextShieldAttackTime)
        {
            boss.HitPlayer(boss.shieldDamage, boss.shieldRange + 0.5f);
            if (boss.animator != null)
                boss.animator.SetTrigger("Strike");
            nextShieldAttackTime = Time.time + ShieldAttackInterval;
        }

        if (boss.Phase == 2 && !boss.Summoned)
        {
            Go(new SummonState(boss));
            return;
        }

        if (boss.Phase == 2 && Time.time >= boss.NextSpikes)
        {
            Go(new SpikeRainState(boss));
            return;
        }

        if (distance >= boss.chargeRange && Time.time >= boss.NextCharge)
        {
            boss.NextCharge = Time.time + boss.chargeCooldown;
            int chargeCount = boss.Phase == 1 ? 1 : 2;
            Go(new ChargeState(boss, chargeCount));
        }
    }

    void UpdateDestination()
    {
        if (boss.agent == null || !boss.agent.isOnNavMesh)
            return;

        Vector3 playerPosition = boss.player.position;
        if (hasPathAttempt &&
            (playerPosition - lastPlayerPosition).sqrMagnitude <
            DestinationUpdateDistance * DestinationUpdateDistance)
            return;

        if (!NavMesh.SamplePosition(
            playerPosition,
            out NavMeshHit hit,
            2f,
            boss.agent.areaMask))
        {
            if (!warnedIncompletePath)
            {
                Debug.LogWarning(
                    $"Player sem ponto de NavMesh em até 2 m. Player={playerPosition}, boss={boss.agent.nextPosition}, tipo={boss.agent.agentTypeID}, áreas={boss.agent.areaMask}.",
                    boss);
                warnedIncompletePath = true;
            }

            RecordPathAttempt(playerPosition);
            return;
        }

        Vector3 destination = hit.position;

        bool pathCalculated = boss.agent.CalculatePath(destination, chasePath);
        if (!pathCalculated || chasePath.status != NavMeshPathStatus.PathComplete)
        {
            if (!warnedIncompletePath)
            {
                Debug.LogWarning(
                    $"NavMesh do boss não encontrou caminho completo até o Player ({chasePath.status}). Player={playerPosition}, destino={destination}, boss={boss.agent.nextPosition}, tipo={boss.agent.agentTypeID}, áreas={boss.agent.areaMask}.",
                    boss);
                warnedIncompletePath = true;
            }

            RecordPathAttempt(playerPosition);
            return;
        }

        warnedIncompletePath = false;
        if (!boss.agent.SetDestination(destination))
        {
            RecordPathAttempt(playerPosition);
            return;
        }

        RecordPathAttempt(playerPosition);
    }

    void RecordPathAttempt(Vector3 playerPosition)
    {
        lastPlayerPosition = playerPosition;
        hasPathAttempt = true;
    }
}

public class ShieldBashState : BossState
{
    const float HitTime = 0.35f;
    const float Duration = 1.4f;
    const float HitRange = 4.5f;
    const float LungeSpeed = 8f;
    const float LungeStopDistance = 1f;
    const float MaximumLungeDistance = 1.5f;

    bool hasHit;
    float lungeDistanceRemaining;

    public ShieldBashState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
            boss.agent.isStopped = false;
        }

        float distance = boss.player != null
            ? Vector3.ProjectOnPlane(
                boss.player.position - boss.transform.position,
                Vector3.up).magnitude
            : 0f;
        lungeDistanceRemaining = Mathf.Min(
            MaximumLungeDistance,
            Mathf.Max(0f, distance - LungeStopDistance));

        if (boss.animator != null)
            boss.animator.SetTrigger("Strike");
    }

    protected override void OnTick()
    {
        boss.FacePlayer();
        AdvanceTowardPlayer();

        if (!hasHit && time >= HitTime)
        {
            boss.HitPlayer(boss.shieldDamage, HitRange);
            hasHit = true;
        }

        if (time >= Duration)
            Go(new ChaseState(boss));
    }

    protected override void OnExit()
    {
        if (boss.agent != null)
            boss.agent.isStopped = false;
    }

    void AdvanceTowardPlayer()
    {
        if (time >= HitTime || lungeDistanceRemaining <= 0.001f ||
            boss.player == null || boss.agent == null || !boss.agent.isOnNavMesh)
            return;

        Vector3 direction = Vector3.ProjectOnPlane(
            boss.player.position - boss.transform.position,
            Vector3.up);
        if (direction.sqrMagnitude <= 0.001f)
            return;
        direction.Normalize();

        float stepDistance = Mathf.Min(
            LungeSpeed * Time.deltaTime,
            lungeDistanceRemaining);
        Vector3 currentPosition = boss.agent.nextPosition;
        Vector3 destination = currentPosition + direction * stepDistance;
        Vector3 movement = destination - currentPosition;
        if (NavMesh.Raycast(
            currentPosition,
            destination,
            out NavMeshHit hit,
            boss.agent.areaMask))
            movement = hit.position - currentPosition;

        if (movement.sqrMagnitude <= 0.0001f)
        {
            lungeDistanceRemaining = 0f;
            return;
        }

        boss.agent.Move(movement);
        lungeDistanceRemaining = Mathf.Max(
            0f,
            lungeDistanceRemaining - movement.magnitude);
    }
}

public class ChargeState : BossState
{
    const float WarningDuration = 1f;
    const float TotalDuration = 1.8f;
    const float WarningLength = 10f;
    const float WarningWidth = 2.2f;

    readonly int chargeCount;
    Vector3 chargeDirection;
    GameObject chargeWarning;
    Collider bossCollider;
    Collider[] playerColliders;
    bool chargeStarted;
    bool hasHit;
    float chargeDistanceRemaining;

    public ChargeState(BossController boss, int chargeCount) : base(boss)
    {
        this.chargeCount = Mathf.Max(1, chargeCount);
    }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
            boss.agent.isStopped = false;
        }

        bossCollider = boss.GetComponent<Collider>();
        playerColliders = boss.player != null
            ? boss.player.GetComponentsInChildren<Collider>(true)
            : new Collider[0];
        if (bossCollider == null || playerColliders.Length == 0)
            Debug.LogError("A investida precisa dos colliders do boss e do Player para detectar contato.", boss);

        boss.FacePlayer();
        if (boss.animator != null)
            boss.animator.SetTrigger("Charge");
        chargeDirection = GetChargeDirection();
        CreateChargeWarning();
    }

    protected override void OnTick()
    {
        if (!chargeStarted)
        {
            boss.FacePlayer();
            UpdateChargeWarning();
            if (time < WarningDuration)
                return;

            chargeDirection = GetChargeDirection();
            chargeStarted = true;
            boss.transform.rotation = Quaternion.LookRotation(chargeDirection, Vector3.up);
            chargeDistanceRemaining = GetChargeDistance();
            DestroyChargeWarning();
        }

        if (time >= TotalDuration)
        {
            FinishCharge();
            return;
        }

        TryHitPlayer();
        if (hasHit)
        {
            FinishCharge();
            return;
        }

        if (boss.agent == null || !boss.agent.isOnNavMesh)
        {
            FinishCharge();
            return;
        }

        float stepDistance = Mathf.Min(
            Mathf.Max(0f, boss.chargeSpeed) * Time.deltaTime,
            chargeDistanceRemaining);
        if (stepDistance <= 0.001f)
        {
            FinishCharge();
            return;
        }

        Vector3 currentPosition = boss.agent.nextPosition;
        Vector3 destination = currentPosition + chargeDirection * stepDistance;
        Vector3 movement = destination - currentPosition;
        if (NavMesh.Raycast(
            currentPosition,
            destination,
            out NavMeshHit hit,
            boss.agent.areaMask))
            movement = hit.position - currentPosition;

        if (movement.sqrMagnitude <= 0.0001f)
        {
            FinishCharge();
            return;
        }

        boss.agent.Move(movement);
        chargeDistanceRemaining = Mathf.Max(0f, chargeDistanceRemaining - movement.magnitude);
        TryHitPlayer();
        if (hasHit || chargeDistanceRemaining <= 0.001f)
            FinishCharge();
    }

    protected override void OnExit()
    {
        DestroyChargeWarning();
        if (boss.agent != null)
            boss.agent.isStopped = false;
    }

    void TryHitPlayer()
    {
        if (hasHit || bossCollider == null || playerColliders == null)
            return;

        for (int i = 0; i < playerColliders.Length; i++)
        {
            Collider playerCollider = playerColliders[i];
            if (playerCollider == null || !playerCollider.enabled ||
                !playerCollider.gameObject.activeInHierarchy || playerCollider.isTrigger)
                continue;

            bool touching = Physics.ComputePenetration(
                bossCollider,
                bossCollider.transform.position,
                bossCollider.transform.rotation,
                playerCollider,
                playerCollider.transform.position,
                playerCollider.transform.rotation,
                out _,
                out _);
            if (!touching)
                continue;

            boss.HitPlayerOnContact(boss.chargeDamage);
            hasHit = true;
            return;
        }
    }

    void FinishCharge()
    {
        if (chargeCount > 1)
            Go(new ChargeState(boss, chargeCount - 1));
        else
            Go(new RecoverState(boss));
    }

    Vector3 GetChargeDirection()
    {
        Vector3 direction = Vector3.ProjectOnPlane(
            boss.player != null ? boss.player.position - boss.transform.position : boss.transform.forward,
            Vector3.up);
        return direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : boss.transform.forward;
    }

    float GetChargeDistance()
    {
        if (boss.player == null)
            return 0f;

        float distance = Vector3.ProjectOnPlane(
            boss.player.position - boss.transform.position,
            Vector3.up).magnitude;
        float playerRadius = 0f;
        if (playerColliders != null)
        {
            for (int i = 0; i < playerColliders.Length; i++)
            {
                Collider playerCollider = playerColliders[i];
                if (playerCollider == null || !playerCollider.enabled ||
                    !playerCollider.gameObject.activeInHierarchy || playerCollider.isTrigger)
                    continue;

                playerRadius = Mathf.Max(
                    playerRadius,
                    Mathf.Max(playerCollider.bounds.extents.x, playerCollider.bounds.extents.z));
            }
        }

        float bossRadius = bossCollider != null
            ? Mathf.Max(bossCollider.bounds.extents.x, bossCollider.bounds.extents.z)
            : 0.5f;
        float stopDistance = Mathf.Max(0.5f, (bossRadius + playerRadius) * 0.85f);
        return Mathf.Max(0f, distance - stopDistance);
    }

    void CreateChargeWarning()
    {
        Transform warningSource = boss.spikePrefab != null
            ? boss.spikePrefab.transform.Find("Warning")
            : null;
        Renderer sourceRenderer = warningSource != null
            ? warningSource.GetComponent<Renderer>()
            : null;
        if (sourceRenderer == null)
        {
            Debug.LogError("A investida precisa do visual Warning do prefab de espinhos.", boss);
            return;
        }

        chargeWarning = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chargeWarning.name = "ChargeWarning";
        Collider warningCollider = chargeWarning.GetComponent<Collider>();
        if (warningCollider != null)
            Object.Destroy(warningCollider);
        chargeWarning.GetComponent<Renderer>().sharedMaterial = sourceRenderer.sharedMaterial;
        chargeWarning.transform.localScale = new Vector3(WarningWidth, 0.04f, WarningLength);
        UpdateChargeWarning();
    }

    void UpdateChargeWarning()
    {
        if (chargeWarning == null)
            return;

        chargeDirection = GetChargeDirection();
        Vector3 groundStart = bossCollider != null
            ? new Vector3(
                bossCollider.bounds.center.x,
                bossCollider.bounds.min.y + 0.02f,
                bossCollider.bounds.center.z)
            : boss.transform.position + Vector3.up * 0.02f;
        chargeWarning.transform.SetPositionAndRotation(
            groundStart + chargeDirection * (WarningLength * 0.5f),
            Quaternion.LookRotation(chargeDirection, Vector3.up));
    }

    void DestroyChargeWarning()
    {
        if (chargeWarning == null)
            return;

        Object.Destroy(chargeWarning);
        chargeWarning = null;
    }
}

public class RecoverState : BossState
{
    const float Duration = 1.5f;

    public RecoverState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        boss.CanBeStunned = true;
        ChaseAfter(Duration);
    }

    protected override void OnExit()
    {
        boss.CanBeStunned = false;
    }
}

public class StunState : BossState
{
    const float Duration = 3f;

    public StunState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        boss.CanBeStunned = false;
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
        }

        if (boss.animator != null)
            boss.animator.SetTrigger("Stunned");
        if (boss.health != null)
            boss.health.damageMultiplier = 2f;

        ChaseAfter(Duration);
    }

    protected override void OnExit()
    {
        if (boss.agent != null)
            boss.agent.isStopped = false;
        if (boss.health != null)
            boss.health.damageMultiplier = 1f;
    }
}

public class SpikeRainState : BossState
{
    const int MarkerCount = 5;
    const float SpawnRadius = 4f;
    const float Duration = 1.2f;

    public SpikeRainState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
        }

        if (boss.animator != null)
            boss.animator.SetTrigger("Slam");

        boss.NextSpikes = Time.time + boss.spikeCooldown;
        SpawnMarkers();
        ChaseAfter(Duration);
    }

    protected override void OnExit()
    {
        if (boss.agent != null)
            boss.agent.isStopped = false;
    }

    void SpawnMarkers()
    {
        if (boss.player == null)
        {
            Debug.LogError("SpikeRainState precisa de uma referência ao Player.", boss);
            return;
        }

        if (boss.spikePrefab == null)
        {
            Debug.LogError("BossController precisa de um prefab para os espinhos.", boss);
            return;
        }

        Vector3 playerPosition = boss.player.position;
        for (int i = 0; i < MarkerCount; i++)
        {
            Vector2 offset = Random.insideUnitCircle * SpawnRadius;
            Vector3 position = playerPosition + new Vector3(offset.x, 0f, offset.y);
            GameObject marker = Object.Instantiate(
                boss.spikePrefab,
                position,
                Quaternion.identity);
            if (marker.GetComponent<SpikeMarker>() == null)
                marker.AddComponent<SpikeMarker>();
        }
    }
}

public class RoarState : BossState
{
    const float Duration = 2f;

    public RoarState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
        }

        if (boss.health != null)
            boss.health.invulnerable = true;
        if (boss.animator != null)
            boss.animator.SetTrigger("Roar");

        ChaseAfter(Duration);
    }

    protected override void OnExit()
    {
        if (boss.agent != null)
            boss.agent.isStopped = false;
        if (boss.health != null)
            boss.health.invulnerable = false;
    }
}

public class SummonState : BossState
{
    const float Duration = 1.5f;

    public SummonState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
        }

        if (boss.animator != null)
            boss.animator.SetTrigger("Summon");

        SummonSentinels();
        ChaseAfter(Duration);
    }

    protected override void OnExit()
    {
        if (boss.agent != null)
            boss.agent.isStopped = false;
    }

    void SummonSentinels()
    {
        if (boss.guardPrefab == null)
        {
            Debug.LogError("BossController precisa de um prefab de Sentinela.", boss);
            return;
        }

        if (boss.summonPoints == null || boss.summonPoints.Length == 0)
        {
            Debug.LogError("BossController precisa de ao menos um summonPoint.", boss);
            return;
        }

        for (int i = 0; i < boss.summonPoints.Length; i++)
        {
            if (boss.summonPoints[i] == null)
            {
                Debug.LogError($"summonPoints[{i}] não foi atribuído.", boss);
                return;
            }
        }

        if (!TryGetArenaViewDistance(out float arenaViewDistance))
            return;

        Transform patrolRoute = CreatePatrolRoute();
        int summonedCount = 0;
        for (int i = 0; i < boss.summonPoints.Length; i++)
        {
            Transform point = boss.summonPoints[i];
            GameObject sentinel = Object.Instantiate(
                boss.guardPrefab,
                point.position,
                point.rotation);
            if (sentinel == null)
            {
                Debug.LogError($"Não foi possível criar a Sentinela no summonPoint {i}.", boss);
                continue;
            }

            GuardAI guardAI = sentinel.GetComponent<GuardAI>();
            if (guardAI == null)
                guardAI = sentinel.GetComponentInChildren<GuardAI>(true);
            if (guardAI == null)
                guardAI = sentinel.AddComponent<GuardAI>();

            guardAI.patrolRoute = patrolRoute;
            guardAI.player = boss.player;
            guardAI.viewDistance = arenaViewDistance;
            guardAI.viewAngle = 360f;

            Health sentinelHealth = sentinel.GetComponent<Health>();
            if (sentinelHealth == null)
                Debug.LogError("O prefab da Sentinela invocada precisa ter Health no objeto raiz.", sentinel);
            else
            {
                HealthBarFactory.CreateWorldSpace(sentinel.transform, sentinelHealth, boss.player);
                boss.RegisterSummonedSentinel(sentinelHealth);
            }

            summonedCount++;
        }

        boss.Summoned = summonedCount == boss.summonPoints.Length;
        if (!boss.Summoned)
            Debug.LogError("Nem todas as Sentinelas foram criadas.", boss);
    }

    bool TryGetArenaViewDistance(out float viewDistance)
    {
        NavMeshTriangulation navMesh = NavMesh.CalculateTriangulation();
        if (navMesh.vertices == null || navMesh.vertices.Length == 0)
        {
            Debug.LogError("Não foi possível definir a detecção das Sentinelas: a arena não possui NavMesh.", boss);
            viewDistance = 0f;
            return false;
        }

        Bounds arenaBounds = new Bounds(navMesh.vertices[0], Vector3.zero);
        for (int i = 1; i < navMesh.vertices.Length; i++)
            arenaBounds.Encapsulate(navMesh.vertices[i]);

        viewDistance = arenaBounds.size.magnitude + 2f;
        return true;
    }

    Transform CreatePatrolRoute()
    {
        GameObject route = new GameObject($"{boss.name}_SummonRoute");
        for (int i = 0; i < boss.summonPoints.Length; i++)
        {
            GameObject waypoint = new GameObject($"Waypoint_{i + 1}");
            waypoint.transform.SetParent(route.transform, false);
            waypoint.transform.position = boss.summonPoints[i].position;
        }

        return route.transform;
    }
}

public class DeathState : BossState
{
    const float ExplosionLifetime = 2f;

    public DeathState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
        }

        QuestFlags.BossDefeated = true;
        if (boss.corePrefab == null)
            Debug.LogError("BossController precisa de um prefab para o núcleo.", boss);
        else
        {
            GameObject core = Object.Instantiate(
                boss.corePrefab,
                boss.transform.position + Vector3.up,
                boss.transform.rotation);
            if (core.GetComponent<CoreInteraction>() == null)
                core.AddComponent<CoreInteraction>();
        }

        CriarExplosao();
        Object.Destroy(boss.gameObject);
    }

    void CriarExplosao()
    {
        Renderer[] renderers = boss.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(boss.transform.position, Vector3.one);
        bool hasBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            if (!hasBounds)
            {
                bounds = renderers[i].bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        GameObject effectObject = new GameObject("BossDeathExplosion");
        effectObject.transform.position = bounds.center;

        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        float scale = Mathf.Max(1f, bounds.extents.magnitude * 0.6f);
        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.15f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f * scale, 6f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f * scale, 0.65f * scale);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.9f, 0.3f),
            new Color(1f, 0.12f, 0.025f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, 48)
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f * scale;
        shape.radiusThickness = 0f;
        shape.randomDirectionAmount = 0.35f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.9f, 0.3f), 0f),
                new GradientColorKey(new Color(1f, 0.12f, 0.025f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null)
            Debug.LogError("Não foi encontrado um shader compatível com a explosão do boss.", boss);
        else
        {
            Material explosionMaterial = new Material(particleShader);
            if (explosionMaterial.HasProperty("_BaseColor"))
                explosionMaterial.SetColor("_BaseColor", Color.white);
            if (explosionMaterial.HasProperty("_Color"))
                explosionMaterial.SetColor("_Color", Color.white);
            particleRenderer.sharedMaterial = explosionMaterial;
            Object.Destroy(explosionMaterial, ExplosionLifetime);
        }

        particles.Play();
        Object.Destroy(effectObject, ExplosionLifetime);
    }
}
