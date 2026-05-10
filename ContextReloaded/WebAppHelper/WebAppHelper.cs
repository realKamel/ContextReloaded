using ContextReloaded.Services;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using MongoDB.Driver;

namespace ContextReloaded.WebAppHelper;

public static class WebAppHelper
{
    public static void AddWebAppServices(this IServiceCollection services,
    IConfiguration configuration, IWebHostEnvironment environment)
    {
        if (environment.IsDevelopment())
        {
            services.AddControllersWithViews()
                .AddRazorRuntimeCompilation();
        }
        else
        {
            services.AddControllersWithViews();
        }
        services.AddSingleton<IMongoClient>(sp =>
        {
            var connectionString = configuration.GetSection("MongoDbConfig")["ConnectionString"];
            return new MongoClient(connectionString);
        });

        services.AddSingleton(sp =>
        {
            var client = sp.GetRequiredService<IMongoClient>();
            var databaseName = configuration.GetSection("MongoDbConfig")["DatabaseName"];
            return client.GetDatabase(databaseName);
        });

        services.AddKernel();

        // Register OpenAI services into the SAME DI container
        services.AddOpenAIChatCompletion(
            modelId: configuration["OpenAiConfigurations:ChatCompletionModel"]!,
            apiKey: configuration["OpenAiConfigurations:ApiKey"]!
        );

#pragma warning disable SKEXP0010 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
        services.AddOpenAIEmbeddingGenerator(
            modelId: configuration["OpenAiConfigurations:EmbeddingModel"]!,
            apiKey: configuration["OpenAiConfigurations:ApiKey"]!
        );
#pragma warning restore SKEXP0010 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

        services.AddScoped<RagServices>();
        services.AddScoped<FileService>();
    }
}
