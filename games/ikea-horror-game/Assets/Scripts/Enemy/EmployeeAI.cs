using UnityEngine;
using UnityEngine.AI;

namespace InfiniteStore
{
    // One faceless employee (game rules, section 4): patrols, notices you by sight or sound,
    // chases until it has lost sight of you for 3 s, searches for 10 s, then patrols again.
    [RequireComponent(typeof(NavMeshAgent))]
    [DisallowMultipleComponent]
    public sealed class EmployeeAI : MonoBehaviour
    {
        public const float PatrolSpeed = 1.5f;
        public const float InvestigateSpeed = 2.5f;
        public const float CatchRange = 1.2f;
        public const float LoseSightSeconds = 3f;
        public const float SearchSeconds = 10f;
        public const float NoticeSeconds = 0.4f;
        public const float EyeHeight = 1.95f;
        public const float NoticeTurnSpeed = 140f;
        // How close the employee ends up in your face during the catch (the catch itself still starts at CatchRange).
        public const float GrabDistance = 0.5f;

        public enum State { Idle, Patrol, Notice, Chase, Investigate, Search, Catch }

        [SerializeField] float viewAngle = 120f;
        [Tooltip("Vision cone while chasing. Wide enough to keep you in view on a straight run, narrow enough that cutting around a corner or tall furniture breaks sight.")]
        [SerializeField] float chaseViewAngle = 160f;
        [SerializeField] LayerMask sightBlockers = 1; // Default: floor, furniture, pillars, partitions

        NavMeshAgent agent;
        EnemyAnimation anim;
        PlayerController player;
        State state;
        float stateTimer;
        float lastSeenTime;
        Vector3 lastSeenPosition;
        Vector3 searchCentre;
        float nextPerception;
        float nextRepath;
        bool canSee;
        // True while searching after a chase: it combs the spot it last saw you and ignores footsteps,
        // so it can't follow you by sound to your current position once it has lost you.
        bool searchingLastSeen;
        Vector3 catchStart;

        public bool IsHunting => state == State.Notice || state == State.Chase || state == State.Catch;
        public Vector3 HeadPosition => transform.position + Vector3.up * EyeHeight;
        public string StateName => state.ToString();
        public State CurrentState => state;

        // Fired on every state change (audio listens for notice, chase and search).
        public event System.Action<State> StateEntered;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            anim = GetComponentInChildren<EnemyAnimation>();
            agent.radius = NavMeshBaker.AgentRadius;
            agent.height = NavMeshBaker.AgentHeight;
            agent.angularSpeed = 540f;
            agent.acceleration = 16f;
            agent.autoBraking = true;
        }

        public void Activate(Vector3 position, PlayerController target)
        {
            player = target;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            gameObject.SetActive(true);
            agent.enabled = true;
            agent.Warp(position);
            agent.isStopped = false;
            nextPerception = Time.time + Random.Range(0f, 0.1f);
            canSee = false;
            Enter(State.Idle);
            stateTimer = Random.Range(0.5f, 2f);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            // Head snaps onto you while it can see you or is hunting you, then eases back when it loses you.
            // Out of sight during a chase it stares at where it last saw you, never through walls at where you are now.
            if (player != null && anim != null)
            {
                bool trackLive = canSee || state == State.Notice || state == State.Catch;
                Vector3 lookAt = trackLive ? player.EyePosition : lastSeenPosition + Vector3.up * 1.6f;
                anim.SetLookTarget(lookAt, trackLive || state == State.Chase);
            }
            if (player == null || !agent.enabled || !agent.isOnNavMesh) return;

            if (state == State.Catch || gm == null || gm.State != RunState.Running)
            {
                if (state != State.Catch) agent.isStopped = true;
                UpdateAnimation();
                return;
            }
            agent.isStopped = false;

            var stage = gm.Stage;
            float distance = Vector3.Distance(transform.position, player.transform.position);

            if (Time.time >= nextPerception)
            {
                nextPerception = Time.time + 0.1f;
                canSee = CanSeePlayer(stage.SightRange, IsHunting ? chaseViewAngle : viewAngle);
                if (canSee)
                {
                    lastSeenTime = Time.time;
                    lastSeenPosition = player.transform.position;
                }
            }

            bool heard = player.NoiseRadius > 0f && distance <= player.NoiseRadius;
            stateTimer -= Time.deltaTime;

            switch (state)
            {
                case State.Idle:
                case State.Patrol:
                    if (canSee) { Enter(State.Notice); break; }
                    if (heard) { searchCentre = player.transform.position; Enter(State.Investigate); break; }
                    if (state == State.Idle && stateTimer <= 0f) Enter(State.Patrol);
                    else if (state == State.Patrol && (Arrived() || stateTimer <= 0f)) { Enter(State.Idle); stateTimer = Random.Range(1f, 3f); }
                    break;

                case State.Notice:
                    // The head snaps onto you first (EnemyAnimation); the body follows more slowly.
                    FacePlayer(NoticeTurnSpeed);
                    if (stateTimer <= 0f) Enter(State.Chase);
                    break;

                case State.Chase:
                    agent.speed = stage.ChaseSpeed;
                    if (Time.time >= nextRepath)
                    {
                        nextRepath = Time.time + 0.2f;
                        agent.SetDestination(canSee ? player.transform.position : lastSeenPosition);
                    }
                    if (distance <= CatchRange && canSee)
                    {
                        gm.PlayerCaught(this);
                        break;
                    }
                    if (Time.time - lastSeenTime > LoseSightSeconds)
                    {
                        searchCentre = lastSeenPosition;
                        Enter(State.Search);
                        searchingLastSeen = true;
                    }
                    break;

                case State.Investigate:
                    if (canSee) { Enter(State.Notice); break; }
                    if (heard && Time.time >= nextRepath)
                    {
                        nextRepath = Time.time + 0.5f;
                        searchCentre = player.transform.position;
                        agent.SetDestination(searchCentre);
                    }
                    if (Arrived()) Enter(State.Search);
                    break;

                case State.Search:
                    if (canSee) { Enter(State.Notice); break; }
                    if (heard && !searchingLastSeen) { searchCentre = player.transform.position; Enter(State.Investigate); break; }
                    if (stateTimer <= 0f) { Enter(State.Patrol); break; }
                    if (Arrived() && Time.time >= nextRepath)
                    {
                        nextRepath = Time.time + Random.Range(1f, 2.5f);
                        SetRandomDestination(searchCentre, 1f, 4f);
                    }
                    break;
            }

            UpdateAnimation();
        }

        void Enter(State next)
        {
            state = next;
            nextRepath = 0f;
            searchingLastSeen = false;
            switch (next)
            {
                case State.Idle:
                    agent.ResetPath();
                    break;
                case State.Patrol:
                    agent.speed = PatrolSpeed;
                    stateTimer = 15f;
                    SetRandomDestination(transform.position, 6f, 15f);
                    break;
                case State.Notice:
                    agent.ResetPath();
                    stateTimer = NoticeSeconds;
                    break;
                case State.Chase:
                    lastSeenTime = Time.time;
                    break;
                case State.Investigate:
                    agent.speed = InvestigateSpeed;
                    agent.SetDestination(searchCentre);
                    break;
                case State.Search:
                    agent.speed = PatrolSpeed;
                    stateTimer = SearchSeconds;
                    agent.SetDestination(searchCentre);
                    break;
            }
            StateEntered?.Invoke(next);
        }

        public void BeginCatch()
        {
            Enter(State.Catch);
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.isStopped = true;
            // Hand the body over to the death sequence so it can lunge in close.
            agent.enabled = false;
            catchStart = transform.position;
            FacePlayer(720f);
            if (anim != null) anim.PlayCatch();
        }

        // Death sequence: close the gap from where the catch started to GrabDistance, t from 0 to 1.
        public void LungeTowardsPlayer(float t)
        {
            Vector3 toEmployee = catchStart - player.transform.position;
            toEmployee.y = 0f;
            if (toEmployee.sqrMagnitude < 0.0001f) toEmployee = player.transform.forward;
            Vector3 grab = player.transform.position + toEmployee.normalized * GrabDistance;
            grab.y = catchStart.y;
            float eased = 1f - (1f - t) * (1f - t);
            transform.position = Vector3.Lerp(catchStart, grab, eased);
            Vector3 face = -toEmployee;
            transform.rotation = Quaternion.LookRotation(face.normalized);
        }

        bool CanSeePlayer(float range, float angle)
        {
            Vector3 eye = HeadPosition;
            Vector3 toPlayer = player.EyePosition - eye;
            float distance = toPlayer.magnitude;
            if (distance > range) return false;

            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) > angle * 0.5f) return false;

            return !Physics.Raycast(eye, toPlayer / distance, distance, sightBlockers, QueryTriggerInteraction.Ignore);
        }

        bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;

        void SetRandomDestination(Vector3 around, float minRadius, float maxRadius)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(minRadius, maxRadius);
                if (NavMesh.SamplePosition(around + new Vector3(r.x, 0f, r.y), out var hit, 2f, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        void FacePlayer(float degreesPerSecond)
        {
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
        }

        void UpdateAnimation()
        {
            if (anim == null || state == State.Catch) return;
            Vector3 v = agent.velocity;
            v.y = 0f;
            anim.SetMovement(v.magnitude, IsHunting, state == State.Search || state == State.Investigate);
        }
    }
}
