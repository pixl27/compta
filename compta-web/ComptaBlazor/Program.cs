using ComptaBlazor.Components;
using ComptaBlazor.Services;
using ComptaBlazor.Shared;
using ComptaBlazor.Client.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddControllers();
// Database service configuration
builder.Services.AddSingleton<IDatabaseService>(sp => 
{
    var config = sp.GetRequiredService<IConfiguration>();
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var connectionString = config.GetConnectionString("DefaultConnection") 
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    return new DatabaseService(connectionString, env);
});

// Session service for user/company management
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<TextService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(ComptaBlazor.Client.Components.Pages.Counter).Assembly);

app.MapControllers();

app.Run();
