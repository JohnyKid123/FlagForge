using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace FlagForge.Domain.Hashing;

/// <summary>
/// SHA-256 based 32-bit bucketing hash, used as an alternative to MurmurHash3.
/// </summary>
public static class Sha256Bucketer
{
    public static uint Hash32(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return BinaryPrimitives.ReadUInt32LittleEndian(digest);
    }
}
