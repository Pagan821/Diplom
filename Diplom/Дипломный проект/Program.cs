using CinemaAggregator.Data;
using CinemaAggregator.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<SubscriptionService>();
builder.Services.AddScoped<IPaymentGateway, YooKassaPaymentGateway>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Мульти-кинотеатр — Модуль единой подписки",
        Version = "v1",
        Description = "API для управления единой подпиской: тарифы, оформление, оплата (ЮKassa sandbox), отмена и продление."
    });

    // Подключаем XML-комментарии из кода (они станут описаниями в Swagger)
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

    // Заголовок X-User-Id для удобства
    c.AddSecurityDefinition("X-User-Id", new OpenApiSecurityScheme
    {
        Name = "X-User-Id",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "Временный идентификатор пользователя (до внедрения JWT). Например: 11111111-1111-1111-1111-111111111111"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "X-User-Id"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Включаем генерацию XML-файла (нужно добавить в .csproj: <GenerateDocumentationFile>true</GenerateDocumentationFile>)
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Мульти-кинотеатр v1");
    c.DocumentTitle = "Мульти-кинотеатр — API";
    c.DefaultModelsExpandDepth(1);
    c.DisplayRequestDuration();
});

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithTags("Служебные")
   .WithSummary("Проверка работоспособности сервера")
   .WithDescription("Возвращает { status: 'ok' }, если сервер запущен и отвечает.");

app.Run();