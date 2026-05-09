using ContextReloaded.Services;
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

        services.AddSingleton(sp =>
        {
            var kernelBuilder = Kernel.CreateBuilder();

            kernelBuilder.AddOpenAIChatCompletion(
                modelId: configuration["OpenAiConfigurations:ChatCompletionModel"]!,
                apiKey: configuration["OpenAiConfigurations:ApiKey"]!);

            kernelBuilder.AddOpenAITextEmbeddingGeneration(configuration["OpenAiConfigurations:EmbeddingModel"], apiKey: configuration["OpenAiConfigurations:ApiKey"]!);

            var kernel = kernelBuilder.Build();
            return kernel;
        });

        services.AddScoped<RagServices>();
        services.AddScoped<FileService>();
    }
}
