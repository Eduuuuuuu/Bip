using UnityEngine;

public class SleepState : BossState
{
    public SleepState(BossController boss) : base(boss) { }

    protected override void OnTick()
    {
        if (!boss.wakeUp)
            return;

        boss.wakeUp = false;
        Go(new AwakenState(boss));
    }
}

public class AwakenState : BossState
{
    public AwakenState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.health != null)
            boss.health.invulnerable = true;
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

    Vector3 lastDestination;
    bool hasDestination;

    public ChaseState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
            boss.agent.isStopped = false;
        hasDestination = false;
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

        if (distance <= boss.shieldRange)
        {
            Go(new ShieldBashState(boss));
            return;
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

        Vector3 destination = boss.player.position;
        if (hasDestination &&
            (destination - lastDestination).sqrMagnitude <
            DestinationUpdateDistance * DestinationUpdateDistance)
            return;

        if (boss.agent.SetDestination(destination))
        {
            lastDestination = destination;
            hasDestination = true;
        }
    }
}

public class ShieldBashState : BossState
{
    const float HitTime = 0.6f;
    const float Duration = 1.4f;
    const float HitRange = 4.5f;

    bool hasHit;

    public ShieldBashState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
        }

        if (boss.animator != null)
            boss.animator.SetTrigger("Strike");
    }

    protected override void OnTick()
    {
        boss.FacePlayer();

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
}

public class ChargeState : BossState
{
    const float WarningDuration = 1f;
    const float TotalDuration = 1.8f;
    const float PlayerContactRange = 1f;

    readonly int chargeCount;
    Vector3 chargeDirection;
    bool chargeStarted;
    bool hasHit;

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
        }
    }

    protected override void OnTick()
    {
        if (!chargeStarted)
        {
            boss.FacePlayer();
            if (time < WarningDuration)
                return;

            chargeDirection = Vector3.ProjectOnPlane(
                boss.player != null ? boss.player.position - boss.transform.position : boss.transform.forward,
                Vector3.up).normalized;
            if (chargeDirection.sqrMagnitude <= 0.001f)
                chargeDirection = boss.transform.forward;
            chargeStarted = true;
        }

        if (time >= TotalDuration)
        {
            FinishCharge();
            return;
        }

        TryHitPlayer();

        if (boss.agent != null && boss.agent.isOnNavMesh)
            boss.agent.Move(chargeDirection * boss.chargeSpeed * Time.deltaTime);

        TryHitPlayer();
    }

    protected override void OnExit()
    {
        if (boss.agent != null)
            boss.agent.isStopped = false;
    }

    void TryHitPlayer()
    {
        if (hasHit || boss.player == null)
            return;

        Vector3 offset = Vector3.ProjectOnPlane(
            boss.player.position - boss.transform.position,
            Vector3.up);
        if (offset.sqrMagnitude > PlayerContactRange * PlayerContactRange)
            return;

        boss.HitPlayer(boss.chargeDamage, PlayerContactRange);
        hasHit = true;
    }

    void FinishCharge()
    {
        if (chargeCount > 1)
            Go(new ChargeState(boss, chargeCount - 1));
        else
            Go(new RecoverState(boss));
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
            summonedCount++;
        }

        boss.Summoned = summonedCount == boss.summonPoints.Length;
        if (!boss.Summoned)
            Debug.LogError("Nem todas as Sentinelas foram criadas.", boss);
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
    public DeathState(BossController boss) : base(boss) { }

    protected override void OnEnter()
    {
        if (boss.agent != null)
        {
            boss.agent.isStopped = true;
            if (boss.agent.isOnNavMesh)
                boss.agent.ResetPath();
        }

        if (boss.animator != null)
            boss.animator.SetTrigger("Death");

        QuestFlags.BossDefeated = true;
        if (boss.corePrefab == null)
        {
            Debug.LogError("BossController precisa de um prefab para o núcleo.", boss);
            return;
        }

        Object.Instantiate(
            boss.corePrefab,
            boss.transform.position + Vector3.up,
            boss.transform.rotation);
    }
}
