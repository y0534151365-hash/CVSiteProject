
namespace Portfolio.API.Models
{
    /// <summary>
    /// מודל שמכיל את המידע על Repository שנרצה להחזיר ללקוח
    /// </summary>
    public class RepositoryDto
    {
        // שם ה-Repository
        public string Name { get; set; } = string.Empty;

        // תיאור ה-Repository
        public string? Description { get; set; }

        // שפות פיתוח (שם שפה + מספר bytes)
        public Dictionary<string, long> Languages { get; set; } = new();

        // תאריך ה-Commit האחרון
        public DateTime? LastCommitDate { get; set; }

        // מספר כוכבים
        public int StarsCount { get; set; }

        // מספר Pull Requests
        public int PullRequestsCount { get; set; }

        // קישור לאתר (אם יש)
        public string? WebsiteUrl { get; set; }

        // קישור ל-Repository ב-GitHub
        public string HtmlUrl { get; set; } = string.Empty;
    }
}