using System;
using System.Collections.ObjectModel;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Modules;
using Homebrewed_Marketplace_Multitool.Models.Services;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.ViewModels;

public partial class BlackboardViewModel : ViewModelBase, IDisposable
{
    private readonly Blackboard _blackboard = new();
    private readonly UserActions _userActions;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreatePostCommand))]
    private string _postTitle = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreatePostCommand))]
    private string _postContent = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreatePostCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddCommentCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = "Loading Blackboard posts...";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommentCommand))]
    private string _commentContent = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommentCommand))]
    private BlackboardPost? _selectedPost;

    [ObservableProperty]
    private BlackboardPost? _loadedPost;

    [ObservableProperty]
    private string _selectedPostContent = string.Empty;

    public ObservableCollection<BlackboardPost> Posts { get; } = new();
    public ObservableCollection<BlackboardComment> Comments { get; } = new();

    public bool IsLoggedIn => _userActions.CurrentUser is not null;
    public bool IsGuest => !IsLoggedIn;
    public bool HasLoadedPost => LoadedPost is not null;
    public bool CanShowCommentForm => IsLoggedIn && HasLoadedPost;

    public bool CanCreatePost =>
        !IsBusy
        && IsLoggedIn
        && !string.IsNullOrWhiteSpace(PostTitle)
        && !string.IsNullOrWhiteSpace(PostContent);

    public bool CanAddComment =>
        !IsBusy
        && IsLoggedIn
        && SelectedPost is not null
        && !string.IsNullOrWhiteSpace(CommentContent);

    public BlackboardViewModel(UserActions userActions)
    {
        ArgumentNullException.ThrowIfNull(userActions);
        _userActions = userActions;
        _userActions.CurrentUserChanged += OnCurrentUserChanged;
        _ = LoadBlackboardAsync();
    }

    public void Dispose()
    {
        _userActions.CurrentUserChanged -= OnCurrentUserChanged;
    }

    [RelayCommand]
    private async Task LoadBlackboardAsync()
    {
        IsBusy = true;
        try
        {
            var posts = await _blackboard.LoadBlackboard();
            Posts.Clear();
            foreach (var post in posts)
            {
                Posts.Add(post);
            }

            SelectedPost = null;
            LoadedPost = null;
            SelectedPostContent = string.Empty;
            Comments.Clear();
            StatusMessage = Posts.Count == 0
                ? "There are no Blackboard posts yet."
                : $"{Posts.Count} post(s) loaded.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not load Blackboard posts. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task LoadPostAsync(BlackboardPost? post)
    {
        if (post is null)
        {
            SelectedPost = null;
            LoadedPost = null;
            SelectedPostContent = string.Empty;
            Comments.Clear();
            return;
        }

        IsBusy = true;
        try
        {
            var loadedPost = await _blackboard.LoadPost(post.Id);
            if (loadedPost is null)
            {
                SelectedPost = null;
                SelectedPostContent = string.Empty;
                Comments.Clear();
                StatusMessage = "That Blackboard post could not be found.";
                return;
            }

            LoadedPost = loadedPost;
            DisplayPost(loadedPost);
            StatusMessage = $"{Comments.Count} comment(s) loaded.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not load this post. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCreatePost))]
    private async Task CreatePostAsync()
    {
        var currentUser = _userActions.CurrentUser;
        if (currentUser is null)
        {
            StatusMessage = "Sign in before creating a Blackboard post.";
            return;
        }

        var title = PostTitle.Trim();
        var content = PostContent;
        if (title.Length == 0 || string.IsNullOrWhiteSpace(content))
        {
            StatusMessage = "Enter a title and content for your post.";
            return;
        }

        IsBusy = true;
        try
        {
            var post = await _blackboard.Post(title, currentUser.Id, content);
            Posts.Insert(0, post);
            SelectedPost = post;
            LoadedPost = post;
            SelectedPostContent = content;
            Comments.Clear();
            PostTitle = string.Empty;
            PostContent = string.Empty;
            StatusMessage = "Post created.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not create the post. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAddComment))]
    private async Task AddCommentAsync()
    {
        var currentUser = _userActions.CurrentUser;
        var selectedPost = SelectedPost;
        var content = CommentContent;
        if (currentUser is null || selectedPost is null)
        {
            StatusMessage = "Sign in and select a post before commenting.";
            return;
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            StatusMessage = "Enter a comment first.";
            return;
        }

        IsBusy = true;
        try
        {
            await _blackboard.AddComment(selectedPost.Id, currentUser.Id, content);
            var loadedPost = await _blackboard.LoadPost(selectedPost.Id);
            if (loadedPost is null)
            {
                SelectedPost = null;
                SelectedPostContent = string.Empty;
                Comments.Clear();
                StatusMessage = "The post could not be found after adding your comment.";
                return;
            }

            LoadedPost = loadedPost;
            DisplayPost(loadedPost);
            CommentContent = string.Empty;
            StatusMessage = "Comment added.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not add the comment. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void DisplayPost(BlackboardPost post)
    {
        SelectedPostContent = post.Content is null
            ? string.Empty
            : Encoding.UTF8.GetString(post.Content);
        Comments.Clear();
        foreach (var comment in post.Comments)
        {
            Comments.Add(comment);
        }
    }

    private void OnCurrentUserChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsLoggedIn));
        OnPropertyChanged(nameof(IsGuest));
        OnPropertyChanged(nameof(CanShowCommentForm));
        OnPropertyChanged(nameof(CanCreatePost));
        OnPropertyChanged(nameof(CanAddComment));
        CreatePostCommand.NotifyCanExecuteChanged();
        AddCommentCommand.NotifyCanExecuteChanged();
    }

    partial void OnLoadedPostChanged(BlackboardPost? value)
    {
        OnPropertyChanged(nameof(HasLoadedPost));
        OnPropertyChanged(nameof(CanShowCommentForm));
        OnPropertyChanged(nameof(CanAddComment));
        AddCommentCommand.NotifyCanExecuteChanged();
    }
}
