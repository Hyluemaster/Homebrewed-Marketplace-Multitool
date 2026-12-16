using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Persistence;
using Homebrewed_Marketplace_Multitool.Persistence.Repositories;

namespace Homebrewed_Marketplace_Multitool.Models.Modules;

public class Phone
{
    private readonly PhoneRepository _repository;

    public Database DB { get; }

    public Phone(Database? database = null)
    {
        DB = database ?? new Database();
        _repository = new PhoneRepository(DB);
    }

    public Task<List<User>> GetContacts(
        ulong userId,
        CancellationToken cancellationToken = default) =>
        _repository.GetContacts(userId, cancellationToken);

    public Task<List<PrivateMessage>> LoadMessages(
        ulong userId,
        ulong contactId,
        CancellationToken cancellationToken = default) =>
        _repository.LoadMessages(userId, contactId, cancellationToken);

    public Task<PrivateMessage> SendMessage(
        ulong senderUserId,
        ulong recipientUserId,
        string message,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return _repository.SendMessage(senderUserId, recipientUserId, message, cancellationToken);
    }

    public Task<List<User>> SearchUsers(
        ulong userId,
        string username,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(username);
        return _repository.SearchUsers(userId, username, cancellationToken);
    }
}
