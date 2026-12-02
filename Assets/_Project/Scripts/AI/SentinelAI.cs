using UnityEngine;
using UnityEngine.AI;

public class SentinelAI : MonoBehaviour
{
    public enum SentinelState
    {
        Patrol,
        Suspicion,
        Chase,
        Attack,
        Return
    }

    [Header("Referências")]
    public Transform patrolRoute;
    public Transform playerTarget;

    [Header("Visão")]
    public float sightRange = 12f;
    [Range(0f, 360f)] public float fieldOfView = 120f;
    public LayerMask visionMask = Physics.DefaultRaycastLayers;

    [Header("Tempos")]
    public float suspicionDuration = 1f;
    public float suspicionLostSightDuration = 2f;
    public float chaseLostSightDuration = 4f;

    [Header("Movimento")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float waypointTolerance = 0.25f;
    public float turnSpeed = 360f;

    [Header("Ataque")]
    public float attackEnterRange = 2f;
    public float attackExitRange = 2.5f;
    public int attackDamage = 20;
    public float attackInterval = 1.5f;

    public SentinelState CurrentState { get; private set; }

    NavMeshAgent agent;
    Collider sentinelCollider;
    Collider playerCollider;
    Health playerHealth;
    Transform[] waypoints;
    int currentWaypointIndex;
    int returnWaypointIndex;
    Vector3 lastSeenPosition;
    Vector3 lastDestination;
    float lastSeenTime;
    float suspicionVisibleSince;
    float nextAttackTime;
    bool wasVisibleLastFrame;
    bool hasDestination;
    bool warnedDestinationFailure;
    bool initialized;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        sentinelCollider = GetComponent<Collider>();
    }

    void Start()
    {
        if (agent == null)
        {
            Debug.LogError("SentinelAI precisa de um NavMeshAgent no mesmo objeto.", this);
            enabled = false;
            return;
        }

        if (patrolRoute == null)
        {
            Debug.LogError("SentinelAI precisa receber sua rota de patrulha.", this);
            enabled = false;
            return;
        }

        waypoints = new Transform[patrolRoute.childCount];
        for (int i = 0; i < patrolRoute.childCount; i++)
            waypoints[i] = patrolRoute.GetChild(i);

        if (waypoints.Length == 0)
        {
            Debug.LogError("A rota de patrulha da sentinela não possui waypoints.", patrolRoute);
            enabled = false;
            return;
        }

        if (playerTarget == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                playerTarget = playerObject.transform;
        }

        if (playerTarget == null)
        {
            Debug.LogError("SentinelAI não encontrou um objeto com a tag Player.", this);
            enabled = false;
            return;
        }

        playerHealth = playerTarget.GetComponent<Health>();
        if (playerHealth == null)
            playerHealth = playerTarget.GetComponentInChildren<Health>(true);
        if (playerHealth == null)
            playerHealth = playerTarget.GetComponentInParent<Health>();

        if (playerHealth == null)
        {
            Debug.LogError("O objeto Player precisa ter um componente Health.", playerTarget);
            enabled = false;
            return;
        }

        playerCollider = playerTarget.GetComponent<Collider>();
        if (playerCollider == null)
            playerCollider = playerTarget.GetComponentInChildren<Collider>();

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("SentinelAI está fora do NavMesh; reposicione a sentinela sobre uma área navegável.", this);
            enabled = false;
            return;
        }

        agent.updateRotation = false;
        agent.isStopped = false;
        agent.speed = patrolSpeed;
        CurrentState = SentinelState.Patrol;
        currentWaypointIndex = 0;
        initialized = true;
        MoveTo(waypoints[currentWaypointIndex].position);
    }

    void Update()
    {
        if (!initialized)
            return;

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("NavMeshAgent da sentinela saiu do NavMesh.", this);
            enabled = false;
            return;
        }

        bool canSeePlayer = CanSeePlayer(out float playerDistance);
        if (canSeePlayer)
        {
            lastSeenPosition = playerTarget.position;
            lastSeenTime = Time.time;
        }

        switch (CurrentState)
        {
            case SentinelState.Patrol:
                UpdatePatrol(canSeePlayer);
                break;
            case SentinelState.Suspicion:
                UpdateSuspicion(canSeePlayer);
                break;
            case SentinelState.Chase:
                UpdateChase(canSeePlayer, playerDistance);
                break;
            case SentinelState.Attack:
                UpdateAttack(canSeePlayer, playerDistance);
                break;
            case SentinelState.Return:
                UpdateReturn(canSeePlayer);
                break;
        }

        wasVisibleLastFrame = canSeePlayer;
    }

    void UpdatePatrol(bool canSeePlayer)
    {
        if (canSeePlayer)
        {
            ChangeState(SentinelState.Suspicion);
            Face(playerTarget.position);
            return;
        }

        Transform waypoint = waypoints[currentWaypointIndex];
        MoveTo(waypoint.position);
        Face(waypoint.position);

        if (!Reached(waypoint.position))
            return;

        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        MoveTo(waypoints[currentWaypointIndex].position);
    }

    void UpdateSuspicion(bool canSeePlayer)
    {
        if (canSeePlayer)
        {
            if (!wasVisibleLastFrame)
                suspicionVisibleSince = Time.time;

            Face(playerTarget.position);
            if (Time.time - suspicionVisibleSince >= suspicionDuration)
                ChangeState(SentinelState.Chase);
            return;
        }

        Face(lastSeenPosition);
        if (Time.time - lastSeenTime >= suspicionLostSightDuration)
            ChangeState(SentinelState.Return);
    }

    void UpdateChase(bool canSeePlayer, float playerDistance)
    {
        if (!canSeePlayer)
        {
            if (Time.time - lastSeenTime >= chaseLostSightDuration)
            {
                ChangeState(SentinelState.Return);
                return;
            }

            MoveTo(lastSeenPosition);
            Face(lastSeenPosition);
            return;
        }

        if (playerDistance <= attackEnterRange)
        {
            ChangeState(SentinelState.Attack);
            return;
        }

        MoveTo(playerTarget.position);
        Face(playerTarget.position);
    }

    void UpdateAttack(bool canSeePlayer, float playerDistance)
    {
        if (playerDistance > attackExitRange)
        {
            ChangeState(SentinelState.Chase);
            return;
        }

        if (!canSeePlayer)
        {
            Face(lastSeenPosition);
            return;
        }

        Face(playerTarget.position);
        if (Time.time < nextAttackTime)
            return;

        playerHealth.TakeDamage(attackDamage);
        nextAttackTime = Time.time + attackInterval;
    }

    void UpdateReturn(bool canSeePlayer)
    {
        if (canSeePlayer)
        {
            ChangeState(SentinelState.Chase);
            return;
        }

        Vector3 destination = waypoints[returnWaypointIndex].position;
        MoveTo(destination);
        Face(destination);
        if (!Reached(destination))
            return;

        currentWaypointIndex = returnWaypointIndex;
        ChangeState(SentinelState.Patrol);
    }

    void ChangeState(SentinelState nextState)
    {
        if (CurrentState == nextState)
            return;

        CurrentState = nextState;
        switch (nextState)
        {
            case SentinelState.Patrol:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                break;
            case SentinelState.Suspicion:
                suspicionVisibleSince = Time.time;
                agent.isStopped = true;
                break;
            case SentinelState.Chase:
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                break;
            case SentinelState.Attack:
                agent.isStopped = true;
                nextAttackTime = Time.time;
                break;
            case SentinelState.Return:
                returnWaypointIndex = GetNearestWaypointIndex();
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                MoveTo(waypoints[returnWaypointIndex].position);
                break;
        }
    }

    bool CanSeePlayer(out float horizontalDistance)
    {
        horizontalDistance = 0f;
        if (playerTarget == null || playerHealth.Current <= 0)
            return false;

        Vector3 horizontalDirection = Vector3.ProjectOnPlane(
            playerTarget.position - transform.position,
            Vector3.up);
        horizontalDistance = horizontalDirection.magnitude;
        if (horizontalDistance > sightRange)
            return false;

        if (horizontalDistance > 0.001f &&
            Vector3.Angle(transform.forward, horizontalDirection) > fieldOfView * 0.5f)
            return false;

        Vector3 origin = sentinelCollider != null
            ? sentinelCollider.bounds.center + Vector3.up * sentinelCollider.bounds.extents.y * 0.55f
            : transform.position + Vector3.up * 1.5f;
        Vector3 targetPoint = playerCollider != null
            ? playerCollider.bounds.center
            : playerTarget.position + Vector3.up;
        Vector3 sightDirection = targetPoint - origin;
        float sightDistance = sightDirection.magnitude;
        if (sightDistance <= 0.001f)
            return true;

        if (!Physics.Raycast(
            origin,
            sightDirection / sightDistance,
            out RaycastHit hit,
            sightDistance,
            visionMask,
            QueryTriggerInteraction.Ignore))
            return true;

        return hit.transform == playerTarget ||
               hit.transform.IsChildOf(playerTarget) ||
               hit.collider.GetComponentInParent<Health>() == playerHealth;
    }

    void MoveTo(Vector3 destination)
    {
        if (hasDestination && (destination - lastDestination).sqrMagnitude < 0.04f)
            return;

        if (!agent.SetDestination(destination))
        {
            if (!warnedDestinationFailure)
            {
                Debug.LogWarning("A sentinela não conseguiu definir um destino no NavMesh.", this);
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

        return HorizontalDistance(transform.position, destination) <= tolerance;
    }

    int GetNearestWaypointIndex()
    {
        int nearestIndex = 0;
        float nearestDistance = float.PositiveInfinity;
        for (int i = 0; i < waypoints.Length; i++)
        {
            float distance = HorizontalDistance(transform.position, waypoints[i].position);
            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            nearestIndex = i;
        }

        return nearestIndex;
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

    static float HorizontalDistance(Vector3 first, Vector3 second)
    {
        Vector3 difference = Vector3.ProjectOnPlane(first - second, Vector3.up);
        return difference.magnitude;
    }

    void OnValidate()
    {
        sightRange = Mathf.Max(0f, sightRange);
        suspicionDuration = Mathf.Max(0f, suspicionDuration);
        suspicionLostSightDuration = Mathf.Max(0f, suspicionLostSightDuration);
        chaseLostSightDuration = Mathf.Max(0f, chaseLostSightDuration);
        patrolSpeed = Mathf.Max(0f, patrolSpeed);
        chaseSpeed = Mathf.Max(0f, chaseSpeed);
        waypointTolerance = Mathf.Max(0.01f, waypointTolerance);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        attackEnterRange = Mathf.Max(0f, attackEnterRange);
        attackExitRange = Mathf.Max(attackEnterRange, attackExitRange);
        attackDamage = Mathf.Max(0, attackDamage);
        attackInterval = Mathf.Max(0.1f, attackInterval);
    }
}
