using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Persistence;
using Homebrewed_Marketplace_Multitool.Persistence.Repositories;

namespace Homebrewed_Marketplace_Multitool.Models.Modules;

public class Blackboard
{
    private readonly BlackboardRepository _repository;

    public Database DB { get; }
    public List<BlackboardPost> Posts { get; private set; } = new();

    public Blackboard(Database? database = null)
    {
        DB = database ?? new Database();
        _repository = new BlackboardRepository(DB);
    }

    public async Task<BlackboardPost> Post(
        string title,
        ulong userId,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);

        var post = await _repository.CreatePost(title, userId, content, cancellationToken);
        Posts.Add(post);
        return post;
    }

    public async Task<List<BlackboardPost>> LoadBlackboard(
        CancellationToken cancellationToken = default)
    {
        Posts = await _repository.LoadPosts(cancellationToken);
        return Posts;
    }

    public Task<BlackboardPost?> LoadPost(
        ulong postId,
        CancellationToken cancellationToken = default) =>
        _repository.LoadPost(postId, cancellationToken);

    public async Task<BlackboardComment> AddComment(
        ulong postId,
        ulong userId,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        return await _repository.AddComment(postId, userId, content, cancellationToken);
    }
}
