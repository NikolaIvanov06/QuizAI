using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuizAIDataAccess;
using QuizAIServices;
using System;

var builder = WebApplication.CreateBuilder(args);

// Connection string for SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=.\\SQLEXPRESS;Database=QuizAIDb;Trusted_Connection=True;";


builder.Services.AddHttpClient<GeminiService>();



builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<AppDbContext>();


builder.Services.AddRazorPages();
builder.Services.AddHttpClient<GeminiService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();



app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // <- This exposes /Identity/Account/Login, /Register, etc.
app.Run();
