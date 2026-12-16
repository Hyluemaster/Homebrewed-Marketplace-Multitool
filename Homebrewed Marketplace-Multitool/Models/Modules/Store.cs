using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Persistence;
using Homebrewed_Marketplace_Multitool.Persistence.Repositories;

namespace Homebrewed_Marketplace_Multitool.Models.Modules;

public sealed class Store
{
    private readonly ShowcaseProgramRepository _repository;

    public Store(Database? database = null)
    {
        _repository = new ShowcaseProgramRepository(database ?? new Database());
    }

    public Task<List<ShowcaseProgram>> ListPrograms(
        CancellationToken cancellationToken = default) =>
        _repository.ListPrograms(cancellationToken);

    public Task<ShowcaseProgram?> GetProgram(
        ulong programId,
        CancellationToken cancellationToken = default) =>
        _repository.GetProgram(programId, cancellationToken);

    public Task<byte[]?> GetProgramContent(
        ulong programId,
        CancellationToken cancellationToken = default) =>
        _repository.GetProgramContent(programId, cancellationToken);

    public Task<ShowcaseProgram> AddProgram(
        string name,
        ulong creatorId,
        string description,
        byte[] zipContent,
        CancellationToken cancellationToken = default) =>
        _repository.AddProgram(name, creatorId, description, zipContent, cancellationToken);

    public Task<bool> DeleteProgram(
        ulong programId,
        ulong requesterId,
        CancellationToken cancellationToken = default) =>
        _repository.DeleteProgram(programId, requesterId, cancellationToken);
}
