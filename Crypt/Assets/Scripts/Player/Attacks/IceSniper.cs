using UnityEngine;
using System.Collections.Generic;

public class IceSniper : MonoBehaviour, IAttack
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
        IElementalDamageable damageable = other.GetComponentInParent<IElementalDamageable>();
        Component target = damageable as Component;
        if(target == null || target.GetComponentInParent<PlayerController>() != null) return;
        if (damageable != null)
        {
            damageable.TakeDamage(Damage, Element.Ice);
        }
    }

    public void SetDamage(float damage)
    {
        Damage = damage;
    }
}
