using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Concrete;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.DataAccess.Concrete;
using Mps2024.Project.DataAccess.Concrete.EntityFramework;
using Mps2024.Project.Entities.Entities.Concrete;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

builder.Services.AddDbContext<DemoContext>();

builder.Services.AddIdentity<AppUser, AppRole>().AddEntityFrameworkStores<DemoContext>();

builder.Services.AddScoped<IContactFormService, ContactFormManager>();
builder.Services.AddScoped<IContactFormDal, EfContactFormDal>();
builder.Services.AddSession(option =>
{
    //Süre 10 dk olarak belirlendi
    option.IdleTimeout = TimeSpan.FromMinutes(10);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    var cookieBuilder = new CookieBuilder();
    cookieBuilder.Name = "MPSPanelCookie";
    options.LoginPath = new PathString("/Admin/Login/SignIn");
    options.LogoutPath = new PathString("/Admin/Default/Logout");
    options.AccessDeniedPath = new PathString("/Admin/Default/AccessDenied");
    options.Cookie = cookieBuilder;
    options.ExpireTimeSpan = TimeSpan.FromDays(60);
    options.SlidingExpiration = true;
    //options.Cookie.HttpOnly = true;

    //ReturnUrlParameter requires 
    //using Microsoft.AspNetCore.Authentication.Cookies;
    //options.ReturnUrlParameter = CookieAuthenticationDefaults.ReturnUrlParameter;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Default}/{action=Index}/{id?}"
    );
});

app.Run();
