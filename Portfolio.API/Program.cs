using GitHub.Service;

var builder = WebApplication.CreateBuilder(args);

// ========================================
// הוספת Services
// ========================================

// Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Memory Cache (לCaching בהמשך)
builder.Services.AddMemoryCache();

// ========================================
// Configure Options - הזרקת ההגדרות!
// ========================================
builder.Services.Configure<GitHubOptions>(
    builder.Configuration.GetSection(GitHubOptions.SectionName)
);

// ========================================
// רישום GitHubService
// ========================================
// רישום ה-Service המקורי (ללא interface)
builder.Services.AddScoped<GitHubService>();

// רישום ה-Decorator שעוטף אותו עם Caching
builder.Services.AddScoped<IGitHubService, CachedGitHubService>();
// ========================================
// Build & Run
// ========================================
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();