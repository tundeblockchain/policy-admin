using System.Data;
using Dapper;
using Npgsql;

namespace PolicyAdmin.Repository.Repositories;

internal static class TransactionLocks
{
    internal static CommandDefinition Access(NpgsqlTransaction tx, CancellationToken token) =>
        new("pas.\"LockAccess\"", transaction: tx, commandType: CommandType.StoredProcedure, cancellationToken: token);

    internal static CommandDefinition SharedAccess(NpgsqlTransaction tx, CancellationToken token) =>
        new("pas.\"LockAccessShared\"", transaction: tx, commandType: CommandType.StoredProcedure, cancellationToken: token);

    internal static CommandDefinition Customer(string reference, NpgsqlTransaction tx, CancellationToken token) =>
        new("pas.\"LockCustomer\"", new { reference }, tx, commandType: CommandType.StoredProcedure, cancellationToken: token);
}
