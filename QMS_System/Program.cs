using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi.Models;
using QMS_System.Workers;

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
builder.Services.AddScoped<IRoleSvc, RoleSvc>();
builder.Services.AddScoped<IAccountSvc, AccountSvc>();
builder.Services.AddScoped<IMailSvc, MailSvc>();
builder.Services.AddScoped<IAuthSvc, AuthSvc>();
builder.Services.AddScoped<IUnitSvc, UnitSvc>();
builder.Services.AddScoped<IServiceSvc, ServiceSvc>();
builder.Services.AddScoped<ICounterSvc, CounterSvc>();
builder.Services.AddScoped<IDeviceSvc, DeviceSvc>();
builder.Services.AddScoped<ITicketNumberingRuleSvc, TicketNumberingRuleSvc>();
builder.Services.AddScoped<ITicketSvc, TicketSvc>();
builder.Services.AddScoped<ICounterSessionSvc, CounterSessionSvc>();
builder.Services.AddHostedService<CounterReceivingResetWorker>();
builder.Services.AddScoped<ITicketTransferSvc, TicketTransferSvc>();
builder.Services.AddHostedService<TicketTransferWorker>();
builder.Services.AddScoped<IFeedbackTemplateSvc, FeedbackTemplateSvc>();
builder.Services.AddScoped<IFeedbackSettingSvc, FeedbackSettingSvc>();
builder.Services.AddScoped<ITicketFeedbackSvc, TicketFeedbackSvc>();
builder.Services.AddScoped<INewsSvc, NewsSvc>();
builder.Services.AddScoped<SendMailHepler>();
builder.Services.AddHostedService<NotificationDispatcher>();
builder.Services.AddScoped<ICustomerSvc, CustomerSvc>();

builder.Services.AddAuthorization(options =>
{
    // [Authorize] không ghi policy: chỉ cho nhân viên
    options.DefaultPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireClaim("userType", "account")
        .Build();

    // Mỗi quyền trong Permissions là một policy, tên policy chính là mã quyền ("2.1", "2.4"...)
    foreach (var permission in Permissions.All)
    {
        options.AddPolicy(
            permission.Code,
            p => p.RequireClaim("userType", "account")
                  .AddRequirements(new PermissionRequirement(permission.Code)));
    }

    // API dành cho khách hàng
    options.AddPolicy("Customer", p => p.RequireClaim("userType", "customer"));
});

// Helper
builder.Services.AddSingleton<SendMailHepler>();

// Authenticate
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.Zero
        };

        // Trả 401/403 cùng định dạng ApiResponse
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Error(401, "Chưa đăng nhập hoặc token không hợp lệ"));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Error(403, "Bạn không có quyền thực hiện thao tác này"));
            }
        };
    });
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
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "QMS System API",
        Version = "v1"
    });

    // Khai báo scheme Bearer
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập access token (không cần gõ 'Bearer ')"
    });

    // Áp dụng cho tất cả endpoint
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<MyDBContext>();

    await DbSeeder.SeedDefaultUnitAsync(context);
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

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
