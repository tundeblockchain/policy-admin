using System.Data;
using System.Data.Common;
using System.Text.Json;
using PolicyAdmin.Api.Auth;

namespace PolicyAdmin.Api.Administration;

internal static class AdministrationRoutes
{
    internal static void MapAdministration(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin").RequireAuthorization().WithTags("Administration");
        group.MapGet("/users", (HttpContext context, IAccessRepository repository) =>
            Read(context, repository, AccessPolicy.UsersFetch, state => Results.Ok(state.Users)));
        group.MapGet("/roles", (HttpContext context, IAccessRepository repository) =>
            Read(context, repository, AccessPolicy.RolesFetch,
                state => Results.Ok(new { state.Roles, AccessPolicy.Permissions })));

        group.MapPost("/roles", (HttpContext context, IAccessRepository repository, RoleChange role) =>
            Change(context, repository, role, role.Revision is null));
        group.MapPut("/roles", (HttpContext context, IAccessRepository repository, RoleChange role) =>
            Change(context, repository, role, role.Revision is > 0));
        group.MapPut("/users", (HttpContext context, IAccessRepository repository, Assignment user) =>
            Change(context, repository, user, user.Revision > 0));
    }

    private static Task<IResult> Read(HttpContext context, IAccessRepository repository,
        string permission, Func<AccessSnapshot, IResult> project) =>
        Execute(context, permission, async token =>
        {
            var subject = context.User.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(subject)) return Results.Unauthorized();
            var state = await repository.ReadAsync(token);
            return AccessPolicy.AuthorizedActor(state, subject, permission) is null
                ? Results.Forbid() : project(state);
        });

    private static Task<IResult> Change(HttpContext context, IAccessRepository repository,
        AccessChange change, bool validRevision)
    {
        var permission = change is Assignment ? AccessPolicy.UsersEdit : AccessPolicy.RolesEdit;
        return Execute(context, permission, async token =>
        {
            if (!validRevision) return Results.BadRequest();
            var subject = context.User.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(subject)) return Results.Unauthorized();
            var outcome = await repository.ChangeAsync(change,
                state => AccessPolicy.Authorize(state, subject, change), token);
            return outcome switch
            {
                AccessOutcome.Allowed => Results.NoContent(),
                AccessOutcome.Invalid => Results.BadRequest(),
                AccessOutcome.Missing => Results.NotFound(),
                AccessOutcome.Conflict => Results.Conflict(),
                _ => Results.Forbid()
            };
        });
    }

    private static async Task<IResult> Execute(HttpContext context, string permission,
        Func<CancellationToken, Task<IResult>> operation)
    {
        var profile = context.Features.Get<AccessProfile>();
        if (profile is not { BrokerageId: null } || !profile.Permissions.Contains(permission))
            return Results.Forbid();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            return await operation(deadline.Token);
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception error) when (error is DbException or TimeoutException or JsonException or DataException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
