using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GearUpgradeStep
{
    [Min(0)] public int cost;
    [Range(0f, 1f)] public float successChance;
}

[CreateAssetMenu(fileName = "GearUpgradeConfig", menuName = "Inventory/Gear Upgrade Config")]
public class GearUpgradeConfig : ScriptableObject
{
    [SerializeField] private List<GearUpgradeStep> steps = new();

    public int MaximumUpgradeLevel => steps.Count;

    public bool TryGetStep(int currentLevel, out GearUpgradeStep step)
    {
        step = null;

        if (currentLevel < 0 || currentLevel >= steps.Count) return false;

        step = steps[currentLevel];
        return step != null;
    }
}
