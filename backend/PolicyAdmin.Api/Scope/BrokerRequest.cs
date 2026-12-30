using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Api.Scope;

internal static class BrokerRequest
{
    // Read only the identity and profile established by MapProfileAccess for this request.
    public static BrokerScope? GetBrokerScope(this HttpContext context) =>
        context.User.Identity?.IsAuthenticated == true
            ? BrokerScope.Resolve(context.User.FindFirst("sub")?.Value, context.Features.Get<AccessProfile>())
            : null;
}
