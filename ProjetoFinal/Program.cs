using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoFinal.Data;
using ProjetoFinal.Infra;
using ProjetoFinal.Services;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// BANCO DE DADOS (somente o Identity)
// ==========================================

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ==========================================
// IDENTITY
// ==========================================

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;
    // a API exige no mínimo 8 caracteres
    options.Password.RequiredLength = 8;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// Quando o Identity revalida o cookie, mantém o token da API e o cargo
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.OnRefreshingPrincipal = contexto =>
    {
        if (contexto.CurrentPrincipal != null &&
            contexto.NewPrincipal?.Identity is ClaimsIdentity destino)
        {
            var preservar = contexto.CurrentPrincipal.Claims.Where(c =>
                c.Type == ApiSessao.ClaimToken || c.Type == ClaimTypes.Role);

            foreach (var claim in preservar.ToList())
            {
                if (!destino.HasClaim(claim.Type, claim.Value))
                {
                    destino.AddClaim(new Claim(claim.Type, claim.Value));
                }
            }
        }

        return Task.CompletedTask;
    };
});

// ==========================================
// MVC E INTEGRAÇÃO COM A API
// ==========================================

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<SessaoExpiradaFilter>();
});

builder.Services.AddHttpContextAccessor();

var apiUrl = builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7140/api/";

builder.Services.AddHttpClient<ApiService>(client =>
{
    client.BaseAddress = new Uri(apiUrl);
    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddScoped<ApiSessao>();

var app = builder.Build();

// ==========================================
// PIPELINE
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// preços e datas no formato brasileiro
var cultura = new CultureInfo("pt-BR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = new List<CultureInfo> { cultura },
    SupportedUICultures = new List<CultureInfo> { cultura }
});

// As páginas padrão do Identity (trocar senha, e-mail etc.) mudariam só o MVC
// e deixariam a conta diferente da API. Ficam liberadas apenas as que são usadas.
var paginasIdentity = new[]
{
    "/Identity/Account/Login",
    "/Identity/Account/Register",
    "/Identity/Account/Logout",
    "/Identity/Account/AccessDenied"
};

app.Use(async (contexto, proximo) =>
{
    var caminho = contexto.Request.Path;

    if (caminho.StartsWithSegments("/Identity/Account") &&
        !paginasIdentity.Contains(caminho.Value!.TrimEnd('/'), StringComparer.OrdinalIgnoreCase))
    {
        contexto.Response.Redirect("/Conta");
        return;
    }

    await proximo();
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
