using MeyAkademi.Application;
using MeyAkademi.Persistence;
using MeyAkademi.Persistence.Contexts;
using MeyAkademi.Persistence.Identity;
using MeyAkademi.Persistence.Seeds;
using MeyAkademi.WebUI.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Katman servis kayıtları (Clean Architecture Dependency Injection)
builder.Services.AddApplicationServices();
builder.Services.AddPersistenceServices(builder.Configuration);

// Yönetim paneli için kimlik doğrulama: Yönetici ve Öğretmen rolleri.
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/admin/giris";
    options.LogoutPath = "/admin/cikis";
    options.AccessDeniedPath = "/admin/yetkisiz";
    options.Cookie.Name = "MeyAkademi.Admin";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Geliştirme ortamında bekleyen migration'lar uygulama açılışında otomatik uygulanır.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();

    // Demo verisi: DemoData:Enabled açıksa ve hiç deneme yoksa bir kez üretilir.
    var demoOptions = builder.Configuration.GetSection(DemoDataOptions.SectionName).Get<DemoDataOptions>() ?? new DemoDataOptions();
    if (demoOptions.Enabled)
    {
        var logger = app.Logger;
        logger.LogInformation("Demo verisi kontrol ediliyor...");
        var summary = await new DemoDataSeeder(db, demoOptions).SeedAsync(DateOnly.FromDateTime(DateTime.Today));
        if (summary.Skipped)
            logger.LogInformation("Veritabanında deneme olduğu için demo verisi üretilmedi.");
        else
            logger.LogInformation("Demo verisi üretildi: {Students} öğrenci, {Exams} deneme, {Results} sonuç.", summary.Students, summary.Exams, summary.Results);
    }
}

// Rolleri ve (yapılandırılmışsa) ilk yönetici hesabını oluştur.
await IdentitySeeder.SeedAsync(app.Services, app.Configuration);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
