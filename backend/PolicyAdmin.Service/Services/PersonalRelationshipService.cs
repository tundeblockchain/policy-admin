using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class PersonalRelationshipService(IPersonalRelationshipRepository repository)
    : IPersonalRelationshipService
{
    public async Task<AccessResult<PersonalRelationshipView[]>> FetchPersonalRelationshipsAsync(
        AccessActor actor, string reference, CancellationToken token)
    {
        var scope = CustomerAccess.Scope(actor);
        if (scope is null)
            return new(AccessOutcome.Forbidden);
        if (string.IsNullOrWhiteSpace(reference) || reference.Contains('\0'))
            return new(AccessOutcome.Invalid);

        var snapshot = await repository.FetchPersonalRelationshipsAsync(scope, reference, token);
        if (snapshot.CurrentReference is not { } current)
            return new(AccessOutcome.Missing);

        return new(AccessOutcome.Allowed,
            snapshot.Rows.Select(row => PersonalRelationshipPolicy.ViewFrom(row, current)).ToArray());
    }

    public Task<AccessOutcome> SavePersonalRelationshipAsync(AccessActor actor, string reference, Guid? id,
        PersonalRelationshipInput input, CancellationToken token)
    {
        if (!CustomerAccess.CanEdit(actor))
            return Task.FromResult(AccessOutcome.Forbidden);
        if (!PersonalRelationshipPolicy.IsValid(reference, id, input))
            return Task.FromResult(AccessOutcome.Invalid);

        return repository.SavePersonalRelationshipAsync(reference, input.RelatedReference, (state, current, related) =>
        {
            var editor = CustomerAccess.Editor(state, actor);
            if (editor is null)
                return new(AccessOutcome.Forbidden);

            return PersonalRelationshipPolicy.PlanChange(editor, reference, id, input, current, related);
        }, token);
    }
}
