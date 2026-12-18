using System.Globalization;
using Microsoft.Data.SqlClient;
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
        builder.Services.AddRazorPages(options =>
        {
            // Keep sign-in challenges for accounts already enrolled, but remove setup and management.
            options.Conventions.AddAreaFolderRouteModelConvention("Identity", "/Account/Manage", page =>
            {
                if (Path.GetFileName(page.ViewEnginePath) is "TwoFactorAuthentication" or "EnableAuthenticator"
                    or "Disable2fa" or "GenerateRecoveryCodes" or "ResetAuthenticator" or "ShowRecoveryCodes")
                    page.Selectors.Clear();
            });
        });
        builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcViewOptions>(options =>
            options.HtmlHelperOptions.CheckBoxHiddenInputRenderMode =
                Microsoft.AspNetCore.Mvc.Rendering.CheckBoxHiddenInputRenderMode.Inline);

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
        builder.Services.AddScoped<ScheduleService>();
        builder.Services.AddHostedService<ScheduleWorker>();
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
                throw new InvalidOperationException("Demo commands require Development and a local SQL Server database named SDE_DataBase or starting with SDE_Test_.");

            await using var scope = app.Services.CreateAsyncScope();
            switch (action)
            {
                case "migrate":
                    var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database;
                    var applied = await database.GetAppliedMigrationsAsync();
                    if (applied.Contains("20261218083032_InitialSqlServer"))
                    {
                        Console.Error.WriteLine("This database uses the earlier SQL Server migrations. " +
                            "Leave it intact and choose a fresh SDE_Test_ database as described in README.md.");
                        Environment.ExitCode = 1;
                        return;
                    }
                    await database.MigrateAsync();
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
        var target = new SqlConnectionStringBuilder(connectionString);
        var host = target.DataSource.Split('\\')[0];
        var local = host == "." || host == "127.0.0.1"
            || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals("(localdb)", StringComparison.OrdinalIgnoreCase)
            || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase);

        return local && (target.InitialCatalog.Equals("SDE_DataBase", StringComparison.OrdinalIgnoreCase)
            || target.InitialCatalog.StartsWith("SDE_Test_", StringComparison.OrdinalIgnoreCase));
    }
}
