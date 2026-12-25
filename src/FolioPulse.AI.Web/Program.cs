using FolioPulse.AI.Web.Components;
using FolioPulse.AI.Agents.Orchestration;
using FolioPulse.AI.Core.Services;
using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Agents.Services;
using Microsoft.Extensions.AI;
using OpenAI;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<IPortfolioCalculator, PortfolioCalculator>();
builder.Services.AddSingleton<IChatClient>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var enabled = configuration.GetValue<bool>("AI:Enabled");
    var apiKey = configuration["AI:ApiKey"] ??
                 Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    if (!enabled || string.IsNullOrWhiteSpace(apiKey))
        throw new InvalidOperationException("An AI chat client requires AI:Enabled and an API key.");

    var model = configuration["AI:Model"] ?? "gpt-4o-mini";
    return new OpenAIClient(apiKey)
        .GetChatClient(model)
        .AsIChatClient();
});
builder.Services.AddSingleton<IAgentChatService>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var enabled = configuration.GetValue<bool>("AI:Enabled");
    var apiKey = configuration["AI:ApiKey"] ??
                 Environment.GetEnvironmentVariable("OPENAI_API_KEY");
    if (!enabled || string.IsNullOrWhiteSpace(apiKey))
        return new DeterministicAgentChatService();
    return new GroundedAgentChatService(serviceProvider.GetRequiredService<IChatClient>());
});
builder.Services.AddSingleton<IPortfolioChatService>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var enabled = configuration.GetValue<bool>("AI:Enabled");
    var apiKey = configuration["AI:ApiKey"] ??
                 Environment.GetEnvironmentVariable("OPENAI_API_KEY");
    if (!enabled || string.IsNullOrWhiteSpace(apiKey))
        return new DeterministicPortfolioChatService();
    return new GroundedPortfolioChatService(serviceProvider.GetRequiredService<IChatClient>());
});
builder.Services.AddScoped<IPortfolioReviewOrchestrator>(serviceProvider =>
{
    var calculator = serviceProvider.GetRequiredService<IPortfolioCalculator>();
    var chatService = serviceProvider.GetRequiredService<IAgentChatService>();
    return new PortfolioReviewOrchestrator(calculator, chatService);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
