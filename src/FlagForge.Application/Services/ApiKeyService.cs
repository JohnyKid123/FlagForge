using FlagForge.Application.Abstractions;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Exceptions;

namespace FlagForge.Application.Services;

public sealed class ApiKeyService
{
    private readonly IApiKeyRepository _keys;
    private readonly IApiKeyHasher _hasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IAuditRepository _audit;

    public ApiKeyService(
        IApiKeyRepository keys,
        IApiKeyHasher hasher,
        IUnitOfWork unitOfWork,
        IClock clock,
        IAuditRepository audit)
    {
        _keys = keys;
        _hasher = hasher;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _audit = audit;
    }

    public async Task<ApiKeyCredential?> AuthenticateAsync(string? apiKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        var hash = _hasher.Hash(apiKey.Trim());
        var credential = await _keys.FindByHashAsync(hash, cancellationToken).ConfigureAwait(false);
        if (credential is null || credential.Revoked)
        {
            return null;
        }

        return credential;
    }

    public async Task<(ApiKeyCredential Credential, string Plaintext)> CreateAsync(
        string name,
        ApiKeyKind kind,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("API key name is required.");
        }

        var plaintext = kind == ApiKeyKind.Sdk ? _hasher.CreateSdkKey() : _hasher.CreateAdminKey();
        var credential = new ApiKeyCredential
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Kind = kind,
            Prefix = _hasher.PrefixOf(plaintext),
            Hash = _hasher.Hash(plaintext),
            CreatedAt = _clock.UtcNow
        };

        await _keys.AddAsync(credential, cancellationToken).ConfigureAwait(false);
        await _audit.AppendAsync(
            ImmutableAuditEntry.Create(
                _clock.UtcNow,
                actor,
                AuditAction.ApiKeyCreated,
                $"Created {kind} API key '{credential.Name}' ({credential.Prefix}...)."),
            cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return (credential, plaintext);
    }
}
