using UnityEngine;
using System.Collections.Generic;

public class IceShotgun : MonoBehaviour, IAttack
{
    private ParticleSystem particles;
    public float Damage { get; set; }
    private List<ParticleCollisionEvent> collisionEvents = new List<ParticleCollisionEvent>();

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
            int collisionCount = particles.GetCollisionEvents(other, collisionEvents);
            Debug.Log($"collsion events: {collisionCount}");
            float totalDamage = 0f;

            for (int i = 0; i < collisionCount; i++)
            {
                totalDamage += Damage;
            }

            damageable.TakeDamage(totalDamage, Element.Ice);
        }
    }

    public void SetDamage(float damage)
    {
        Damage = damage;
    }
}
