using Farmlands.Assistant;
using Farmlands.Infrastructure;
using Farmlands.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddFarmlandsInfrastructure(
    builder.Configuration.GetConnectionString("Farmlands")
    ?? throw new InvalidOperationException("Connection string 'Farmlands' is missing from configuration."));

// The rule-based interpreter stands in for an AI model. Register a model-backed IQuestionInterpreter here instead to use one.
builder.Services.AddSingleton<IQuestionInterpreter, RuleBasedInterpreter>();
builder.Services.AddScoped<IProductAssistant, ProductAssistant>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DatabaseInitializer.InitializeAsync(scope.ServiceProvider.GetRequiredService<FarmlandsDbContext>());
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Error");
	// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
	app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
