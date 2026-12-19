using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages shared reserve ammunition per WeaponCategory on a tank or entity.
/// Multiple weapons of the same category share one reserve pool while keeping separate loaded magazines.
/// </summary>
public class AmmoInventory : MonoBehaviour
{
    [Serializable]
    public struct CategoryReserveEntry
    {
        public WeaponCategory category;
        [Min(0)] public int startingReserve;
    }

    [SerializeField] private List<CategoryReserveEntry> initialReserves = new List<CategoryReserveEntry>();

    private readonly Dictionary<WeaponCategory, int> reserves = new Dictionary<WeaponCategory, int>();
    private readonly Dictionary<WeaponCategory, int> defaultReserves = new Dictionary<WeaponCategory, int>();

    public event Action<WeaponCategory, int> OnReserveChanged;

    private void Awake()
    {
        InitializeFromEntries();
    }

    private void InitializeFromEntries()
    {
        foreach (var entry in initialReserves)
        {
            defaultReserves[entry.category] = Mathf.Max(0, entry.startingReserve);
            if (!reserves.ContainsKey(entry.category))
            {
                reserves[entry.category] = Mathf.Max(0, entry.startingReserve);
            }
        }
    }

    /// <summary>
    /// Ensures a category exists in the inventory, seeding it with defaultReserve if not already configured.
    /// </summary>
    public void EnsureCategoryInitialized(WeaponCategory category, int defaultReserve)
    {
        if (!defaultReserves.ContainsKey(category))
        {
            defaultReserves[category] = Mathf.Max(0, defaultReserve);
        }

        if (!reserves.ContainsKey(category))
        {
            reserves[category] = Mathf.Max(0, defaultReserve);
            OnReserveChanged?.Invoke(category, reserves[category]);
        }
    }

    public int GetReserve(WeaponCategory category)
    {
        return reserves.TryGetValue(category, out int amount) ? amount : 0;
    }

    public void SetReserve(WeaponCategory category, int amount)
    {
        int clamped = Mathf.Max(0, amount);
        reserves[category] = clamped;
        OnReserveChanged?.Invoke(category, clamped);
    }

    public void AddAmmo(WeaponCategory category, int amount)
    {
        if (amount <= 0)
            return;

        int current = GetReserve(category);
        int updated = current + amount;
        reserves[category] = updated;
        OnReserveChanged?.Invoke(category, updated);
    }

    /// <summary>
    /// Consumes up to maxNeeded rounds from the category's reserve (supports partial reloads).
    /// Returns the actual number of rounds consumed.
    /// </summary>
    public int ConsumeReserve(WeaponCategory category, int maxNeeded)
    {
        if (maxNeeded <= 0)
            return 0;

        int available = GetReserve(category);
        if (available <= 0)
            return 0;

        int taken = Mathf.Min(available, maxNeeded);
        reserves[category] = available - taken;
        OnReserveChanged?.Invoke(category, reserves[category]);
        return taken;
    }

    public void ResetToDefaults()
    {
        foreach (var kvp in defaultReserves)
        {
            reserves[kvp.Key] = kvp.Value;
            OnReserveChanged?.Invoke(kvp.Key, kvp.Value);
        }
    }

    public Dictionary<WeaponCategory, int> ExportReserves()
    {
        return new Dictionary<WeaponCategory, int>(reserves);
    }

    public void ImportReserves(Dictionary<WeaponCategory, int> savedReserves)
    {
        if (savedReserves == null)
            return;

        foreach (var kvp in savedReserves)
        {
            reserves[kvp.Key] = Mathf.Max(0, kvp.Value);
            OnReserveChanged?.Invoke(kvp.Key, reserves[kvp.Key]);
        }
    }
}
