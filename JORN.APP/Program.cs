using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;
using JORN.APP.AccessData;
using JORN.APP.AccessData.models.models;
using JORN.APP.Exceptions;
using JORN.APP.services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Scalar.AspNetCore;
using Serilog;
using static JORN.APP.AccessData.models.validator.RequiredIfAttribute;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders().AddConsole();
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
builder.Services.AddDbContext<ApplicationDbContext>(option => option.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSQLConnection")));
builder.Services.AddHttpContextAccessor();

builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options => 
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 4;
    options.Password.RequiredUniqueChars = 1;
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = true; 
}) 
.AddRoles<IdentityRole<int>>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddRateLimiter(options => {

    options.AddPolicy("porIP", httpContext => RateLimitPartition.GetFixedWindowLimiter(
    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
    factory: _ => new FixedWindowRateLimiterOptions {
       PermitLimit = 200,
       Window = TimeSpan.FromMinutes(1),
       QueueLimit = 0,
       QueueProcessingOrder = QueueProcessingOrder.OldestFirst
    }));

    options.OnRejected = async (context, token) => {
    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
    var ip = context.HttpContext.Connection.RemoteIpAddress;
    var response = new {
       exito = false,
       codigo = 429,
       mensaje = $"Has superado el límite de peticiones. Límite excedido para la IP: {ip}. Por favor, espera 3 minutos.",
       datos = ""
    };
    await context.HttpContext.Response.WriteAsJsonAsync(response, token);
    };            
});

builder.Logging.ClearProviders().AddConsole();
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();



builder.Services.AddResilienceConfiguration();
builder.Host.UseSerilog((context, config) => config.ReadFrom.Configuration(context.Configuration));
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVite",
        policy =>
        {
            policy.WithOrigins("http://...")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); 
        });
});
builder.Services.AddCors(options => { options.AddDefaultPolicy(policy => { policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader(); });});


builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => {

    options.TokenValidationParameters = new TokenValidationParameters     {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateLifetime = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        ValidateIssuerSigningKey = true,
    };

    options.Events = new JwtBearerEvents {
        OnChallenge = context => {
                
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";
                
            var response = new { 
                codigo = 401,
                error = "No autorizado", 
                message = "Tu sesión ha expirado y el token es inválido o no haz ingresado la KEY correspondiente para continuar" 
            };

        return context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
            }
        };
});

builder.Services.Configure<ApiBehaviorOptions>(options => {
    options.SuppressModelStateInvalidFilter = true;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddAuthorization(options => {
    options.AddPolicy("FullAccess", policy => 
        policy.RequireAuthenticatedUser()
              .RequireAssertion(context => 
                  !context.User.HasClaim(c => c.Type == "Step" && c.Value == "PreAuth2FA")));

    options.AddPolicy("AdminFullAccess", policy => 
        policy.RequireRole("Admin")
              .RequireAuthenticatedUser()
              .RequireAssertion(context => 
                  !context.User.HasClaim(c => c.Type == "Step" && c.Value == "PreAuth2FA")));
});


builder.Services.AddOpenApi(options => {
    options.AddDocumentTransformer((document, context, cancellationToken) =>     {
        var bearerScheme = new OpenApiSecurityScheme         {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Introduce tu token JWT"
        };
        
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes.Add("Bearer", bearerScheme);
        
        return Task.CompletedTask;
    });
});

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
 options.SuppressModelStateInvalidFilter = true;
 
});




        
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options => {
        options.InvalidModelStateResponseFactory = context => {
            var errores = context.ModelState
                .Where(e => e.Value.Errors.Count > 0)
                .SelectMany(x => x.Value.Errors.Select(p => new {
                    campo = x.Key,
                    error = p.ErrorMessage 
                })).ToList();

                var respuesta = new {
                    id = 0,
                    estatus = false,
                    mensaje = "Error de formato o tipos de datos en el JSON",
                    datos = errores
                };

        return new BadRequestObjectResult(respuesta);
    };
});


builder.Services.AddScoped<IAuthService, AuthService>(); 

builder.Services.AddFluentValidationAutoValidation().AddFluentValidationClientsideAdapters().AddValidatorsFromAssemblyContaining<inicio_login>();
builder.Services.AddFluentValidationAutoValidation().AddFluentValidationClientsideAdapters().AddValidatorsFromAssemblyContaining<code_validation>();


var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();     
if (app.Environment.IsDevelopment())
{
    app.UseSerilogRequestLogging();
    app.MapOpenApi();
    app.MapOpenApi("/scalar/v1/openapi.json");
    app.MapScalarApiReference("/scalar" , options => { options.OpenApiRoutePattern = "/scalar/v1/openapi.json"; });
}



app.UseRateLimiter(); 
app.UseCors("AllowVite");
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles();
app.MapControllers();
app.UseSerilogRequestLogging();
app.Run();
