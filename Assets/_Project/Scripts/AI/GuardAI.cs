using UnityEngine;
using UnityEngine.AI;

public enum GuardState
{
    Patrol,
    Suspicious,
    Chase,
    Attack,
    Return
}

public class GuardAI : MonoBehaviour
{
    [Header("Referências")]
    public NavMeshAgent agent;
    public Transform patrolRoute;
    public Transform player;
    public Health playerHealth;
    public Animator animator;

    [Header("Visão")]
    public float viewDistance = 12f;
    [Range(0f, 360f)] public float viewAngle = 60f;
    public float eyeHeight = 1.5f;
    public LayerMask obstacleMask = Physics.DefaultRaycastLayers;

    [Header("Patrulha")]
    public float patrolSpeed = 2f;
    public float waypointTolerance = 0.25f;
    public float turnSpeed = 360f;

    [Header("Perseguição")]
    public float chaseSpeed = 4.5f;
    public float suspicionDuration = 1f;
    public float suspicionLostSightDuration = 2f;
    public float chaseLostSightDuration = 4f;

    [Header("Ataque")]
    public float attackEnterRange = 2f;
    public float attackExitRange = 2.5f;
    public int attackDamage = 10;
    public float attackInterval = 1.5f;

    public GuardState State { get; private set; }

    Transform[] waypoints;
    int currentWaypointIndex;
    float patrolStoppingDistance;
    Vector3 chaseOffset;
    Vector3 lastSeenPosition;
    Vector3 lastDestination;
    float suspiciousVisibleSince;
    float suspiciousLostSince = -1f;
    float chaseLostSince = -1f;
    float nextAttackTime;
    bool hasDestination;
    bool stateInitialized;
    bool warnedDestinationFailure;

    void Start()
    {
        if (name == "Sentinela_A" || name == "Sentinela_B" ||
            name == "Sentinela_C" || name == "Sentinela_D")
            viewAngle = 360f;

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("GuardAI precisa de um NavMeshAgent no mesmo objeto.", this);
            enabled = false;
            return;
        }

        if (patrolRoute == null)
        {
            Debug.LogError("GuardAI precisa receber sua rota de patrulha.", this);
            enabled = false;
            return;
        }

        waypoints = new Transform[patrolRoute.childCount];
        for (int i = 0; i < patrolRoute.childCount; i++)
            waypoints[i] = patrolRoute.GetChild(i);

        if (waypoints.Length == 0)
        {
            Debug.LogError("A rota de patrulha não possui waypoints.", patrolRoute);
            enabled = false;
            return;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null)
        {
            Debug.LogError("GuardAI não encontrou um objeto com a tag Player.", this);
            enabled = false;
            return;
        }

        if (playerHealth == null)
            playerHealth = player.GetComponent<Health>();
        if (playerHealth == null)
            playerHealth = player.GetComponentInChildren<Health>(true);
        if (playerHealth == null)
            playerHealth = player.GetComponentInParent<Health>();

        if (playerHealth == null)
        {
            Debug.LogError("O objeto Player precisa ter um componente Health.", player);
            enabled = false;
            return;
        }

        animator = animator != null ? animator : GetComponentInChildren<Animator>(true);
        if (animator == null)
            Debug.LogWarning("GuardAI não encontrou um Animator para atualizar o parâmetro Speed.", this);

        ExcludePlayerLayersFromObstacleMask();
        if (!agent.isOnNavMesh)
        {
            Debug.LogError("GuardAI está fora do NavMesh; reposicione a sentinela sobre uma área navegável.", this);
            enabled = false;
            return;
        }

        patrolStoppingDistance = agent.stoppingDistance;
        agent.updateRotation = false;
        currentWaypointIndex = 0;
        ChangeState(GuardState.Patrol);
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        bool seesPlayer = CanSeePlayer(out float playerDistance);
        if (seesPlayer)
            lastSeenPosition = player.position;

        switch (State)
        {
            case GuardState.Patrol:
                UpdatePatrol(seesPlayer);
                break;
            case GuardState.Suspicious:
                UpdateSuspicious(seesPlayer);
                break;
            case GuardState.Chase:
                UpdateChase(seesPlayer, playerDistance);
                break;
            case GuardState.Attack:
                UpdateAttack(playerDistance);
                break;
            case GuardState.Return:
                UpdateReturn(seesPlayer);
                break;
        }

        if (animator != null)
        {
            float normalizedSpeed = Mathf.Clamp01(agent.velocity.magnitude / Mathf.Max(chaseSpeed, 0.01f));
            animator.SetFloat("Speed", normalizedSpeed, 0.1f, Time.deltaTime);
        }
    }

    void UpdatePatrol(bool seesPlayer)
    {
        if (seesPlayer)
        {
            ChangeState(GuardState.Suspicious);
            return;
        }

        Vector3 destination = waypoints[currentWaypointIndex].position;
        MoveTo(destination);
        Face(destination);
        if (!Reached(destination))
            return;

        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        MoveTo(waypoints[currentWaypointIndex].position);
    }

    void UpdateSuspicious(bool seesPlayer)
    {
        Face(lastSeenPosition);
        if (seesPlayer)
        {
            if (suspiciousVisibleSince < 0f)
                suspiciousVisibleSince = Time.time;
            suspiciousLostSince = -1f;
            if (Time.time - suspiciousVisibleSince >= suspicionDuration)
                ChangeState(GuardState.Chase);
            return;
        }

        suspiciousVisibleSince = -1f;
        if (suspiciousLostSince < 0f)
            suspiciousLostSince = Time.time;
        if (Time.time - suspiciousLostSince >= suspicionLostSightDuration)
            ChangeState(GuardState.Return);
    }

    void UpdateChase(bool seesPlayer, float playerDistance)
    {
        if (seesPlayer)
        {
            chaseLostSince = -1f;
            if (playerDistance <= attackEnterRange)
            {
                ChangeState(GuardState.Attack);
                return;
            }
        }
        else
        {
            if (chaseLostSince < 0f)
                chaseLostSince = Time.time;
            if (Time.time - chaseLostSince >= chaseLostSightDuration)
            {
                ChangeState(GuardState.Return);
                return;
            }
        }

        Vector3 targetPosition = seesPlayer ? player.position : lastSeenPosition;
        MoveTo(GetChaseDestination(targetPosition));
        Face(lastSeenPosition);
    }

    void UpdateAttack(float playerDistance)
    {
        Face(player.position);
        if (playerDistance > attackExitRange)
        {
            ChangeState(GuardState.Chase);
            return;
        }

        if (Time.time < nextAttackTime)
            return;

        playerHealth.TakeDamage(attackDamage);
        nextAttackTime = Time.time + attackInterval;
    }

    void UpdateReturn(bool seesPlayer)
    {
        if (seesPlayer)
        {
            ChangeState(GuardState.Chase);
            return;
        }

        Vector3 destination = waypoints[currentWaypointIndex].position;
        MoveTo(destination);
        Face(destination);
        if (Reached(destination))
            ChangeState(GuardState.Patrol);
    }

    void ChangeState(GuardState next)
    {
        if (stateInitialized && State == next)
            return;

        GuardState previous = State;
        bool hadPreviousState = stateInitialized;
        State = next;
        stateInitialized = true;

        if (hadPreviousState)
            Debug.Log($"{name}: {previous} -> {next}", this);

        switch (next)
        {
            case GuardState.Patrol:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                agent.stoppingDistance = patrolStoppingDistance;
                MoveTo(waypoints[currentWaypointIndex].position);
                break;
            case GuardState.Suspicious:
                agent.isStopped = true;
                suspiciousVisibleSince = Time.time;
                suspiciousLostSince = -1f;
                break;
            case GuardState.Chase:
            {
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                agent.stoppingDistance = 0.1f;
                chaseLostSince = -1f;
                Vector3 approachDirection = Vector3.ProjectOnPlane(
                    transform.position - player.position,
                    Vector3.up);
                if (approachDirection.sqrMagnitude < 0.001f)
                    approachDirection = -Vector3.ProjectOnPlane(player.forward, Vector3.up);
                if (approachDirection.sqrMagnitude < 0.001f)
                    approachDirection = -transform.forward;

                float approachDistance = Mathf.Min(1.25f, Mathf.Max(0.5f, attackEnterRange * 0.65f));
                chaseOffset = approachDirection.normalized * approachDistance;
                MoveTo(GetChaseDestination(lastSeenPosition));
                break;
            }
            case GuardState.Attack:
                agent.isStopped = true;
                nextAttackTime = Time.time;
                break;
            case GuardState.Return:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                agent.stoppingDistance = patrolStoppingDistance;
                MoveTo(waypoints[currentWaypointIndex].position);
                break;
        }
    }

    bool CanSeePlayer(out float horizontalDistance)
    {
        horizontalDistance = 0f;
        if (player == null || playerHealth.Current <= 0)
            return false;

        Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        horizontalDistance = direction.magnitude;
        if (horizontalDistance > viewDistance)
            return false;
        if (horizontalDistance > 0.001f &&
            Vector3.Angle(transform.forward, direction) > viewAngle * 0.5f)
            return false;

        Vector3 eyes = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up;
        if (Physics.Linecast(
            eyes,
            target,
            out RaycastHit hit,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return hit.transform == player ||
                   hit.transform.IsChildOf(player) ||
                   hit.collider.GetComponentInParent<Health>() == playerHealth;
        }

        return true;
    }

    Vector3 GetChaseDestination(Vector3 targetPosition)
    {
        Vector3 destination = targetPosition + chaseOffset;
        if (NavMesh.SamplePosition(
            destination,
            out NavMeshHit hit,
            Mathf.Max(1f, attackEnterRange),
            agent.areaMask))
            return hit.position;

        return targetPosition;
    }

    void ExcludePlayerLayersFromObstacleMask()
    {
        int mask = obstacleMask.value;
        int namedPlayerLayer = LayerMask.NameToLayer("Player");
        if (namedPlayerLayer >= 0)
            mask &= ~(1 << namedPlayerLayer);

        obstacleMask = mask;
    }

    void MoveTo(Vector3 destination)
    {
        if (hasDestination && (destination - lastDestination).sqrMagnitude < 0.04f)
            return;

        if (!agent.SetDestination(destination))
        {
            if (!warnedDestinationFailure)
            {
                Debug.LogWarning("GuardAI não conseguiu definir um destino no NavMesh.", this);
                warnedDestinationFailure = true;
            }
            return;
        }

        lastDestination = destination;
        hasDestination = true;
        warnedDestinationFailure = false;
    }

    bool Reached(Vector3 destination)
    {
        if (agent.pathPending)
            return false;

        float tolerance = Mathf.Max(waypointTolerance, agent.stoppingDistance);
        if (agent.hasPath && agent.remainingDistance <= tolerance)
            return true;

        Vector3 difference = Vector3.ProjectOnPlane(transform.position - destination, Vector3.up);
        return difference.magnitude <= tolerance;
    }

    void Face(Vector3 target)
    {
        Vector3 direction = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
        if (direction.sqrMagnitude <= 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 previousPoint = Vector3.zero;
        int segments = 24;

        for (int i = 0; i <= segments; i++)
        {
            float angle = -viewAngle * 0.5f + viewAngle * i / segments;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            Vector3 point = origin + direction * viewDistance;
            if (i == 0 || i == segments)
                Gizmos.DrawLine(origin, point);
            if (i > 0)
                Gizmos.DrawLine(previousPoint, point);
            previousPoint = point;
        }
    }

    void OnValidate()
    {
        viewDistance = Mathf.Max(0f, viewDistance);
        eyeHeight = Mathf.Max(0f, eyeHeight);
        patrolSpeed = Mathf.Max(0f, patrolSpeed);
        chaseSpeed = Mathf.Max(0.01f, chaseSpeed);
        waypointTolerance = Mathf.Max(0.01f, waypointTolerance);
        suspicionDuration = Mathf.Max(0f, suspicionDuration);
        suspicionLostSightDuration = Mathf.Max(0f, suspicionLostSightDuration);
        chaseLostSightDuration = Mathf.Max(0f, chaseLostSightDuration);
        attackEnterRange = Mathf.Max(0f, attackEnterRange);
        attackExitRange = Mathf.Max(attackEnterRange, attackExitRange);
        attackDamage = Mathf.Max(0, attackDamage);
        attackInterval = Mathf.Max(0.1f, attackInterval);
        turnSpeed = Mathf.Max(0f, turnSpeed);

        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0)
            obstacleMask.value &= ~(1 << playerLayer);
    }
}
