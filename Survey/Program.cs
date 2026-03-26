using Common;
using Common.Data;
using Common.Services;
using Common.Web;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Survey.Services;

string logPath = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build()["Logging:LogFilePath"]
    ?? "C:\\Logs\\Survey\\";

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override(
        "Microsoft",
        Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override(
        "Microsoft.AspNetCore",
        Serilog.Events.LogEventLevel.Warning)

    // ── File 1: INFO only ──────────────────────────
    .WriteTo.Logger(lc => lc
        .Filter.ByIncludingOnly(e =>
            e.Level ==
            Serilog.Events.LogEventLevel.Information)
        .WriteTo.File(
            path: Path.Combine(
                logPath, "SURVEY_INFO_LOG_.txt"),
            rollingInterval: RollingInterval.Day,
            outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss} " +
                "[{Level:u3}] {Message:lj}" +
                "{NewLine}"))

    // ── File 2: WARNING only ───────────────────────
    .WriteTo.Logger(lc => lc
        .Filter.ByIncludingOnly(e =>
            e.Level ==
            Serilog.Events.LogEventLevel.Warning)
        .WriteTo.File(
            path: Path.Combine(
                logPath, "SURVEY_WARNING_LOG_.txt"),
            rollingInterval: RollingInterval.Day,
            outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss} " +
                "[{Level:u3}] {Message:lj}" +
                "{NewLine}"))

    // ── File 3: ERROR + FATAL ──────────────────────
    .WriteTo.Logger(lc => lc
        .Filter.ByIncludingOnly(e =>
            e.Level >=
            Serilog.Events.LogEventLevel.Error)
        .WriteTo.File(
            path: Path.Combine(
                logPath, "SURVEY_ERROR_LOG_.txt"),
            rollingInterval: RollingInterval.Day,
            outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss} " +
                "[{Level:u3}]{NewLine}" +
                "{Message:lj}" +
                "{NewLine}"))

    // ── Console ────────────────────────────────────
    .WriteTo.Console(
        outputTemplate:
            "{Timestamp:HH:mm:ss} [{Level:u3}] " +
            "{Message:lj}{NewLine}{Exception}")
    .CreateLogger();

// ── Dedicated SQL logger ───────────────────────────
AppLoggers.Sql = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.File(
        path: Path.Combine(
            logPath, "SURVEY_SQL_LOG_.txt"),
        rollingInterval: RollingInterval.Day,
        outputTemplate:
            "{Message:lj}{NewLine}")
    .CreateLogger();

// ── Catch ALL unhandled exceptions ────────────────
AppDomain.CurrentDomain.UnhandledException +=
    (sender, eventArgs) =>
    {
        var ex = eventArgs.ExceptionObject as Exception;
        Log.Fatal(ex,
            "[Survey] UNHANDLED EXCEPTION " +
            "— IsTerminating: {IsTerminating}",
            eventArgs.IsTerminating);
        Log.CloseAndFlush();
    };

// ── Catch unobserved Task exceptions ──────────────
TaskScheduler.UnobservedTaskException +=
    (sender, eventArgs) =>
    {
        Log.Error(eventArgs.Exception,
            "[Survey] UNOBSERVED TASK EXCEPTION");
        eventArgs.SetObserved();
    };

try
{
    Log.Information(
        "Survey application starting up");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddControllersWithViews()
        .AddSessionStateTempDataProvider();
    builder.Services.AddMemoryCache();

    builder.Services.AddSession(options =>
    {
        options.IdleTimeout =
            TimeSpan.FromMinutes(30);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
    });

    string connStr = builder.Configuration
        .GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Connection string not found.");

    builder.Services.AddDbContextPool<SurveyDbContext>(options =>
        options.UseNpgsql(connStr, npgsql =>
            npgsql.EnableRetryOnFailure(5)));
    builder.Services.AddHostedService<DatabaseObjectsInitializer>();

    // ── Bounded public use-cases (controller dependencies) ──
    builder.Services.AddScoped<ISurveyReadUseCase, SurveyReadUseCase>();
    builder.Services.AddScoped<ISurveySubmitUseCase, SurveySubmitUseCase>();

    builder.Services.AddScoped<ISurveyInputValidator,
        SurveyInputValidator>();

    builder.Services.AddScoped<ILocalizationService, LocalizationService>();

    var app = builder.Build();

    // ── Global middleware exception handler ────────
    app.Use(async (context, next) =>
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            Log.Error(ex,
                "[Survey] UNHANDLED MIDDLEWARE " +
                "EXCEPTION — Method: {Method} " +
                "Path: {Path} IP: {IP}",
                context.Request.Method,
                context.Request.Path,
                context.Connection
                    .RemoteIpAddress?.ToString() ?? "");
            throw;
        }
    });

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exHandler = context
                    .Features
                    .Get<Microsoft.AspNetCore
                        .Diagnostics
                        .IExceptionHandlerFeature>();

                if (exHandler?.Error != null)
                {
                    Log.Error(exHandler.Error,
                        "[Survey] EXCEPTION HANDLER " +
                        "CAUGHT — Path: {Path} IP: {IP}",
                        context.Request.Path,
                        context.Connection
                            .RemoteIpAddress?
                            .ToString() ?? "");
                }

                context.Response
                    .Redirect("/Error/Index");
            });
        });

        app.UseHsts();
    }
    else
    {
        app.UseDeveloperExceptionPage();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseMiddleware<RequestAppContextMiddleware>();
    app.UseSession();
    app.UseAuthorization();
    app.UseSerilogRequestLogging();

    app.MapControllerRoute(
        name: "survey",
        pattern: "Survey/{action}/{shopId}/{surveyId?}",
        defaults: new { controller = "Survey" });

    app.MapControllerRoute(
        name: "default",
        pattern:
            "{controller=Home}/{action=Index}/{id?}");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex,
        "[Survey] Application failed to start");
}
finally
{
    Log.CloseAndFlush();
    (AppLoggers.Sql as IDisposable)?.Dispose();
}