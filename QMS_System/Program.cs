using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QMS_System.Models;
using QMS_System.Services;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using System.Text.Json;
using QMS_System.Handlers;
using SendEmail.Helpers;
using QMS_System.ViewModels.Auth;
using Microsoft.AspNetCore.Authorization;
using QMS_System.Authorization;
using QMS_System.Constants;
using QMS_System.Data;

var builder = WebApplication.CreateBuilder(args);

IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .AddEnvironmentVariables()
    .Build();

// Add services to the container.
builder.Services.AddDbContext<MyDBContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddMemoryCache();
builder.Services.AddProblemDetails();

// Handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();

// Auto Mapper
builder.Services.AddAutoMapper(cfg => { }, typeof(Program).Assembly); 

// Services
builder.Services.AddScoped<CallSoundSvc>();
builder.Services.AddScoped<IRoleSvc, RoleSvc>();
builder.Services.AddScoped<IAccountSvc, AccountSvc>();
builder.Services.AddScoped<IMailSvc, MailSvc>();

builder.Services.AddAuthorization(options =>
{
    // Mỗi quyền trong Permissions là một policy, tên policy chính là mã quyền ("2.1", "2.4"...)
    foreach (var permission in Permissions.All)
    {
        options.AddPolicy(
            permission.Code,
            p => p.AddRequirements(new PermissionRequirement(permission.Code)));
    }
});

// Helper
builder.Services.AddSingleton<SendMailHepler>();
// Get Configuration Variable
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(e => e.Value!.Errors.Count > 0)
            .ToDictionary(
                e => JsonNamingPolicy.CamelCase.ConvertName(e.Key),
                e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());

        var response = new ApiResponse<Dictionary<string, string[]>>
        {
            Status = StatusCodes.Status400BadRequest,
            Message = "Dữ liệu không hợp lệ",
            Data = errors
        };

        return new BadRequestObjectResult(response);
    };
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<MyDBContext>();

    await DbSeeder.SeedGlobalUnitAsync(context);
    await DbSeeder.SeedAdminAsync(context);
}


app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.Run();
