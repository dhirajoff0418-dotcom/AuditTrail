using Infrastructure.Auditing.Abstractions;
using Infrastructure.Auditing.AspNetCore;
using Infrastructure.Auditing.Core;
using Infrastructure.Auditing.EF;
using Infrastructure.Auditing.Sinks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MongoDB.Driver;

namespace Infrastructure.Auditing.Extensions;

/// <summary>
/// Extension methods for configuring the auditing system.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the auditing infrastructure to the service collection.
    /// </summary>
    public static IServiceCollection AddAuditing(
        this IServiceCollection services,
        Action<AuditOptions>? configure = null)
    {
        // Configure options
        var options = new AuditOptions();
        configure?.Invoke(options);
        services.AddSingleton(options);

        // Register core services
        services.TryAddSingleton<IAuditConfigurator, DefaultAuditConfigurator>();
        services.TryAddSingleton<IAuditPolicy, DefaultAuditPolicy>();
        services.TryAddSingleton<IAuditValueMasker, DefaultAuditValueMasker>();
        services.TryAddSingleton<ChangeDiffer>();
        services.TryAddSingleton<AuditEventFactory>();

        // Register context provider (HTTP-based by default)
        services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.TryAddSingleton<IAuditContextProvider, HttpAuditContextProvider>();

        // Register pipeline
        services.TryAddSingleton<IAuditPipeline, AuditPipeline>();

        return services;
    }

    /// <summary>
    /// Adds an audit sink to the pipeline.
    /// </summary>
    public static IServiceCollection AddAuditSink<TSink>(
        this IServiceCollection services)
        where TSink : class, IAuditSink
    {
        services.AddSingleton<IAuditSink, TSink>();
        return services;
    }

    /// <summary>
    /// Adds the in-memory audit sink (for testing).
    /// </summary>
    public static IServiceCollection AddInMemoryAuditSink(this IServiceCollection services)
    {
        return services.AddAuditSink<InMemoryAuditSink>();
    }

    /// <summary>
    /// Adds the EF Core audit sink with a DbContext factory.
    /// </summary>
    public static IServiceCollection AddEfAuditSink(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureDbContext)
    {
        services.AddDbContextFactory<AuditDbContext>(configureDbContext);
        return services.AddAuditSink<EfAuditSink>();
    }

    /// <summary>
    /// Adds the EF Core audit sink using an existing DbContext.
    /// </summary>
    public static IServiceCollection AddEfAuditSink<TContext>(
        this IServiceCollection services)
        where TContext : DbContext
    {
        // This assumes TContext has AuditRecords DbSet
        // For a more flexible approach, you might want to use a factory pattern
        services.AddAuditSink<EfAuditSink>();
        return services;
    }

    /// <summary>
    /// Adds the MongoDB audit sink.
    /// </summary>
    public static IServiceCollection AddMongoAuditSink(
        this IServiceCollection services,
        string connectionString,
        string databaseName,
        string collectionName = "audit_events")
    {
        services.AddSingleton<IMongoClient>(sp => new MongoClient(connectionString));
        services.AddSingleton<IMongoDatabase>(sp =>
        {
            var client = sp.GetRequiredService<IMongoClient>();
            return client.GetDatabase(databaseName);
        });
        services.AddSingleton<IAuditSink>(sp =>
        {
            var database = sp.GetRequiredService<IMongoDatabase>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<MongoAuditSink>>();
            return new MongoAuditSink(database, collectionName, logger);
        });
        return services;
    }

    /// <summary>
    /// Configures EF Core DbContext to use audit interceptor.
    /// </summary>
    public static DbContextOptionsBuilder AddAuditInterceptor(
        this DbContextOptionsBuilder optionsBuilder,
        IServiceProvider serviceProvider)
    {
        var eventFactory = serviceProvider.GetRequiredService<AuditEventFactory>();
        var pipeline = serviceProvider.GetRequiredService<IAuditPipeline>();
        var configurator = serviceProvider.GetRequiredService<IAuditConfigurator>();
        var options = serviceProvider.GetRequiredService<AuditOptions>();
        var logger = serviceProvider.GetService<Microsoft.Extensions.Logging.ILogger<AuditSaveChangesInterceptor>>();

        var interceptor = new AuditSaveChangesInterceptor(
            eventFactory,
            pipeline,
            configurator,
            options,
            logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditSaveChangesInterceptor>.Instance
        );

        return optionsBuilder.AddInterceptors(interceptor);
    }

    /// <summary>
    /// Adds audit middleware to the pipeline.
    /// </summary>
    public static IApplicationBuilder UseAuditing(this IApplicationBuilder app)
    {
        return app.UseMiddleware<AuditMiddleware>();
    }

    /// <summary>
    /// Registers audit services for MongoDB extension methods.
    /// After calling this, you can use extension methods like InsertOneWithAuditAsync, ReplaceOneWithAuditAsync, etc.
    /// </summary>
    public static IServiceCollection EnableMongoAutoAuditing(this IServiceCollection services)
    {
        // Services are already registered by AddAuditing()
        // This method is just for clarity and future extensibility
        return services;
    }
}

