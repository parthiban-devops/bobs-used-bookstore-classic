
    using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using System.Data.Entity;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc.NewtonsoftJson;
using WebOptimizer;

namespace Bookstore
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add configuration sources
            builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

            // Store configuration in static ConfigurationManager
            ConfigurationManager.Configuration = builder.Configuration;

            // Configure connection string
            var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection");
            if (string.IsNullOrEmpty(connectionString))
            {
                // Use the connection string from Web.config as fallback
                connectionString = "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=BookStoreClassic;MultipleActiveResultSets=true;Integrated Security=SSPI;";

                // Add the connection string to the configuration
                builder.Services.Configure<ConnectionStrings>(options =>
                {
                    options.BookstoreDatabaseConnection = connectionString;
                });
            }

            // Add services to the container (formerly ConfigureServices)
            builder.Services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });

            // Configure client validation
            builder.Services.AddMvc()
                .AddMvcOptions(options =>
                {
                    // Add any global filters here
                    options.EnableEndpointRouting = false;
                });

            // Add bundling and minification services if needed
            builder.Services.AddWebOptimizer(pipeline =>
            {
                // Configure bundles here
            });

            // Add service configuration from appsettings
            builder.Services.Configure<ServiceSettings>(builder.Configuration.GetSection("Services"));

            // Add logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();
            builder.Logging.AddEventSourceLogger();

            // Configure NLog if needed
            // builder.Logging.AddNLog();

            var app = builder.Build();

            // Configure the HTTP request pipeline (formerly Configure method)
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            // Register global exception handler
            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
                    var exception = exceptionHandlerPathFeature?.Error;

                    logger.LogError(exception, "Unhandled exception");

                    await context.Response.WriteAsync("An unexpected error occurred.");
                });
            });

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            // Use WebOptimizer for bundling and minification
            app.UseWebOptimizer();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                // Register routes
                endpoints.MapControllerRoute(
                    name: "areas",
                    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });

            app.Run();
        }
    }

    public class ConfigurationManager
    {
        public static IConfiguration Configuration { get; set; }
    }

    public class ConnectionStrings
    {
        public string BookstoreDatabaseConnection { get; set; }
    }

    public class ServiceSettings
    {
        public string Authentication { get; set; } = "local";
        public string Database { get; set; } = "local";
        public string FileService { get; set; } = "local";
        public string ImageValidationService { get; set; } = "local";
        public string LoggingService { get; set; } = "local";
    }
}