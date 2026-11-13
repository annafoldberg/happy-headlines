using Messaging.RabbitMQ;
using Monitoring;
using NewsletterService.Clients;
using NewsletterService.ReleaseToggles;
using NewsletterService.Services;
using NewsletterService.Workers;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<INewsletterService, NewsletterService.Services.NewsletterService>();
builder.Services.AddClients(builder.Configuration);
builder.Services.AddHostedService<ArticlePublishedWorker>();
builder.Services.AddHostedService<SubscriberCreatedWorker>();
builder.Services.AddMessaging(builder.Configuration);
builder.Services.AddMonitoring(builder.Configuration, builder.Environment);
await builder.Services.AddFeatureHubAsync(builder.Configuration);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()));

builder.Services.AddSwaggerGen();    

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
