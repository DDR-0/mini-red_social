using System.Net;
using DotNetEnv;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using mini_red_social1.Data;
using mini_red_social1.Models;
using mini_red_social1.Security;

var envFilePath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (!File.Exists(envFilePath) &&
    Directory.GetParent(Directory.GetCurrentDirectory()) is { } parentDirectory)
{
    envFilePath = Path.Combine(parentDirectory.FullName, ".env");
}

if (File.Exists(envFilePath))
{
    Env.Load(envFilePath);
}
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AuthorizeFilter(
        new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
    options.Filters.Add<ApiPermissionFilter>();
});
builder.Services.AddDbContext<SocialDBcontext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Connection string 'DefaultConnection' was not found.")));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".MiniRedSocial.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.ApiRead,
        policy => policy.RequireClaim(AuthorizationPolicies.PermissionClaim, AuthorizationPolicies.ApiRead));
    options.AddPolicy(AuthorizationPolicies.ApiWrite,
        policy => policy.RequireClaim(AuthorizationPolicies.PermissionClaim, AuthorizationPolicies.ApiWrite));
    options.AddPolicy(AuthorizationPolicies.ManageUsers,
        policy => policy.RequireClaim(AuthorizationPolicies.PermissionClaim, AuthorizationPolicies.ManageUsers));
    options.AddPolicy(AuthorizationPolicies.ManageGroups,
        policy => policy.RequireClaim(AuthorizationPolicies.PermissionClaim, AuthorizationPolicies.ManageGroups));
    options.AddPolicy(AuthorizationPolicies.AdminScreens,
        policy => policy.RequireClaim(AuthorizationPolicies.PermissionClaim, AuthorizationPolicies.AdminScreens));
});
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<ApiOperationDocumentationFilter>();
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Mini Red Social API",
        Version = "v1",
        Description = "API REST protegida mediante autenticación por cookies y permisos."
    });
    options.AddSecurityDefinition("CookieAuth", new OpenApiSecurityScheme
    {
        Name = ".MiniRedSocial.Auth",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Cookie,
        Description = "Inicia sesión en /Account/Login para establecer la cookie de autenticación."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "CookieAuth"
                }
            },
            Array.Empty<string>()
        }
    });
});

var keyPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keyPath))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keyPath))
        .SetApplicationName("mini-red-social");
}

var app = builder.Build();

await SeedBootstrapAdministratorAsync(app);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Las respuestas API conservan su formato/status y no se reescriben como vistas HTML.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/Error/{0}"));

// Interceptamos el host antes del enrutamiento para que un subdominio
// desconocido nunca llegue a una acción normal de la aplicación.
app.Use(async (context, next) =>
{
    var host = context.Request.Host.Host.TrimEnd('.');
    var labels = host.Split('.', StringSplitOptions.RemoveEmptyEntries);
    var isIpAddress = IPAddress.TryParse(host, out _);

    // "foo.localhost" se trata como un subdominio en desarrollo.
    var subdomain = host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
        ? host[..^".localhost".Length]
        : !isIpAddress && labels.Length >= 3
            ? string.Join('.', labels[..^2])
            : null;

    var allowedSubdomains = builder.Configuration
        .GetSection("Subdomains:Allowed")
        .Get<string[]>() ?? Array.Empty<string>();

    if (!string.IsNullOrWhiteSpace(subdomain) &&
        !allowedSubdomains.Contains(subdomain, StringComparer.OrdinalIgnoreCase))
    {
        // Marcamos la petición y la enviamos a Home/Error sin redirigir:
        // así conservamos el host original y evitamos un bucle infinito.
        context.Items["InvalidSubdomain"] = true;
        context.Request.Path = "/Home/Error";
    }

    await next();
});

app.UseRouting();

app.UseAuthentication();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Mini Red Social API v1");
    options.RoutePrefix = "swagger";
});
app.UseReDoc(options =>
{
    options.SpecUrl("/swagger/v1/swagger.json");
    options.RoutePrefix = "redoc";
});

app.UseAuthorization();

app.MapControllers();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

static async Task SeedBootstrapAdministratorAsync(WebApplication app)
{
    var email = app.Configuration["BootstrapAdmin:Email"]?.Trim();
    var password = app.Configuration["BootstrapAdmin:Password"];
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
    {
        return;
    }
    if (password.Length < 12)
    {
        throw new InvalidOperationException(
            "BootstrapAdmin:Password debe tener al menos 12 caracteres.");
    }

    await using var scope = app.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<SocialDBcontext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();

    var role = await context.Roles.SingleOrDefaultAsync(item => item.nombre == "Administrador");
    if (role == null)
    {
        role = new Roles
        {
            nombre = "Administrador",
            descripcion = "Grupo con acceso administrativo completo.",
            activo = true,
            api_read = true,
            api_write = true,
            users_manage = true,
            groups_manage = true,
            admin_screens = true,
            creado_en = DateTime.UtcNow
        };
        context.Roles.Add(role);
        await context.SaveChangesAsync();
    }

    var administrator = await context.Usuarios.SingleOrDefaultAsync(item => item.correo == email);
    if (administrator != null)
    {
        return;
    }

    administrator = new Usuario
    {
        rol_id = role.roles_id,
        nombre = "Administrador",
        correo = email,
        contrasena_hash = string.Empty,
        estado_usuario = Usuario.EstadoUsuario.Activo,
        visiblity = Usuario.visibilidad.privado,
        estado_cuenta = Usuario.EstadoCuenta.Activa,
        creado_en = DateTime.UtcNow
    };
    administrator.contrasena_hash = hasher.HashPassword(administrator, password);
    context.Usuarios.Add(administrator);
    await context.SaveChangesAsync();
}