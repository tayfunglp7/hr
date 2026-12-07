using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using HR.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(secenekler =>
{
    var politika = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    secenekler.Filters.Add(new AuthorizeFilter(politika));
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(secenekler =>
    {
        secenekler.LoginPath = "/Hesap/Giris";
        secenekler.ReturnUrlParameter = "donusUrl";
        secenekler.ExpireTimeSpan = TimeSpan.FromHours(8);
        secenekler.SlidingExpiration = true;
        secenekler.Cookie.HttpOnly = true;
        secenekler.Cookie.SameSite = SameSiteMode.Lax;
        secenekler.Cookie.Name = "HR.Oturum";
    });

builder.Services.AddScoped<KullaniciRepository>();
builder.Services.AddScoped<DepartmanRepository>();
builder.Services.AddScoped<PersonelRepository>();
builder.Services.AddScoped<IzinRepository>();
builder.Services.AddScoped<DashboardRepository>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute(
    "/Home/HttpHata",
    "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        if (context.File.PhysicalPath != null &&
            context.File.PhysicalPath.Contains(
                Path.Combine("uploads", "personel"),
                StringComparison.OrdinalIgnoreCase))
        {
            context.Context.Response.StatusCode = 404;
            context.Context.Response.ContentLength = 0;
        }
    }
});
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();