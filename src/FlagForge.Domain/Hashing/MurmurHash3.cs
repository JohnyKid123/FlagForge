namespace FlagForge.Domain.Hashing;

/// <summary>
/// MurmurHash3 x86 32-bit. Deterministic across processes and runtimes.
/// </summary>
public static class MurmurHash3
{
    private const uint C1 = 0xcc9e2d51;
    private const uint C2 = 0x1b873593;

    public static uint Hash32(ReadOnlySpan<byte> data, uint seed = 0)
    {
        var h1 = seed;
        var length = data.Length;
        var roundedEnd = length & ~0x3;

        for (var i = 0; i < roundedEnd; i += 4)
        {
            var k1 = (uint)(data[i] | (data[i + 1] << 8) | (data[i + 2] << 16) | (data[i + 3] << 24));
            k1 *= C1;
            k1 = RotateLeft(k1, 15);
            k1 *= C2;

            h1 ^= k1;
            h1 = RotateLeft(h1, 13);
            h1 = (h1 * 5) + 0xe6546b64;
        }

        uint k = 0;
        switch (length & 3)
        {
            case 3:
                k ^= (uint)data[roundedEnd + 2] << 16;
                goto case 2;
            case 2:
                k ^= (uint)data[roundedEnd + 1] << 8;
                goto case 1;
            case 1:
                k ^= data[roundedEnd];
                k *= C1;
                k = RotateLeft(k, 15);
                k *= C2;
                h1 ^= k;
                break;
        }

        h1 ^= (uint)length;
        h1 = FinalMix(h1);
        return h1;
    }

    public static uint Hash32(string value, uint seed = 0)
    {
        ArgumentNullException.ThrowIfNull(value);
        var bytes = System.Text.Encoding.UTF8.GetBytes(value);
        return Hash32(bytes, seed);
    }

    private static uint RotateLeft(uint value, int count) =>
        (value << count) | (value >> (32 - count));

    private static uint FinalMix(uint h)
    {
        h ^= h >> 16;
        h *= 0x85ebca6b;
        h ^= h >> 13;
        h *= 0xc2b2ae35;
        h ^= h >> 16;
        return h;
    }
}
