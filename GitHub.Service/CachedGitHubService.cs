using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Octokit;

namespace GitHub.Service
{
    /// <summary>
    /// Decorator שמוסיף Caching חכם ל-GitHubService
    /// </summary>
    public class CachedGitHubService : IGitHubService
    {
        private readonly GitHubService _innerService;
        private readonly IMemoryCache _cache;
        private readonly GitHubClient _activityClient;
        private readonly string _username;

        // מפתחות ייחודיים ל-Cache
        private const string ReposCacheKey = "UserRepositories";
        private const string LastFetchTimeCacheKey = "LastFetchTime";

        // זמן שמירה ב-Cache - 30 דקות (גיבוי למקרה של בעיה)
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);

        public CachedGitHubService(
            GitHubService innerService,
            IMemoryCache cache,
            IOptions<GitHubOptions> options)
        {
            _innerService = innerService;
            _cache = cache;
            _username = options.Value.Username;

            // Client נפרד לבדיקת Activity
            _activityClient = new GitHubClient(new ProductHeaderValue("CVSiteApp"));

            // אם יש טוקן - נזדהה
            if (!string.IsNullOrEmpty(options.Value.Token))
            {
                _activityClient.Credentials = new Credentials(options.Value.Token);
            }
        }

        /// <summary>
        /// שולף repositories עם Caching חכם
        /// </summary>
        public async Task<IReadOnlyList<Repository>> GetUserRepositoriesAsync()
        {
            // שלב 1: בדיקה אם יש נתונים ב-Cache
            var cachedRepos = _cache.Get<IReadOnlyList<Repository>>(ReposCacheKey);
            var lastFetchTime = _cache.Get<DateTimeOffset?>(LastFetchTimeCacheKey);

            // שלב 2: בדיקה האם היתה פעילות חדשה
            if (cachedRepos != null && lastFetchTime.HasValue)
            {
                // שלוף את ה-Event האחרון של המשתמש
                var hasNewActivity = await CheckForNewActivityAsync(lastFetchTime.Value);

                if (!hasNewActivity)
                {
                    // אין פעילות חדשה - החזר מה-Cache!
                    Console.WriteLine($"[Cache Hit] אין פעילות חדשה, מחזיר מ-Cache");
                    return cachedRepos;
                }
                else
                {
                    // יש פעילות חדשה - נקה Cache!
                    Console.WriteLine($"[Cache Miss] נמצאה פעילות חדשה, מנקה Cache ושולף מחדש");
                    _cache.Remove(ReposCacheKey);
                    _cache.Remove(LastFetchTimeCacheKey);
                }
            }

            // שלב 3: שליפה מ-GitHub (אין ב-Cache או יש פעילות חדשה)
            Console.WriteLine($"[Fetching] שולף מ-GitHub...");
            var repos = await _innerService.GetUserRepositoriesAsync();

            // שלב 4: שמירה ב-Cache
            var now = DateTimeOffset.UtcNow;

            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _cacheExpiration
            };

            _cache.Set(ReposCacheKey, repos, cacheOptions);
            _cache.Set(LastFetchTimeCacheKey, now, cacheOptions);

            Console.WriteLine($"[Cached] נשמר ב-Cache בזמן: {now}");

            return repos;
        }

        /// <summary>
        /// בודק האם היתה פעילות חדשה ב-GitHub מאז זמן נתון
        /// </summary>
        private async Task<bool> CheckForNewActivityAsync(DateTimeOffset lastFetchTime)
        {
            try
            {
                // שלוף את ה-Events האחרונים (רק 1!)
                var events = await _activityClient.Activity.Events
                    .GetAllUserPerformed(_username, new ApiOptions { PageSize = 1, PageCount = 1 });

                // אם אין Events בכלל - אין פעילות חדשה
                if (!events.Any())
                {
                    return false;
                }

                // בדוק אם ה-Event האחרון קרה אחרי השליפה האחרונה
                var latestEventTime = events.First().CreatedAt;

                Console.WriteLine($"[Activity Check] Event אחרון: {latestEventTime}, שליפה אחרונה: {lastFetchTime}");

                return latestEventTime > lastFetchTime;
            }
            catch (Exception ex)
            {
                // אם יש בעיה בבדיקה - נחזיר false (נשאר עם Cache)
                Console.WriteLine($"[Activity Check Error] {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// חיפוש - לא משתמש ב-Cache
        /// </summary>
        public async Task<IReadOnlyList<Repository>> SearchRepositoriesAsync(
            string? repoName,
            string? language,
            string? username)
        {
            return await _innerService.SearchRepositoriesAsync(
                repoName,
                language,
                username);
        }
    }
}