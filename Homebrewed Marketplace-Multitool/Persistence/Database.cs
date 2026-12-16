using System;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Persistence
{
	/// <summary>Creates connections to the application's MySQL database.</summary>
	public sealed class Database
	{
		private const string DefaultConnectionString =
			"server=localhost;" +
			"user=root;" +
			"password=;" +
			"database=homebrewed-marketplace_general-db";

		private readonly string _connectionString;

		public Database() : this(DefaultConnectionString)
		{
		}

		public Database(string connectionString)
		{
			if (string.IsNullOrWhiteSpace(connectionString))
				throw new ArgumentException("A connection string is required.", nameof(connectionString));

			_connectionString = connectionString;
		}

		/// <summary>Creates a new unopened MySQL connection.</summary>
		public MySqlConnection CreateConnection() => new MySqlConnection(_connectionString);

		/// <summary>Opens a connection. The caller is responsible for disposing it.</summary>
		public MySqlConnection OpenConnection()
		{
			var connection = CreateConnection();
			try
			{
				connection.Open();
				return connection;
			}
			catch
			{
				connection.Dispose();
				throw;
			}
		}

		/// <summary>Opens a connection. The caller is responsible for disposing it.</summary>
		public async Task<MySqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
		{
			var connection = CreateConnection();
			try
			{
				await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
				return connection;
			}
			catch
			{
				await connection.DisposeAsync().ConfigureAwait(false);
				throw;
			}
		}
	}
}
