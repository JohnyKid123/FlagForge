namespace FlagForge.Domain.Hashing;

/// <summary>
/// Deterministic percentage bucketing keyed by <c>flagKey:userId</c>.
/// Uses 10_000 basis-point slots so 0.01% increments remain stable.
/// </summary>
public static class RolloutBucket
{
    public const int SlotCount = 10_000;

    public static string BucketKey(string flagKey, string userId) => $"{flagKey}:{userId}";

    public static uint Hash(string flagKey, string userId, bool useSha256 = false)
    {
        var key = BucketKey(flagKey, userId);
        return useSha256 ? Sha256Bucketer.Hash32(key) : MurmurHash3.Hash32(key);
    }

    public static int Slot(string flagKey, string userId, bool useSha256 = false) =>
        (int)(Hash(flagKey, userId, useSha256) % SlotCount);

    /// <summary>
    /// Returns a percentage in the range [0.00, 99.99].
    /// </summary>
    public static double Percentage(string flagKey, string userId, bool useSha256 = false) =>
        Slot(flagKey, userId, useSha256) / 100.0;

    public static bool IsIncluded(string flagKey, string userId, double percentage, bool useSha256 = false)
    {
        if (percentage <= 0)
        {
            return false;
        }

        if (percentage >= 100)
        {
            return true;
        }

        return Percentage(flagKey, userId, useSha256) < percentage;
    }
}
