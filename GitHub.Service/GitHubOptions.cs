namespace GitHub.Service
{
    public class GitHubOptions
    {
        public const string SectionName = "GitHub";

        public string Username { get; set; } = string.Empty;

        public string Token { get; set; } = string.Empty;
    }
}
