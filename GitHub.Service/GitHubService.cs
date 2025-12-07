using Octokit;
using Microsoft.Extensions.Options;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GitHub.Service
{
    // Interface - מגדיר מה הפונקציות שהשירות מספק
    public interface IGitHubService
    {
        Task<IReadOnlyList<Repository>> GetUserRepositoriesAsync();
        Task<IReadOnlyList<Repository>> SearchRepositoriesAsync(
            string? repoName,
            string? language,
            string? username);
    }

    // Implementation - המימוש האמיתי
    public class GitHubService : IGitHubService
    {
        private readonly GitHubClient _client;
        private readonly string _username;

        // Constructor - מקבל את ההגדרות (Username + Token)
        public GitHubService(IOptions<GitHubOptions> options)
        {
            var opts = options.Value;
            _username = opts.Username;

            // יצירת Client של Octokit
            _client = new GitHubClient(new ProductHeaderValue("CVSiteApp"));

            // אם יש טוקן - נזדהה
            if (!string.IsNullOrEmpty(opts.Token))
            {
                _client.Credentials = new Credentials(opts.Token);
            }
        }

        // פונקציה 1: שליפת כל הפרויקטים של המשתמש
        public async Task<IReadOnlyList<Repository>> GetUserRepositoriesAsync()
        {
            return await _client.Repository.GetAllForUser(_username);
        }

        // פונקציה 2: חיפוש repositories ציבוריים
        public async Task<IReadOnlyList<Repository>> SearchRepositoriesAsync(
    string? repoName,
    string? language,
    string? username)
        {
            // בונה תנאי חיפוש
            var searchTerms = new List<string>();

            if (!string.IsNullOrEmpty(repoName))
                searchTerms.Add(repoName);

            if (!string.IsNullOrEmpty(language))
                searchTerms.Add($"language:{language}");

            if (!string.IsNullOrEmpty(username))
                searchTerms.Add($"user:{username}");

            // קביעת ה-Term
            string searchTerm = searchTerms.Count > 0
                ? string.Join(" ", searchTerms)
                : "stars:>0";

            // יצירת בקשת חיפוש עם ה-Term
            var request = new SearchRepositoriesRequest(searchTerm);

            var result = await _client.Search.SearchRepo(request);
            return result.Items;
        }
    }
}
