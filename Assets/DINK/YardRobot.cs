using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class YardRobot : MonoBehaviour
{
    public enum Role { Scavenger, Inspector }
    public enum State { Patrol, Investigate, Pursue, Search, Collect, Deliver }

    public Role role;
    public YardPrototype rover;
    public Transform[] patrolPoints;
    public Transform dropOff;
    public Light statusLight;
    [Min(1f)] public float viewRange = 9f;
    [Range(1f, 180f)] public float viewAngle = 105f;
    [Min(1f)] public float hearingRange = 7f;

    public State CurrentState { get; private set; }

    private NavMeshAgent agent;
    private PrototypeScrap targetScrap;
    private PrototypeScrap carried;
    private Vector3 lastKnownPosition;
    private Vector3? heardPosition;
    private float nextThink;
    private float deadline;
    private int waypoint;

    private void Awake() => agent = GetComponent<NavMeshAgent>();
    private void OnEnable() => rover.CargoNoise += Hear;
    private void OnDisable() => rover.CargoNoise -= Hear;

    private void Hear(Vector3 position)
    {
        if ((position - transform.position).sqrMagnitude <= hearingRange * hearingRange)
            heardPosition = position;
    }

    private void Update()
    {
        if (!agent.isOnNavMesh || Time.time < nextThink)
            return;

        nextThink = Time.time + 0.12f;
        if (role == Role.Inspector)
            UpdateInspector();
        else
            UpdateScavenger();

        statusLight.color = CurrentState switch
        {
            State.Pursue => Color.red,
            State.Investigate or State.Search => new Color(1f, 0.65f, 0.1f),
            State.Collect or State.Deliver => Color.green,
            _ => Color.cyan
        };
    }

    private void UpdateInspector()
    {
        if (CanSee(rover.transform.position + Vector3.up * 0.5f))
        {
            lastKnownPosition = rover.transform.position;
            CurrentState = State.Pursue;
            GoTo(lastKnownPosition);
            if (Vector3.Distance(transform.position, lastKnownPosition) < 1.4f)
                rover.ApplyInspectionPenalty();
            heardPosition = null;
            return;
        }

        if (CurrentState == State.Pursue)
        {
            BeginSearch(State.Search, lastKnownPosition);
            return;
        }

        if (heardPosition is Vector3 sound)
        {
            heardPosition = null;
            BeginSearch(State.Investigate, sound);
            return;
        }

        if (CurrentState is State.Search or State.Investigate && Time.time < deadline)
            return;

        Patrol();
    }

    private void UpdateScavenger()
    {
        if (CurrentState == State.Deliver && carried != null)
        {
            if (Arrived() || Time.time >= deadline)
            {
                carried.ReleaseFromRobot();
                carried = null;
                Patrol();
            }
            return;
        }

        if (CurrentState == State.Collect && targetScrap != null && targetScrap.IsAvailable)
        {
            Vector3 position = targetScrap.transform.position;
            if (Vector3.Distance(transform.position, position) < 1.25f && CanSee(position))
            {
                if (targetScrap.TryAttachToRobot(transform))
                {
                    carried = targetScrap;
                    CurrentState = State.Deliver;
                    deadline = Time.time + 14f;
                    GoTo(dropOff.position);
                    return;
                }
            }
            else if (Time.time < deadline)
            {
                GoTo(position);
                return;
            }
        }

        // Only chase pieces made available by the player dropping them.
        foreach (var scrap in FindObjectsByType<PrototypeScrap>(FindObjectsSortMode.None))
        {
            if (!scrap.WasDropped || !scrap.IsAvailable || scrap == targetScrap ||
                !CanSee(scrap.transform.position))
                continue;

            if (GoTo(scrap.transform.position))
            {
                targetScrap = scrap;
                CurrentState = State.Collect;
                deadline = Time.time + 9f;
                return;
            }
        }

        if (heardPosition is Vector3 sound)
        {
            heardPosition = null;
            BeginSearch(State.Investigate, sound);
            return;
        }

        if (CurrentState == State.Investigate && Time.time < deadline)
            return;

        Patrol();
    }

    private bool CanSee(Vector3 target)
    {
        Vector3 eye = transform.position + Vector3.up * 0.8f;
        Vector3 offset = target - eye;
        Vector3 horizontal = Vector3.ProjectOnPlane(offset, Vector3.up);
        return offset.sqrMagnitude <= viewRange * viewRange &&
            Vector3.Angle(transform.forward, horizontal) <= viewAngle * 0.5f &&
            !Physics.Linecast(eye, target, rover.obstacles, QueryTriggerInteraction.Ignore);
    }

    private void BeginSearch(State state, Vector3 destination)
    {
        CurrentState = state;
        deadline = Time.time + 4f;
        GoTo(destination);
    }

    private void Patrol()
    {
        if (CurrentState != State.Patrol || !agent.hasPath || Arrived())
        {
            CurrentState = State.Patrol;
            GoTo(patrolPoints[waypoint].position);
            waypoint = (waypoint + 1) % patrolPoints.Length;
        }
    }

    private bool GoTo(Vector3 destination) =>
        NavMesh.SamplePosition(destination, out NavMeshHit hit, 2f, agent.areaMask) &&
        agent.SetDestination(hit.position);

    private bool Arrived() => !agent.pathPending &&
        agent.remainingDistance <= agent.stoppingDistance + 0.2f;
}


