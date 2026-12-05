using System.Globalization;                       // NUEVO
using Microsoft.AspNetCore.Localization;          // NUEVO
using Microsoft.EntityFrameworkCore;
using SeguraLib.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<SeguraLibContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllersWithViews();

var app = builder.Build();

// NUEVO: los números se leen con punto decimal (-8.084769), sin importar la región de Windows
var cultura = new CultureInfo("en-US");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = new[] { cultura },
    SupportedUICultures = new[] { cultura }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }