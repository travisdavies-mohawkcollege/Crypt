using UnityEngine;
using System.Collections.Generic;

// Applies small repeated damage rolls when flamethrower particles strike a damageable target.
public class Flamethrower : MonoBehaviour, IAttack
{
    private ParticleSystem particles;
    private List<ParticleCollisionEvent> collisionEvents = new List<ParticleCollisionEvent>();

    public float Damage { get; set; }
    void Start()
    {
        particles = GetComponent<ParticleSystem>();
    }

    void OnParticleCollision(GameObject other)
    {
        // Search parents because damageable logic may live above the struck collider.
        //Debug.Log($"Flamethrower hit {other.name}");
        IElementalDamageable damageable = other.GetComponentInParent<IElementalDamageable>();
        Component target = damageable as Component;
        if(target == null || target.GetComponentInParent<PlayerController>() != null) return;
        if (damageable != null)
        {
            damageable.TakeDamage(Damage, Element.Fire);
        }
    }

    public void SetDamage(float damage)
    {
        Damage = damage;
    }
}
