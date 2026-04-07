using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using Serilog;
using Shipping.Service.Messaging;
using Shipping.Service.Persistence;
using Shipping.Service.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("ServiceName", "Shipping.Service"));

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<ShippingSimulationOptions>(builder.Configuration.GetSection(ShippingSimulationOptions.SectionName));

builder.Services.AddDbContext<ShippingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ShippingDb")));

builder.Services.AddSingleton<IConnection>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<RabbitMqOptions>>().Value;
    var factory = new ConnectionFactory
    {
        HostName = options.HostName,
        Port = options.Port,
        UserName = options.UserName,
        Password = options.Password,
        VirtualHost = options.VirtualHost,
        DispatchConsumersAsync = true,
        AutomaticRecoveryEnabled = true,
        TopologyRecoveryEnabled = true
    };

    return factory.CreateConnection("shipping-service");
});

builder.Services.AddSingleton<IShipmentFactory, ShipmentFactory>();
builder.Services.AddScoped<IShippingProcessor, ShippingProcessor>();
builder.Services.AddScoped<IShippingEventPublisher, RabbitMqShippingEventPublisher>();
builder.Services.AddHostedService<ShippingOutboxPublisherBackgroundService>();
builder.Services.AddHostedService<PaymentApprovedConsumer>();

var app = builder.Build();

await ShippingDbInitializer.InitializeAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
