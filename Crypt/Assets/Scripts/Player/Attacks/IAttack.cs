public interface IAttack 
{
    public float Damage { get; set;}
    public void SetDamage(float damage)
    {
        Damage = damage;
    }
}
