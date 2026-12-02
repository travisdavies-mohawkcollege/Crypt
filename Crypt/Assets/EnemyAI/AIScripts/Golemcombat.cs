using UnityEngine;

// Golem: idles and walks normally. When it sees the player it plays RollStart, rolls at them and bumps into them.
public class GolemCombat : EnemyCombat
{
    private enum RollState { None, Windup, Roll, Recover }

    [Header("Roll")]
    [Tooltip("Parent object of the golem model (Hips + mesh). Its position doesn't matter.")]
    public Transform rollPivot;
    [Tooltip("Height of the ball's center above the ground. Also used as the ball radius. Roughly half to 60% of the golem's height.")]
    public float rollCenterHeight = 1.2f;
    [Tooltip("Starts rolling when the player is this close (and seen).")]
    public float rollStartRange = 9f;
    [Tooltip("Set this to the length of your RollStart clip in seconds.")]
    public float windupTime = 0.6f;
    public float rollSpeed = 12f;
    public float rollMaxDistance = 12f;
    public float rollOvershoot = 3f;
    public float hitRadius = 1.6f;
    public float recoverTime = 1f;

    [Header("Animator")]
    [Tooltip("Bool parameter that plays the RollStart state. Optional.")]
    public string rollingBoolName = "Rolling";

    private RollState state = RollState.None;
    private float stateEnd;
    private Vector3 rollDir;
    private float rollRemaining;

    private Vector3 startLocalPos;
    private Quaternion startLocalRot = Quaternion.identity;
    private float animSpeed = 1f;

    private int rollingHash;
    private bool hasRollingParam;

    public override bool IsBusy => base.IsBusy || state != RollState.None;

    private void Start()
    {
        rollingHash = Animator.StringToHash(rollingBoolName);

        Animator a = EnemyAnimator;
        if (a != null)
        {
            animSpeed = a.speed;

            if (a.runtimeAnimatorController != null)
            {
                foreach (AnimatorControllerParameter p in a.parameters)
                {
                    if (p.nameHash == rollingHash && p.type == AnimatorControllerParameterType.Bool)
                        hasRollingParam = true;
                }
            }
        }

        if (rollPivot == null)
        {
            Debug.LogWarning($"[{name}] GolemCombat: assign Roll Pivot.");
            return;
        }

        startLocalPos = rollPivot.localPosition;
        startLocalRot = rollPivot.localRotation;
    }

    public override void Tick()
    {
        switch (state)
        {
            case RollState.None: TryStartWindup(); break;
            case RollState.Windup: UpdateWindup(); break;
            case RollState.Roll: UpdateRoll(); break;
            case RollState.Recover: UpdateRecover(); break;
        }
    }

    private void TryStartWindup()
    {
        if (rollPivot == null || !InAggro || !CanSeePlayer || IsBusy || Time.time < nextAttackTime)
            return;

        if (FlatToPlayer().magnitude > rollStartRange)
            return;

        state = RollState.Windup;
        stateEnd = Time.time + windupTime;
        SetRolling(true); // plays the RollStart animation
    }

    private void UpdateWindup()
    {
        if (!InAggro || Player == null)
        {
            EndRoll();
            return;
        }

        Vector3 flat = FlatToPlayer();
        FacePlayer(flat, 12f);

        if (Time.time < stateEnd)
            return;

        // Direction locks here, so the player can dodge by moving.
        rollDir = flat.sqrMagnitude > 0.001f ? flat.normalized : transform.forward;
        rollRemaining = Mathf.Min(rollMaxDistance, flat.magnitude + rollOvershoot);
        transform.rotation = Quaternion.LookRotation(rollDir);

        SetFrozen(true); // holds the last pose of RollStart while rolling
        state = RollState.Roll;
    }

    private void UpdateRoll()
    {
        float step = Mathf.Min(rollSpeed * Time.deltaTime, rollRemaining);

        if (step > 0f && Agent != null && Agent.isActiveAndEnabled && Agent.isOnNavMesh)
        {
            Vector3 before = transform.position;
            Agent.Move(rollDir * step);

            Vector3 moved = transform.position - before;
            moved.y = 0f;

            // Blocked by a wall or NavMesh edge: stop rolling.
            if (moved.magnitude < step * 0.25f)
                rollRemaining = 0f;
            else
                rollRemaining -= step;

            // Spin the model around the ball's center point.
            Vector3 center = transform.position + Vector3.up * rollCenterHeight;
            Vector3 axis = Vector3.Cross(Vector3.up, rollDir);
            float degrees = step / Mathf.Max(0.05f, rollCenterHeight) * Mathf.Rad2Deg;
            rollPivot.RotateAround(center, axis, degrees);
        }
        else
        {
            rollRemaining = 0f;
        }

        // Bump into the player: damage and the roll ends.
        if (Player != null && FlatToPlayer().magnitude <= hitRadius)
        {
            DamagePlayer(EnemyDamage);
            rollRemaining = 0f;
        }

        if (rollRemaining <= 0.01f)
        {
            SetFrozen(false);
            SetRolling(false); // back to Idle
            state = RollState.Recover;
            stateEnd = Time.time + recoverTime;
        }
    }

    private void UpdateRecover()
    {
        // Turn toward the player while getting back up, so there's no snap afterwards.
        if (InAggro && Player != null)
            FacePlayer(FlatToPlayer(), 8f);

        float t = Mathf.Clamp01(8f * Time.deltaTime);
        rollPivot.localPosition = Vector3.Lerp(rollPivot.localPosition, startLocalPos, t);
        rollPivot.localRotation = Quaternion.Slerp(rollPivot.localRotation, startLocalRot, t);

        if (Time.time >= stateEnd)
            EndRoll();
    }

    private void EndRoll()
    {
        state = RollState.None;
        SetFrozen(false);
        SetRolling(false);
        ResetPivot();

        float min = Mathf.Max(0f, attackCooldownMin);
        float max = Mathf.Max(min, attackCooldownMax);
        nextAttackTime = Time.time + Random.Range(min, max);

        if (Agent != null && Agent.isActiveAndEnabled && Agent.isOnNavMesh)
            Agent.isStopped = false;
    }

    private void ResetPivot()
    {
        if (rollPivot == null)
            return;

        rollPivot.localPosition = startLocalPos;
        rollPivot.localRotation = startLocalRot;
    }

    private void SetFrozen(bool frozen)
    {
        if (EnemyAnimator != null)
            EnemyAnimator.speed = frozen ? 0f : animSpeed;
    }

    private void SetRolling(bool rolling)
    {
        if (hasRollingParam && EnemyAnimator != null)
            EnemyAnimator.SetBool(rollingHash, rolling);
    }

    public override void OnDeath()
    {
        base.OnDeath();
        state = RollState.None;
        SetFrozen(false);
        SetRolling(false);
        ResetPivot();
    }
}