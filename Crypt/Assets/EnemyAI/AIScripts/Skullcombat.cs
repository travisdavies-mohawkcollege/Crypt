using UnityEngine;

// Floating skull: bobs, rushes the player, short squishy fuse, explodes.
public class SkullCombat : EnemyCombat
{
    [Header("Bobbing")]
    [Tooltip("Child object holding the skull mesh.")]
    public Transform bobVisual;
    public float bobHeight = 0.25f;
    public float bobSpeed = 3f;

    [Header("Explosion")]
    [Tooltip("Flat distance to the player at which the fuse starts.")]
    public float triggerRange = 2.5f;
    public float fuseTime = 0.5f;
    public float explosionRadius = 3.5f;
    [Range(0f, 1f)] public float pulseScale = 0.35f;
    public GameObject explosionVfx;

    private Vector3 baseLocalPos;
    private Vector3 baseScale;
    private float phase;

    private bool fusing;
    private float fuseEnd;

    // Stop moving while the fuse burns.
    public override bool IsBusy => base.IsBusy || fusing;

    private Vector3 TargetPoint => Player.position + TargetOffset;

    private void Start()
    {
        phase = Random.value * 10f;

        if (bobVisual == null)
        {
            Debug.LogWarning($"[{name}] SkullCombat: assign Bob Visual.");
            return;
        }

        baseLocalPos = bobVisual.localPosition;
        baseScale = bobVisual.localScale;
    }

    private void Update()
    {
        if (bobVisual == null)
            return;

        bobVisual.localPosition =
            baseLocalPos + Vector3.up * (Mathf.Sin((Time.time + phase) * bobSpeed) * bobHeight);

        if (fusing)
            bobVisual.localScale = baseScale * (1f + Mathf.Abs(Mathf.Sin(Time.time * 20f)) * pulseScale);
    }

    public override void Tick()
    {
        if (fusing)
        {
            if (!InAggro || Player == null)
            {
                CancelFuse();
                return;
            }

            if (Time.time >= fuseEnd)
                Explode();
            else if (Vector3.Distance(transform.position, TargetPoint) > explosionRadius + 1f)
                CancelFuse();

            return;
        }

        if (!InAggro || !CanSeePlayer || IsBusy)
            return;

        if (FlatToPlayer().magnitude > triggerRange)
            return;

        fusing = true;
        fuseEnd = Time.time + fuseTime;
    }

    private void Explode()
    {
        if (explosionVfx != null)
        {
            GameObject vfx = Instantiate(explosionVfx, transform.position, Quaternion.identity);
            Destroy(vfx, 4f);
        }

        if (Player != null && Vector3.Distance(transform.position, TargetPoint) <= explosionRadius)
            DamagePlayer(EnemyDamage);

        Destroy(gameObject);
    }

    private void CancelFuse()
    {
        fusing = false;

        if (bobVisual != null)
            bobVisual.localScale = baseScale;
    }

    public override void OnDeath()
    {
        base.OnDeath();
        fusing = false;
    }
}