using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Services;
using Homebrewed_Marketplace_Multitool.Persistence;
using Homebrewed_Marketplace_Multitool.Persistence.Repositories;

namespace Homebrewed_Marketplace_Multitool.Models.Modules
{
    public class SerialMessenger
    {
        private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(2);
        private readonly UserActions _userActions;
        private readonly SerialMessengerRepository _repository;

        public Database DB { get; }

        public SerialMessenger(UserActions userActions)
        {
            ArgumentNullException.ThrowIfNull(userActions);

            _userActions = userActions;
            DB = userActions.DB;
            _repository = new SerialMessengerRepository(DB);
        }

        public async IAsyncEnumerable<SerialMessage> RecieveMessage(
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            ulong lastMessageId = 0;

            while (true)
            {
                var newMessages = await _repository.LoadMessagesAfter(lastMessageId, cancellationToken);

                foreach (var message in newMessages)
                {
                    lastMessageId = message.Id;
                    yield return message;
                }

                await Task.Delay(PollingInterval, cancellationToken);
            }
        }

        public async Task SendMessage(
            string message,
            CancellationToken cancellationToken = default)
        {
            var currentUser = _userActions.CurrentUser;
            if (currentUser is null)
            {
                throw new UnauthorizedAccessException("A user must be logged in to send messages.");
            }

            var outgoingMessage = new SerialMessage(currentUser.Id, message);
            await _repository.AddMessage(outgoingMessage, cancellationToken);
        }
    }
}
