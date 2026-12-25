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
builder.Services.AddSingleton<IAgentChatService>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var enabled = configuration.GetValue<bool>("AI:Enabled");
    var apiKey = configuration["AI:ApiKey"] ??
                 Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    if (!enabled || string.IsNullOrWhiteSpace(apiKey))
        return new DeterministicAgentChatService();

    var model = configuration["AI:Model"] ?? "gpt-4o-mini";
    IChatClient chatClient = new OpenAIClient(apiKey)
        .GetChatClient(model)
        .AsIChatClient();
    return new GroundedAgentChatService(chatClient);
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
