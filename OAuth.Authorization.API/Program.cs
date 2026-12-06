using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "OAuth Authorization API",
        Version = "v1",
        Description = "OAuth 2.0 + JWT Authorization API"
    });

    options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,

        Flows = new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri(
                    $"https://{builder.Configuration["Auth0:Domain"]}/authorize"),

                TokenUrl = new Uri(
                    $"https://{builder.Configuration["Auth0:Domain"]}/oauth/token"),

                Scopes = new Dictionary<string, string>
            {
                { "openid", "OpenID authentication" },
                { "profile", "User profile" },
                { "email", "User email" },
                { "read:products", "Read products" },
                { "create:products", "Create products" },
                { "read:admin", "Admin access" },
                { "read:reports", "Read reports" }
            }
            }
        }
    });

    options.AddSecurityRequirement(document =>
               new OpenApiSecurityRequirement
               {
                    {
                        new OpenApiSecuritySchemeReference("oauth2", document),
                         [
                            "openid",
                            "profile",
                            "email",
                            "read:products",
                            "create:products",
                            "read:admin",
                            "read:reports"
                         ]
                    }
               });

});


// AUTHENTICATION
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.Authority = $"https://{builder.Configuration["Auth0:Domain"]}/";
    options.Audience = builder.Configuration["Auth0:Audience"];

    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        // Auth0 permissions claim
        RoleClaimType = "https://myenterpriseapi/roles"
    };
});

// AUTHORIZATION
builder.Services.AddAuthorization(options =>
{
    // Role based
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    // Permission based
    options.AddPolicy("ReadProducts", policy => policy.RequireClaim("permissions", "read:products"));
    options.AddPolicy("CreateProducts", policy => policy.RequireClaim("permissions", "create:products"));

    // Multiple conditions
    options.AddPolicy("AdminProductManagement", policy =>
    {
        policy.RequireRole("Admin")
        .RequireClaim("permissions", "create:products");
    });
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
        options.RoutePrefix = "swagger";

        options.OAuthClientId(
        builder.Configuration["Auth0:ClientId"]);

        options.OAuthAppName("OAuth Swagger Client");

        // Authorization Code + PKCE
        options.OAuthUsePkce();

        // Auth0 API Audience
        options.OAuthAdditionalQueryStringParams(
            new Dictionary<string, string>
            {
            {
                "audience",
                builder.Configuration["Auth0:Audience"]!
            }
            });

        options.OAuthScopeSeparator(" ");

        options.OAuthScopes(
             "openid",
             "profile",
             "email",
             "read:products",
             "create:products",
             "read:admin",
             "read:reports");
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
