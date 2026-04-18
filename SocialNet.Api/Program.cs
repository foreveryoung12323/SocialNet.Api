using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SocialNet.Api.Data;
using SocialNet.Api.Hubs;
using SocialNet.Api.Services;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// 1. БАЗА ДАНИХ (SQLite)
builder.Services.AddDbContext<SocialNetDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. СЕРВІСИ (Dependency Injection)
builder.Services.AddHttpClient();
// Реєструємо наш сервіс транскрибації
builder.Services.AddScoped<IVoiceTranscriptService, HttpVoiceTranscriptService>();

builder.Services.AddScoped<ITranslationService, HttpTranslationService>();
// Реєструємо сховище файлів
builder.Services.AddSingleton(new AppStorage(builder.Environment.ContentRootPath));



// 3. АВТЕНТИФІКАЦІЯ (JWT)
var jwtKey = builder.Configuration["Jwt:Key"] ?? "super_secret_key_change_me_in_production_1234567890";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };

        // Для SignalR: читаємо токен з query string
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

// 4. СИСТЕМНІ СЕРВІСИ
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Налаштування CORS (щоб React на порту 3000 міг спілкуватися з API на порту 5258)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// 5. АВТОМАТИЧНЕ СТВОРЕННЯ БАЗИ (Safety Net)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SocialNetDbContext>();
    // EnsureCreated створить таблиці, якщо ти видалив socialnet.db
    context.Database.EnsureCreated();
}

// 6. MIDDLEWARE (Конвеєр обробки)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles(); // Для доступу до папок /uploads та /avatars
app.UseCors("AllowReact");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/chatHub");

app.Run();