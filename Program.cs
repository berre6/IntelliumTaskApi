
using IntelliumTaskApi.Data;
using IntelliumTaskApi.Middleware;
using IntelliumTaskApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı bağlantısını yapılandır.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// HTTP isteğine erişim servisini kaydet.
builder.Services.AddHttpContextAccessor();

// Mevcut kullanıcı servisini kaydet.
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Görev servisini kaydet.
builder.Services.AddScoped<ITaskService, TaskService>();

// Controller ve API dokümantasyon servislerini kaydet.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen(options =>
{
    // Swagger üzerinden X-User-Id header'ı gönderebilmek için tanımla.
    options.AddSecurityDefinition("UserId", new OpenApiSecurityScheme
    {
        Name = "X-User-Id",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "Enter a user ID: 1 (Admin), 2, 3 or 4 (Member)."
    });

    // Tanımlanan header'ı bütün endpoint'ler için kullan.
    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("UserId", document)] = []
        });
});

var app = builder.Build();

// Veritabanını oluştur ve başlangıç kullanıcılarını ekle.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    dbContext.Database.EnsureCreated();

    DbInitializer.Seed(dbContext);
}

// Geliştirme ortamında API dokümantasyonunu aç.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HTTP istek hattı.
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseHttpsRedirection();

app.UseMiddleware<CurrentUserMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.Run();
