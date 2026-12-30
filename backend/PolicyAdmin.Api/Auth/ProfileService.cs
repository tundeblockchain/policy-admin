using System.Data;
using System.Data.Common;
using System.Text.Json;

namespace PolicyAdmin.Api.Auth;

internal sealed class ProfileService(IProfileRepository repository)
{
    public async Task<(AccessProfile? Profile, bool Unavailable)> ResolveAsync(
        string subject, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));
        try
        {
            var profile = await repository.FindAsync(subject, timeout.Token);
            return (IsConsistent(profile) ? profile : null, false);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return (null, true);
        }
        catch (Exception error) when (error is DbException or TimeoutException or JsonException or DataException)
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

        string[] brokerRoles = ["Broker", "Broker Administrator", "Broker Read-Only"];
        var broker = profile.Roles.Any(role => brokerRoles.Contains(role.Trim(), StringComparer.OrdinalIgnoreCase));
        return broker
            ? !string.IsNullOrWhiteSpace(profile.BrokerageId)
            : profile.BrokerageId is null;
    }
}
