
using IntelliumTaskApi.Data;
using IntelliumTaskApi.Middleware;
using IntelliumTaskApi.Services;
using Microsoft.EntityFrameworkCore;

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
builder.Services.AddSwaggerGen();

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
app.UseHttpsRedirection();

app.UseMiddleware<CurrentUserMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.Run();
