using Common;
using Common.Data;
using Common.Services;
using Common.Web;
using Microsoft.EntityFrameworkCore;
using Serilog;
using SurveyAdmin.Filters;
using SurveyAdmin.Services;

string logPath = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build()["Logging:LogFilePath"]
    ?? "C:\\Logs\\SurveyAdmin\\";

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
                logPath,
                "SURVEY_ADMIN_INFO_LOG_.txt"),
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
                logPath,
                "SURVEY_ADMIN_WARNING_LOG_.txt"),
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
                logPath,
                "SURVEY_ADMIN_ERROR_LOG_.txt"),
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
            logPath, "SURVEY_ADMIN_SQL_LOG_.txt"),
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
            "[SurveyAdmin] UNHANDLED EXCEPTION " +
            "— IsTerminating: {IsTerminating}",
            eventArgs.IsTerminating);
        Log.CloseAndFlush();
    };

// ── Catch unobserved Task exceptions ──────────────
TaskScheduler.UnobservedTaskException +=
    (sender, eventArgs) =>
    {
        Log.Error(eventArgs.Exception,
            "[SurveyAdmin] UNOBSERVED TASK EXCEPTION");
        eventArgs.SetObserved();
    };

try
{
    Log.Information(
        "SurveyAdmin application starting up");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddControllersWithViews()
        .AddSessionStateTempDataProvider();
    builder.Services.AddMemoryCache();

    builder.Services.AddSession(options =>
    {
        options.IdleTimeout =
            TimeSpan.FromMinutes(60);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Name =
            ".SurveyAdmin.Session";
    });

    string connStr = builder.Configuration
        .GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Connection string not found.");

    builder.Services.AddDbContextPool<SurveyDbContext>(options =>
        options.UseNpgsql(connStr, npgsql =>
            npgsql.EnableRetryOnFailure(5)));
    builder.Services.AddHostedService<DatabaseObjectsInitializer>();

    builder.Services.AddScoped<AuthFilter>();
    builder.Services.AddScoped<
        IQuestionValidationService,
        QuestionValidationService>();

    // ── Bounded admin use-cases (split by use-case) ──
    builder.Services.AddScoped<ISurveyAdminAuthUseCase, SurveyAdminAuthUseCase>();
    builder.Services.AddScoped<ISurveyAdminSurveyUseCase, SurveyAdminSurveyUseCase>();
    builder.Services.AddScoped<ISurveyAdminQuestionUseCase, SurveyAdminQuestionUseCase>();
    builder.Services.AddScoped<ISurveyAdminAnswerUseCase, SurveyAdminAnswerUseCase>();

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
                "[SurveyAdmin] UNHANDLED MIDDLEWARE " +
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
                        "[SurveyAdmin] EXCEPTION HANDLER " +
                        "CAUGHT — Path: {Path} IP: {IP}",
                        context.Request.Path,
                        context.Connection
                            .RemoteIpAddress?
                            .ToString() ?? "");
                }

                context.Response
                    .Redirect("/Auth/Login");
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
        name: "default",
        pattern:
            "{controller=Auth}/{action=Login}/{id?}");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex,
        "[SurveyAdmin] Application failed to start");
}
finally
{
    Log.CloseAndFlush();
    (AppLoggers.Sql as IDisposable)?.Dispose();
}