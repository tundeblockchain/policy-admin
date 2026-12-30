using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Service.Services;

internal sealed class ProfileService(IProfileRepository repository) : IProfileService
{
    public async Task<(AccessProfile? Profile, bool Unavailable)> ResolveAsync(
        string subject, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));
        try
        {
            var profile = await repository.FindAsync(subject, timeout.Token);
            if (profile is null || !IsConsistent(profile))
                return (null, false);
            if (profile.BrokerageId is null)
                return (profile, false);

            // A read-only assignment remains a restriction when combined with other broker roles.
            var readOnly = profile.Roles.Any(role =>
                role.Trim().Equals("Broker Read-Only", StringComparison.OrdinalIgnoreCase));
            var permissions = profile.Permissions.Where(permission =>
                AccessPolicy.IsBrokerGrant(permission, readOnly)).ToArray();
            return (profile with { Permissions = permissions }, false);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return (null, true);
        }
        catch (Exception error) when (error is DbException or TimeoutException or DataException)
        {
            return (null, true);
        }
    }

    private static bool IsConsistent(AccessProfile? profile)
    {
        if (profile is not { Roles: not null, Permissions: not null } ||
            string.IsNullOrWhiteSpace(profile.DisplayName) ||
            profile.Roles.Any(string.IsNullOrWhiteSpace) ||
            profile.Permissions.Any(string.IsNullOrWhiteSpace))
            return false;

        return AccessPolicy.ConsistentScope(profile.Roles, profile.BrokerageId);
    }
}
