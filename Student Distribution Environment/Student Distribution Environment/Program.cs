using System.Globalization;
using System.Data.Common;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace Student_Distribution_Environment;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddControllersWithViews(options =>
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        builder.Services.AddRazorPages();

        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
            throw new InvalidOperationException("The DefaultConnection connection string is missing.");
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
        builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<ApplicationDbContext>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<ClassroomAccess>();
        builder.Services.AddScoped<ClassroomFeed>();
        builder.Services.AddScoped<MessageAccess>();
        builder.Services.AddScoped<ReminderService>();
        if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue("LocalDemo:AutomaticReminders", true)
            && IsDemoDatabase(connectionString))
        {
            builder.Services.AddHostedService<ReminderWorker>();
        }

        if (builder.Environment.IsDevelopment() && builder.Configuration["LocalDemo:KeyDirectory"] is { Length: > 0 } keyDirectory)
        {
            builder.Services.AddDataProtection().PersistKeysToFileSystem(Directory.CreateDirectory(keyDirectory));
        }

        var app = builder.Build();
        if (app.Configuration["sde-action"] is string action)
        {
            if (!app.Environment.IsDevelopment() || !IsDemoDatabase(connectionString))
                throw new InvalidOperationException("Demo commands require Development and the local rj.SDE_DataBase SQL Server database.");

            await using var scope = app.Services.CreateAsyncScope();
            switch (action)
            {
                case "migrate":
                    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
                    break;
                case "reminders":
                    var at = app.Configuration["sde-at"];
                    var instant = at is null ? (DateTimeOffset?)null :
                        DateTimeOffset.Parse(at, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
                    var count = await scope.ServiceProvider.GetRequiredService<ReminderService>().CheckAsync(instant);
                    Console.WriteLine($"{count} reminder(s) created.");
                    break;
                default:
                    throw new InvalidOperationException("Choose migrate or reminders.");
            }

            return;
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapStaticAssets();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
        app.MapRazorPages();

        // Keep links from the original Razor screens working.
        app.MapGet("/Home/Dashboard", () => Results.LocalRedirect("/"));
        app.MapGet("/Home/Signup", () => Results.LocalRedirect("/Identity/Account/Register"));
        app.MapGet("/Home/ForgotPassword", () => Results.LocalRedirect("/Identity/Account/ForgotPassword"));
        app.MapGet("/Tasks", () => Results.LocalRedirect("/#tasks"));
        app.MapGet("/Announcement", () => Results.LocalRedirect("/#announcements"));
        app.MapGet("/MyClasses", () => Results.LocalRedirect("/Classrooms"));
        app.MapGet("/MyClasses/Details/{id:int}", (int id) => Results.LocalRedirect($"/Classrooms/Details/{id}"));
        app.MapGet("/MyClasses/Members/{id:int}", (int id) => Results.LocalRedirect($"/Classrooms/Members/{id}"));
        app.MapGet("/MyClasses/Messages/{id:int}", (int id) => Results.LocalRedirect($"/Messages/Start/{id}"));
        await app.RunAsync();
    }

    private static bool IsDemoDatabase(string connectionString)
    {
        var target = new DbConnectionStringBuilder { ConnectionString = connectionString };
        var server = target.TryGetValue("Server", out var serverValue) ? serverValue?.ToString()
            : target.TryGetValue("Data Source", out var sourceValue) ? sourceValue?.ToString() : null;
        var database = target.TryGetValue("Database", out var databaseValue) ? databaseValue?.ToString()
            : target.TryGetValue("Initial Catalog", out var catalogValue) ? catalogValue?.ToString() : null;
        return string.Equals(server, "rj", StringComparison.OrdinalIgnoreCase)
            && string.Equals(database, "SDE_DataBase", StringComparison.OrdinalIgnoreCase);
    }
}
