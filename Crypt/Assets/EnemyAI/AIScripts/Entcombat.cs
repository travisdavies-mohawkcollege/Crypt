using System.Collections;
using UnityEngine;

// Ent: locks a red ring onto the player's position, then a spike rises there.
// Player moves out of the ring (or jumps over it) = no damage.
public class EntCombat : EnemyCombat
{
    [Header("Prefabs")]
    [Tooltip("Red ring VFX shown on the ground. Size it in the prefab to match Hit Radius.")]
    public GameObject ringPrefab;
    [Tooltip("The thing that rises out of the ground.")]
    public GameObject spikePrefab;

    [Header("Attack")]
    public float telegraphTime = 1.2f;
    public float hitRadius = 1.5f;
    public float hitHeight = 2f;
    public LayerMask groundMask = ~0;

    [Header("Spike")]
    public float spikeRiseDepth = 2f;
    public float spikeRiseTime = 0.15f;
    public float spikeLifetime = 1.5f;

    private bool telegraphing;
    private float fireTime;
    private Vector3 targetPos;
    private GameObject ring;

    // Stand still while the ring is out.
    public override bool IsBusy => base.IsBusy || telegraphing;

    public override void Tick()
    {
        if (telegraphing)
        {
            if (!InAggro || Player == null)
            {
                CancelTelegraph();
                return;
            }

            FacePlayer(FlatToPlayer());

            if (Time.time >= fireTime)
                Fire();

            return;
        }

        if (!InAggro || !CanSeePlayer || IsBusy || Time.time < nextAttackTime)
            return;

        if (FlatToPlayer().magnitude > AttackRange)
            return;

        StartTelegraph();
    }

    private void StartTelegraph()
    {
        telegraphing = true;
        fireTime = Time.time + telegraphTime;

        // Lock the spot on the ground under the player right now.
        targetPos = Player.position;
        if (Physics.Raycast(Player.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit,
                5f, groundMask, QueryTriggerInteraction.Ignore))
            targetPos = hit.point;

        if (ringPrefab != null)
            ring = Instantiate(ringPrefab, targetPos + Vector3.up * 0.05f, ringPrefab.transform.rotation);

        TryTrigger("Attack");
    }

    private void Fire()
    {
        telegraphing = false;
        DestroyRing();

        if (spikePrefab != null)
        {
            GameObject spike = Instantiate(
                spikePrefab,
                targetPos - Vector3.up * spikeRiseDepth,
                spikePrefab.transform.rotation
            );

            StartCoroutine(Rise(spike.transform, targetPos));
            Destroy(spike, spikeLifetime);
        }

        Vector3 d = Player.position - targetPos;
        float flat = new Vector2(d.x, d.z).magnitude;

        if (flat <= hitRadius && Mathf.Abs(d.y) <= hitHeight)
            DamagePlayer(EnemyDamage);

        float min = Mathf.Max(0f, attackCooldownMin);
        float max = Mathf.Max(min, attackCooldownMax);
        nextAttackTime = Time.time + Random.Range(min, max);
    }

    private IEnumerator Rise(Transform spike, Vector3 endPos)
    {
        Vector3 startPos = spike.position;
        float t = 0f;

        while (t < 1f && spike != null)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, spikeRiseTime);
            spike.position = Vector3.Lerp(startPos, endPos, Mathf.Clamp01(t));
            yield return null;
        }
    }

    private void CancelTelegraph()
    {
        telegraphing = false;
        DestroyRing();
    }

    private void DestroyRing()
    {
        if (ring != null)
            Destroy(ring);

        ring = null;
    }

    private void TryTrigger(string triggerName)
    {
        Animator a = EnemyAnimator;

        if (a == null || a.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter p in a.parameters)
        {
            if (p.name == triggerName && p.type == AnimatorControllerParameterType.Trigger)
            {
                a.SetTrigger(triggerName);
                return;
            }
        }
    }

    public override void OnDeath()
    {
        base.OnDeath();
        CancelTelegraph();
    }

    private void OnDestroy()
    {
        DestroyRing();
    }
}