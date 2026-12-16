using System;
using System.Collections.Generic;
using System.Text;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Services;
using MySqlConnector;
using System.Threading;
using System.Threading.Tasks;

namespace Homebrewed_Marketplace_Multitool.Models.Modules
{
    public class Blackboard
    {
        public Database DB = new Database(
            "server=localhost;" +
            "user=root;" +
            "password=;" +
            "database=homebrewed-marketplace_general-db"
        );
        public List<BlackboardPost> Posts { get; private set; } = new List<BlackboardPost>();

        public Blackboard()
        {
        }

        public async Task<BlackboardPost> Post(
            string title,
            ulong userId,
            string content,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentNullException.ThrowIfNull(content);

            var post = new BlackboardPost(
                0,
                title,
                Encoding.UTF8.GetBytes(content),
                userId
            );

            await using var connection = await DB.OpenConnectionAsync(cancellationToken);
            await using var command = new MySqlCommand(
                "INSERT INTO blackboard (Title, `Original Poster`, Content) " +
                "VALUES (@title, @userId, @content)",
                connection
            );
            command.Parameters.AddWithValue("@title", post.Name);
            command.Parameters.AddWithValue("@userId", post.OPId);
            command.Parameters.AddWithValue(
                "@content",
                Encoding.UTF8.GetString(post.Content ?? Array.Empty<byte>())
            );

            if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                throw new InvalidOperationException("The Blackboard post was not inserted.");
            }

            post.Id = Convert.ToUInt64(command.LastInsertedId);
            Posts.Add(post);
            return post;
        }

        public async Task<List<BlackboardPost>> LoadBlackboard(
            CancellationToken cancellationToken = default)
        {
            var posts = new List<BlackboardPost>();
            await using var connection = await DB.OpenConnectionAsync(cancellationToken);
            await using var command = new MySqlCommand(
                "SELECT BID, Title, `Original Poster` FROM blackboard ORDER BY BID DESC",
                connection
            );
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                posts.Add(new BlackboardPost(
                    Convert.ToUInt64(reader["BID"]),
                    reader.GetString("Title"),
                    null,
                    Convert.ToUInt64(reader["Original Poster"])
                ));
            }

            Posts = posts;
            return Posts;
        }

        public async Task<BlackboardPost?> LoadPost(
            ulong postId,
            CancellationToken cancellationToken = default)
        {
            BlackboardPost? post;
            await using (var connection = await DB.OpenConnectionAsync(cancellationToken))
            await using (var command = new MySqlCommand(
                "SELECT BID, Title, `Original Poster`, Content, `CreationDate` " +
                "FROM blackboard WHERE BID = @postId LIMIT 1",
                connection
            ))
            {
                command.Parameters.AddWithValue("@postId", postId);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken))
                {
                    return null;
                }

                var content = reader.IsDBNull(reader.GetOrdinal("Content"))
                    ? null
                    : Encoding.UTF8.GetBytes(reader.GetString("Content"));
                post = new BlackboardPost(
                    Convert.ToUInt64(reader["BID"]),
                    reader.GetString("Title"),
                    content,
                    Convert.ToUInt64(reader["Original Poster"]),
                    reader.GetDateTime("CreationDate")
                );
            }

            await using (var connection = await DB.OpenConnectionAsync(cancellationToken))
            await using (var command = new MySqlCommand(
                "SELECT c.CID, c.BID, c.UID, c.`Comment`, " +
                "COALESCE(u.Username, CAST(c.UID AS CHAR)) AS Username, " +
                "COALESCE(u.Nickname, u.Username, CONCAT('User ', c.UID)) AS DisplayName " +
                "FROM comments c LEFT JOIN students u ON c.UID = u.UID " +
                "WHERE c.BID = @postId ORDER BY c.CID ASC",
                connection
            ))
            {
                command.Parameters.AddWithValue("@postId", postId);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    var commentUserId = Convert.ToUInt64(reader["UID"]);
                    post.Comments.Add(new BlackboardComment(
                        Convert.ToUInt64(reader["CID"]),
                        Convert.ToUInt64(reader["BID"]),
                        commentUserId,
                        reader.GetString("Comment"),
                        reader.GetString("Username"),
                        reader.GetString("DisplayName"),
                        commentUserId == post.OPId
                    ));
                }
            }

            return post;
        }

        public async Task<BlackboardComment> AddComment(
            ulong postId,
            ulong userId,
            string content,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(content);

            await using var connection = await DB.OpenConnectionAsync(cancellationToken);
            await using var command = new MySqlCommand(
                "INSERT INTO comments (BID, UID, `Comment`) VALUES (@postId, @userId, @content)",
                connection
            );
            command.Parameters.AddWithValue("@postId", postId);
            command.Parameters.AddWithValue("@userId", userId);
            command.Parameters.Add("@content", MySqlDbType.Text).Value = content;

            if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                throw new InvalidOperationException("The comment was not inserted.");
            }

            return new BlackboardComment(
                Convert.ToUInt64(command.LastInsertedId),
                postId,
                userId,
                content,
                string.Empty,
                string.Empty,
                false
            );
        }
    }
}