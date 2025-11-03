/*
 * Partner Payout Service - Generated from Template
 * 
 * This ASP.NET Core Web API service handles partner payment operations.
 * The service configuration and available features depend on the template 
 * parameters selected during generation.
 * 
 * Core Architecture:
 * - Minimal API endpoints with OpenAPI documentation
 * - MediatR CQRS pattern for request handling
 * - Structured logging with Serilog and Elasticsearch
 * - Redis caching and session management
 * - Kafka event processing for transaction handling
 * - Partner API communication layer (REST or SOAP based on configuration)
 * 
 * Security features and transaction capabilities are enabled based on 
 * template generation parameters and partner requirements.
 */

using Payout.Bangladesh.IslamiBank.Api.Api;
using Payout.Bangladesh.IslamiBank.Api.Constants;
using VSoap.Client.Extensions;
using VSoap.Client.Enums;
using Payout.Bangladesh.IslamiBank.Api.Events;
using Payout.Bangladesh.IslamiBank.Api.Interfaces;
using Payout.Bangladesh.IslamiBank.Api.Services;
using VPayout.CommonService;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Persistence;
using VPayout.CommonService.Services;
using VUtility;

// Create application builder with configuration and logging setup
var builder = WebApplication.CreateBuilder(args);

// Configure Serilog with Elasticsearch for structured logging
builder.UseSerilogWithElasticsearch("Payout.Bangladesh.IslamiBank.Api", builder.Environment.IsDevelopment());

// Configure API documentation and exploration
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure database context with Dapper
builder.Services.AddSingleton<IDapperDbContext>(_ => new DapperDbContext(builder.Configuration));

// Configure MediatR for CQRS pattern implementation
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());

// Initialize common payout services and utilities
builder.Services.InitializeCommonServices(builder.Configuration);


// Register Kafka consumer as hosted service for transaction events
builder.Services.AddHostedService<ProcessTransactionEventReceiver>();

// Configure Redis for caching and session management
var host = builder.Configuration.GetSection("RedisConfiguration:Host").Get<string>() ?? "";
var port = builder.Configuration.GetSection("RedisConfiguration:Port").Get<int>();
var password = builder.Configuration.GetSection("RedisConfiguration:Password").Get<string>() ?? "";
builder.Services.AddVRedis(host, port, password);

// Register application-specific services
builder.Services.AddSingleton<IVLoggerFactory, VLoggerFactory>();  // Logger factory
builder.Services.AddSingleton<IVLogger, VDbLogger>();              // Database logger


builder.Services.AddTransient<IPartnerApiService, PartnerApiService>(); // Partner API communication

builder.Services.AddVSoapClient(SoapConstant.DEFAULT_CLIENT, options =>
{
    // VSoapClientOptions WSDL MAPPING GUIDE:
    //
    // BaseActionUrl: Optional - used to construct SOAPAction headers
    //    Option A: Use targetNamespace from WSDL + "/"
    ////    Example: <targetNamespace>http://tempuri.org</targetNamespace> -> options.BaseActionUrl = "http://tempuri.org/";
    //
    // DefaultSoapVersion: From WSDL binding type
    //    Example: <soap:binding transport="http://schemas.xmlsoap.org/soap/http" /> -> SoapVersion.Soap11
    //             <soap12:binding transport="http://schemas.xmlsoap.org/soap/http" /> -> SoapVersion.Soap12
    //
    // CustomNamespaces: From WSDL targetNamespace or schema namespaces
    ////    Example: xmlns:tem="http://tempuri.org/" -> options.CustomNamespaces["tem"] = "http://tempuri.org/";
    //
    options.DefaultSoapVersion = SoapVersion.Soap11;
    options.BaseActionUrl = SoapConstant.ACTION_BASE_URL;//TODO:Change as per wsdl

    // Configure namespace for each request envelope
    options.CustomNamespaces["tem"] = "http://tempuri.org/";//TODO:Change as per wsdl
    //Add more custom namespaces as needed and remove above if not needed
});

var app = builder.Build();

// Configure development-specific middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();    // Enable Swagger API documentation
    app.UseSwaggerUI();  // Enable Swagger UI interface
    app.RegisterTestEndpoints();
}

// Configure security and routing middleware
app.UseHttpsRedirection();  // Enforce HTTPS redirection

// Register minimal API endpoints
app.RegisterEndpoints();

// Start the application
await app.RunAsync();
