using Microsoft.AspNetCore.Mvc;
using GitHub.Service;
using Portfolio.API.Models;
using Octokit;

namespace Portfolio.API.Controllers
{
    /// <summary>
    /// Controller לניהול Portfolio - תיק עבודות
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class PortfolioController : ControllerBase
    {
        private readonly IGitHubService _gitHubService;
        private readonly GitHubClient _detailsClient;

        public PortfolioController(IGitHubService gitHubService)
        {
            _gitHubService = gitHubService;

            // Client נוסף לשליפת פרטים מפורטים
            _detailsClient = new GitHubClient(new ProductHeaderValue("CVSiteApp"));
        }

        /// <summary>
        /// מחזירה את רשימת ה-repositories שלך עם מידע מפורט
        /// GET: api/Portfolio/repositories
        /// </summary>
        [HttpGet("repositories")]
        public async Task<ActionResult<IEnumerable<RepositoryDto>>> GetPortfolio()
        {
            try
            {
                // שלב 1: שליפת כל ה-repositories (מ-Cache או מ-GitHub)
                var repos = await _gitHubService.GetUserRepositoriesAsync();

                var dtos = new List<RepositoryDto>();

                // שלב 2: עבור כל repository - שלוף מידע מפורט
                foreach (var repo in repos)
                {
                    // שליפת שפות פיתוח
                    var languages = await _detailsClient.Repository
                        .GetAllLanguages(repo.Id);

                    // שליפת ה-Commit האחרון
                    var apiOptions = new ApiOptions
                    {
                        PageSize = 1,
                        PageCount = 1
                    };

                    var commits = await _detailsClient.Repository.Commit
                        .GetAll(repo.Owner.Login, repo.Name, apiOptions);

                    var lastCommit = commits.FirstOrDefault()?.Commit.Author.Date;

                    // שליפת Pull Requests
                    var prs = await _detailsClient.PullRequest
                        .GetAllForRepository(repo.Id);

                    // יצירת ה-DTO
                    dtos.Add(new RepositoryDto
                    {
                        Name = repo.Name,
                        Description = repo.Description,
                        Languages = languages.ToDictionary(
                            l => l.Name,
                            l => l.NumberOfBytes),
                        LastCommitDate = lastCommit?.DateTime,
                        StarsCount = repo.StargazersCount,
                        PullRequestsCount = prs.Count,
                        WebsiteUrl = repo.Homepage,
                        HtmlUrl = repo.HtmlUrl
                    });
                }

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "שגיאה בשליפת הנתונים מ-GitHub",
                    details = ex.Message
                });
            }
        }

        /// <summary>
        /// חיפוש repositories ציבוריים
        /// GET: api/Portfolio/search?name=game&language=csharp&username=microsoft
        /// </summary>
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<RepositoryDto>>> SearchRepositories(
            [FromQuery] string? name,
            [FromQuery] string? language,
            [FromQuery] string? username)
        {
            try
            {
                // חיפוש repositories
                var repos = await _gitHubService.SearchRepositoriesAsync(
                    name,
                    language,
                    username);

                // המרה ל-DTOs (פשוט יותר כי אין כל כך הרבה מידע)
                var dtos = repos.Select(r => new RepositoryDto
                {
                    Name = r.Name,
                    Description = r.Description,
                    Languages = string.IsNullOrEmpty(r.Language)
                        ? new Dictionary<string, long>()
                        : new Dictionary<string, long> { { r.Language, 0 } },
                    LastCommitDate = r.PushedAt?.DateTime,
                    StarsCount = r.StargazersCount,
                    PullRequestsCount = 0, // לא זמין בחיפוש
                    WebsiteUrl = r.Homepage,
                    HtmlUrl = r.HtmlUrl
                }).ToList();

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "שגיאה בחיפוש repositories",
                    details = ex.Message
                });
            }
        }
    }
}