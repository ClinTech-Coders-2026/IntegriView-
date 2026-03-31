using AiPaNavigator.Api.Services;
using Microsoft.EntityFrameworkCore;
using PriorAuthorizationAPI.Data;

var builder = WebApplication.CreateBuilder(args);

// ── Controllers + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "AI-PA Navigator API", Version = "v1" });
});

// ── EF Core → SQL Server
builder.Services.AddDbContext<AppDbContext>(opts =>
    opts.UseSqlServer(
        builder.Configuration.GetConnectionString("DBConnection"),
        sql => sql.EnableRetryOnFailure(3)   // transient fault handling
    ));

// ── Anthropic AI Service (typed HttpClient with timeout)
builder.Services.AddHttpClient<AnthropicService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// ── CORS — allow Angular dev server (localhost:4200)
builder.Services.AddCors(o => o.AddPolicy("AngularDev", p =>
    p.WithOrigins("http://localhost:4200")
     .AllowAnyHeader()
     .AllowAnyMethod()));

var app = builder.Build();

// ── Run EF migrations + seed on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();   // applies pending migrations (includes seed data)
}

// ── Middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "AI-PA Navigator v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("AngularDev");
app.UseAuthorization();
app.MapControllers();
app.Run();
