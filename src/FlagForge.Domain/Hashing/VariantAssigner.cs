using FlagForge.Domain.Entities;

namespace FlagForge.Domain.Hashing;

/// <summary>
/// Sticky weighted variant assignment. The same user always maps to the same variant
/// for a given flag as long as weights stay constant.
/// </summary>
public static class VariantAssigner
{
    public static string? Assign(
        string flagKey,
        string userId,
        IReadOnlyList<ExperimentVariant> variants,
        string? fallbackVariant)
    {
        if (variants.Count == 0)
        {
            return fallbackVariant;
        }

        var slot = (int)(MurmurHash3.Hash32($"{flagKey}:{userId}:variant") % RolloutBucket.SlotCount);
        var cumulative = 0.0;

        foreach (var variant in variants)
        {
            cumulative += variant.Weight * 100.0;
            if (slot < cumulative)
            {
                return variant.Key;
            }
        }

        return variants[^1].Key;
    }
}
