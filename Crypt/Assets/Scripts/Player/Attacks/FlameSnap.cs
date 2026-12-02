using UnityEngine;
using System.Collections.Generic;

// Converts FlameSnap particle collisions into direct damage calls.
public class FlameSnap : MonoBehaviour, IAttack
{
    private ParticleSystem particles;
    private List<ParticleCollisionEvent> collisionEvents = new List<ParticleCollisionEvent>();

    public float Damage { get ; set; }

    void Start()
    {
        particles = GetComponent<ParticleSystem>();
    }

    void OnParticleCollision(GameObject other)
    {
        // Search parents because damageable logic may live above the struck collider.
        Debug.Log($"Flamesnap hit {other.name}");
        IElementalDamageable damagable = other.GetComponentInParent<IElementalDamageable>();
        Component target = damagable as Component;
        if(target == null || target.GetComponentInParent<PlayerController>() != null) return;
        if(damagable != null)
        {
            damagable.TakeDamage(Damage, Element.Fire);
        }
    }

    public void SetDamage(float damage)
    {
        Damage = damage;
    }
}
