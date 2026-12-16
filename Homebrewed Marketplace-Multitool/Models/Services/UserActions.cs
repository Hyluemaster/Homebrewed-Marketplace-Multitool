using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Persistence;
using Homebrewed_Marketplace_Multitool.Persistence.Repositories;
using Isopoh.Cryptography.Argon2;

namespace Homebrewed_Marketplace_Multitool.Models.Services
{
    public class UserActions
    {
        private const int SaltLength = 16;
        private const int HashLength = 32;
        private readonly UserRepository _userRepository;

        public Database DB { get; }

        private User? _currentUser;

        public event EventHandler? CurrentUserChanged;

        public User? CurrentUser
        {
            get => _currentUser;
            private set
            {
                if (ReferenceEquals(_currentUser, value))
                {
                    return;
                }

                _currentUser = value;
                CurrentUserChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public UserActions(Database? database = null)
        {
            DB = database ?? new Database();
            _userRepository = new UserRepository(DB);
        }

        public async Task<bool> Register(
            string username,
            string password,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(username);

            if (!IsValidPassword(password))
            {
                return false;
            }

            var passwordHash = HashPassword(password);
            return await _userRepository.Register(username, passwordHash, cancellationToken);
        }

        public async Task<User?> LogIn(
            string username,
            string password,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(username);
            ArgumentNullException.ThrowIfNull(password);
            CurrentUser = null;

            var userRecord = await _userRepository.FindByUsername(username, cancellationToken);
            if (userRecord is null)
            {
                return null;
            }

            var passwordBytes = Encoding.UTF8.GetBytes(password);
            try
            {
                if (!Argon2.Verify(userRecord.PasswordHash, passwordBytes))
                {
                    return null;
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(passwordBytes);
            }

            CurrentUser = new User(
                userRecord.Id,
                userRecord.DisplayName,
                userRecord.Username,
                userRecord.Group
            );
            return CurrentUser;
        }

        private static bool IsValidPassword(string password) =>
            password is not null
            && password.Length is >= 3 and <= 30
            && password.Any(char.IsUpper)
            && password.Any(char.IsLower)
            && password.Any(char.IsDigit)
            && password.Any(character => char.IsPunctuation(character) || char.IsSymbol(character));

        private static string HashPassword(string password)
        {
            var passwordBytes = Encoding.UTF8.GetBytes(password);
            try
            {
                var config = new Argon2Config
                {
                    Type = Argon2Type.HybridAddressing,
                    Version = Argon2Version.Nineteen,
                    TimeCost = 3,
                    MemoryCost = 65536,
                    Lanes = 4,
                    Threads = 4,
                    Password = passwordBytes,
                    Salt = RandomNumberGenerator.GetBytes(SaltLength),
                    Secret = Array.Empty<byte>(),
                    AssociatedData = Array.Empty<byte>(),
                    HashLength = HashLength
                };

                using var hash = new Argon2(config).Hash();
                return config.EncodeString(hash.Buffer);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(passwordBytes);
            }
        }
    }
}
