using SIGGD.Mobs.StateMachine;
using SIGGD.Mobs;
using UnityEngine;

/// <summary>
/// The Apex actively chases a visible <see cref="ApexTarget"/>.
/// Once within <see cref="Apex.AttackRange"/> it transitions to
/// <see cref="ApexAttackingState"/>. If the target is destroyed mid-chase
/// the Apex returns to roaming around its last known position.
/// </summary>
public class ApexChasingState : IMobState
{
    private readonly Apex apex;
    private readonly MobContext ctx;

    private ApexTarget target;
    // Where the target was last seen. Without line of sight the Apex heads here, not to the target's live position.
    private Vector3 lastKnownPosition;
    private float timeWithoutSight;

    public bool chasingPlayer;

    private static readonly string apexLosePlayerSound = "ApexOnLosePlayer";

    public ApexChasingState(Apex apex)
    {
        this.apex = apex;
        this.ctx = apex.Context;
    }

    /// <summary>Set the pursuit target before transitioning into this state.</summary>
    public void SetTarget(ApexTarget apexTarget)
    {
        // A new target starts with a fresh sight timer and its current position. Re-entering the chase on the same
        // target (after a lunge or a wait) keeps both, so bouncing between states can't reveal a hidden target.
        if (apexTarget != target)
        {
            timeWithoutSight = 0f;
            if (apexTarget != null) lastKnownPosition = apexTarget.transform.position;
        }
        target = apexTarget;
        if (apexTarget != null && apexTarget.gameObject == PlayerID.Instance.gameObject && PlayerID.Instance.IsAlive) {
            chasingPlayer = true;
            GameStateManager.Instance.attemptSetState(GameStateManager.GameState.PURSUED_BY_APEX, apex.gameObject);
        }
    }

    public void Enter()
    {
        // Coming back from a lunge: AttackingState's Exit just set PEACEFUL, so claim the chase again
        if (chasingPlayer && target != null && PlayerID.Instance.IsAlive)
        {
            GameStateManager.Instance.attemptSetState(GameStateManager.GameState.PURSUED_BY_APEX, apex.gameObject);
        }

        if (target != null)
        {
            if (apex.HasLineOfSightTo(target.transform))
            {
                lastKnownPosition = target.transform.position;
                timeWithoutSight = 0f;
            }
            apex.ApexLog($"Entering ChasingState — pursuing '{target.gameObject.name}' at {lastKnownPosition}.");
        }
        else
        {
            apex.ApexLog("Entering ChasingState — target is already null on enter.");
        }
    }

    public void Update()
    {
        if (target == null || (chasingPlayer && !PlayerID.Instance.IsAlive))
        {
            apex.ApexLog($"ChasingState — target lost/destroyed, switching to RoamingState around {lastKnownPosition}.");
            if (chasingPlayer) {
                chasingPlayer = false;
                AudioManager.Instance.PlayOneShotNoAsync(apexLosePlayerSound, PlayerID.Instance.gameObject.transform.position);
            }
            apex.RoamingState.SetGuardPosition(lastKnownPosition);
            apex.StateMachine.ChangeState(apex.RoamingState);
            return;
        }

        if (apex.HasLineOfSightTo(target.transform))
        {
            lastKnownPosition = target.transform.position;
            timeWithoutSight = 0f;
        }
        else
        {
            timeWithoutSight += Time.deltaTime;
            if (timeWithoutSight >= apex.LoseSightTime)
            {
                apex.ApexLog($"ChasingState — no line of sight to '{target.gameObject.name}' for {apex.LoseSightTime} s, switching to RoamingState around {lastKnownPosition}.");
                if (chasingPlayer)
                {
                    chasingPlayer = false;
                    AudioManager.Instance.PlayOneShotNoAsync(apexLosePlayerSound, PlayerID.Instance.gameObject.transform.position);
                }
                apex.RoamingState.SetGuardPosition(lastKnownPosition);
                apex.StateMachine.ChangeState(apex.RoamingState);
                return;
            }
        }

        // Only lunge at a target it can currently see; otherwise keep heading for where it was last seen.
        float dist = Vector3.Distance(ctx.Rigidbody.position, lastKnownPosition);
        if (timeWithoutSight <= 0f && dist <= apex.AttackRange)
        {
            apex.ApexLog($"ChasingState — target '{target.gameObject.name}' in attack range, switching to AttackingState.");
            apex.AttackingState.SetTarget(target, lastKnownPosition);
            apex.StateMachine.ChangeState(apex.AttackingState);
        }
    }

    public void FixedUpdate()
    {
        if (target == null)
        {
            chasingPlayer = false;
            return;
        }

        // Searching and already standing where the target was last seen: hold still until the sight timer runs out.
        // Steering towards a point it is already on gives a near-random direction each tick, which made it circle.
        if (timeWithoutSight > 0f && apex.IsAtPosition(lastKnownPosition))
        {
            return;
        }

        var (dir, status, pathLength) = apex.GetSteeringTo(lastKnownPosition);
        ctx.Movement.MoveTowards(dir, apex.ChaseSpeedMulti, 3f, false);

        // if near the end of partial path, switching to mogging state
        if (status == UnityEngine.AI.NavMeshPathStatus.PathPartial && pathLength <= 5f)
        {
            apex.ApexLog($"ChasingState — near end of partial path to '{target.gameObject.name}', switching to MoggingState.");
            apex.MoggingState.Configure(this, target.transform);
            apex.StateMachine.ChangeState(apex.MoggingState);
        }
    }

    public void Exit()
    {
        apex.ApexLog("Exiting ChasingState.");
        GameStateManager.Instance.attemptSetState(GameStateManager.GameState.PEACEFUL, apex.gameObject);
    }
}
