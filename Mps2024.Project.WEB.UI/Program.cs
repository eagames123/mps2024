using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Concrete;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.DataAccess.Concrete.EntityFramework;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

builder.Services.AddScoped<IContactFormService, ContactFormManager>();
builder.Services.AddScoped<IContactFormDal, EfContactFormDal>();
builder.Services.AddSession(option =>
{
    //Süre 10 dk olarak belirlendi
    option.IdleTimeout = TimeSpan.FromMinutes(10);
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
