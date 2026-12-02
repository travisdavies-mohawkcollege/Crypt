using System.Collections.Generic;
using UnityEngine;

public class AirSlash : MonoBehaviour, IAttack
{
    public float Damage { get; set; }
    [SerializeField] private float damageWindow = 0.2f;

    private readonly Dictionary<Component, float> nextDamageTimes = new();

    private void OnParticleCollision(GameObject other)
    {
        if (other == null) return;

        IElementalDamageable damageable = other.GetComponentInParent<IElementalDamageable>();
        if (damageable == null) return;

        Component target = damageable as Component;
        if (target == null || target.GetComponentInParent<PlayerController>() != null) return;

        if (nextDamageTimes.TryGetValue(target, out float nextDamageTime) && Time.time < nextDamageTime) return;

        nextDamageTimes[target] = Time.time + damageWindow;
        DamageUtil.Hit(target, Damage, Element.Air);
    }

    private void OnDisable()
    {
        nextDamageTimes.Clear();
    }

    public void SetDamage(float damage)
    {
        Damage = damage;
    }
}