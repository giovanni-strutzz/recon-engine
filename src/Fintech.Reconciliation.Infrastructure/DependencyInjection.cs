using Amazon.S3;
using Amazon.SQS;
using Amazon.StepFunctions;
using Fintech.Reconciliation.Application.Interfaces;
using Fintech.Reconciliation.Domain.Repositories;
using Fintech.Reconciliation.Infrastructure.Cache;
using Fintech.Reconciliation.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using StackExchange.Redis;


namespace Fintech.Reconciliation.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Mongo Section
        var mongoURL = configuration.GetConnectionString("mongodb");
        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoURL));
        services.AddScoped<IReconciliationRepository, ReconciliationRepository>();
        
        // Redis Section
        var redisURL = configuration.GetConnectionString("redis");
        services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisURL!));
        services.AddScoped<ICacheService, CacheService>();
        
        // Serializer Section
        #pragma warning disable CS0618
        BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        #pragma warning restore CS0618
        var awsOptions = configuration.GetSection("AWS");
        var serviceURL = awsOptions["ServiceURL"];
        
        //AWS Section
        var s3 = new AmazonS3Config { ServiceURL = serviceURL, ForcePathStyle = true };
        var sqs = new AmazonSQSConfig { ServiceURL = serviceURL };
        var stepFunction = new AmazonStepFunctionsConfig { ServiceURL = serviceURL };

        services.AddSingleton<IAmazonS3>(new AmazonS3Client(s3));
        services.AddSingleton<IAmazonSQS>(new AmazonSQSClient(sqs));
        services.AddSingleton<IAmazonStepFunctions>(new AmazonStepFunctionsClient(stepFunction));
        
        return services;
    }
    
}