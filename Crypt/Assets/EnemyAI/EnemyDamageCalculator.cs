using UnityEngine;

public static class EnemyDamageCalculator
{
    public static float GetSkeletonArcherDamage(int level)
    {
        level = Mathf.Clamp(level, 1, 60);

        float minimumDamage;
        float maximumDamage;

        if (level <= 50)
        {
            minimumDamage = 20f * Mathf.Pow(2000f, (level - 1f) / 49f);
            maximumDamage = 25f * Mathf.Pow(2400f, (level - 1f) / 49f);
        }
        else
        {
            minimumDamage = 40000f * Mathf.Pow(6.11f, (level - 50f) / 10f);
            maximumDamage = 60000f * Mathf.Pow(6.11f, (level - 50f) / 10f);
        }

        return Random.Range(minimumDamage, maximumDamage);
    }

    public static float GetMeleeSkeletonDamage(int level)
    {
        level = Mathf.Clamp(level, 1, 60);

        float minimumDamage;
        float maximumDamage;

        if (level <= 50)
        {
            minimumDamage = 15f * Mathf.Pow(35000f / 15f, (level - 1f) / 49f);
            maximumDamage = 20f * Mathf.Pow(2500f, (level - 1f) / 49f);
        }
        else
        {
            minimumDamage = 35000f * Mathf.Pow(6.11f, (level - 50f) / 10f);
            maximumDamage = 50000f * Mathf.Pow(6.11f, (level - 50f) / 10f);
        }

        return Random.Range(minimumDamage, maximumDamage);
    }

    public static float GetSkeletonMageDamage(int level)
    {
        level = Mathf.Clamp(level, 1, 60);

        float minimumDamage;
        float maximumDamage;

        if (level <= 50)
        {
            minimumDamage = 22f * Mathf.Pow(46000f / 22f, (level - 1f) / 49f);
            maximumDamage = 30f * Mathf.Pow(2500f, (level - 1f) / 49f);
        }
        else
        {
            minimumDamage = 46000f * Mathf.Pow(6.11f, (level - 50f) / 10f);
            maximumDamage = 75000f * Mathf.Pow(6.11f, (level - 50f) / 10f);
        }

        return Random.Range(minimumDamage, maximumDamage);
    }
}