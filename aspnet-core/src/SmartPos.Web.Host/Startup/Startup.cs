using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Castle.Facilities.Logging;
using Abp.AspNetCore;
using Abp.Castle.Logging.Log4Net;
using Abp.Extensions;
using SmartPos.Branches;
using SmartPos.Configuration;
using SmartPos.Identity;
using Abp.AspNetCore.SignalR.Hubs;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using SmartPos.Chat;

namespace SmartPos.Web.Host.Startup
{
    public class Startup
    {
        private const string _defaultCorsPolicyName = "localhost";

        private const string _apiVersion = "v1";

        private readonly IConfigurationRoot _appConfiguration;
        private readonly IWebHostEnvironment _hostingEnvironment;

        public Startup(IWebHostEnvironment env)
        {
            _hostingEnvironment = env;
            _appConfiguration = env.GetAppConfiguration();
        }

        public void ConfigureServices(IServiceCollection services)
        {
            //MVC
            // JWT Bearer Angular client — do not globally validate antiforgery.
            // Same-origin proxy can attach .AspNetCore.Antiforgery cookies (e.g. after Swagger),
            // which then rejects PUT/POST with an empty 400 when X-XSRF-TOKEN is missing.
            services.AddControllersWithViews();
            services.AddHttpClient();

            IdentityRegistrar.Register(services);
            AuthConfigurer.Configure(services, _appConfiguration);

            services.AddSignalR();

            // Configure CORS for angular2 UI
            services.AddCors(
                options => options.AddPolicy(
                    _defaultCorsPolicyName,
                    builder => builder
                        .SetIsOriginAllowed(origin =>
                        {
                            if (string.IsNullOrWhiteSpace(origin))
                            {
                                return false;
                            }

                            var configured = _appConfiguration["App:CorsOrigins"]
                                .Split(",", StringSplitOptions.RemoveEmptyEntries)
                                .Select(o => o.RemovePostFix("/").Trim())
                                .ToArray();

                            if (configured.Any(o =>
                                    string.Equals(o, origin, StringComparison.OrdinalIgnoreCase)))
                            {
                                return true;
                            }

                            // Allow free static hosts + local tunnel demos + registered client domains
                            try
                            {
                                var host = new Uri(origin).Host;
                                if (StorefrontDomainRegistry.ContainsHost(host))
                                {
                                    return true;
                                }

                                // Allow local Flutter/web debug hosts (any port)
                                if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                                    || host.Equals("127.0.0.1")
                                    || host.Equals("[::1]"))
                                {
                                    return true;
                                }

                                return host.EndsWith(".ngrok-free.dev", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".ngrok-free.app", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".ngrok.io", StringComparison.OrdinalIgnoreCase)
                                       || host.Equals("ngrok.io", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".netlify.app", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".pages.dev", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".vercel.app", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".web.app", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".firebaseapp.com", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".runasp.net", StringComparison.OrdinalIgnoreCase)
                                       || host.EndsWith(".siteasp.net", StringComparison.OrdinalIgnoreCase);
                            }
                            catch
                            {
                                return false;
                            }
                        })
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials()
                )
            );

            // Swagger - Enable this line and the related lines in Configure method to enable swagger UI
            ConfigureSwagger(services);

            // Configure Abp and Dependency Injection
            services.AddAbpWithoutCreatingServiceProvider<SmartPosWebHostModule>(
                // Configure Log4Net logging
                options => options.IocManager.IocContainer.AddFacility<LoggingFacility>(
                    f => f.UseAbpLog4Net().WithConfig(_hostingEnvironment.IsDevelopment()
                        ? "log4net.config"
                        : "log4net.Production.config"
                    )
                )
            );
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILoggerFactory loggerFactory)
        {
            app.UseAbp(options => { options.UseAbpRequestLocalization = false; }); // Initializes ABP framework.

            app.UseCors(_defaultCorsPolicyName); // Enable CORS!

            var staticFileOptions = new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    var headers = ctx.Context.Response.GetTypedHeaders();
                    var path = ctx.Context.Request.Path.Value ?? string.Empty;
                    // Hashed Angular bundles (main.abc123.js) can be cached long-term.
                    if (path.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
                        || path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
                        || path.EndsWith(".woff2", StringComparison.OrdinalIgnoreCase)
                        || path.EndsWith(".woff", StringComparison.OrdinalIgnoreCase))
                    {
                        headers.CacheControl = new CacheControlHeaderValue
                        {
                            Public = true,
                            MaxAge = TimeSpan.FromDays(30)
                        };
                    }
                    else if (path.StartsWith("/assets/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/ProductImages/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/BranchImages/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/CompanyImages/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/CategoryImages/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/DeveloperImages/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/CustomerImages/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/OnlineOrderHeroImages/", StringComparison.OrdinalIgnoreCase)
                             || path.StartsWith("/UserImages/", StringComparison.OrdinalIgnoreCase))
                    {
                        headers.CacheControl = new CacheControlHeaderValue
                        {
                            Public = true,
                            MaxAge = TimeSpan.FromDays(7)
                        };
                    }
                    else if (path.Equals("/index.html", StringComparison.OrdinalIgnoreCase) || path == "/" || path.Length == 0)
                    {
                        headers.CacheControl = new CacheControlHeaderValue
                        {
                            NoCache = true,
                            NoStore = true,
                            MustRevalidate = true
                        };
                    }
                }
            };

            app.UseDefaultFiles();
            app.UseStaticFiles(staticFileOptions);

            // Angular PathLocationStrategy deep links → index.html, without stealing API/ABP JSON routes.
            app.Use(async (context, next) =>
            {
                if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                {
                    var path = context.Request.Path.Value ?? string.Empty;
                    if (IsAngularSpaPath(path))
                    {
                        context.Request.Path = "/index.html";
                    }
                }

                await next();
            });
            // Serve rewritten /index.html after SPA path rewrite.
            app.UseDefaultFiles();
            app.UseStaticFiles(staticFileOptions);

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseAbpRequestLocalization();

            // Enable middleware to serve generated Swagger as a JSON endpoint
            app.UseSwagger(c => { c.RouteTemplate = "swagger/{documentName}/swagger.json"; });

            // Enable middleware to serve swagger-ui assets (HTML, JS, CSS etc.)
            app.UseSwaggerUI(options =>
            {
                // specifying the Swagger JSON endpoint.
                options.SwaggerEndpoint($"/swagger/{_apiVersion}/swagger.json", $"SmartPos API {_apiVersion}");
                options.IndexStream = () => Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("SmartPos.Web.Host.wwwroot.swagger.ui.index.html");
                options.DisplayRequestDuration(); // Controls the display of the request duration (in milliseconds) for "Try it out" requests.
            }); // URL: /swagger

            app.UseEndpoints(endpoints =>
            {
                // Cheap warm-up / uptime ping (no DB). Used by IIS applicationInitialization when available.
                endpoints.MapGet("/health", async context =>
                {
                    context.Response.ContentType = "text/plain";
                    await context.Response.WriteAsync("ok");
                });
                endpoints.MapHub<AbpCommonHub>("/signalr");
                endpoints.MapHub<OrderChatHub>("/signalr-order-chat");
                endpoints.MapControllers(); // attribute routes (robots.txt / sitemap.xml)
                endpoints.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
                endpoints.MapControllerRoute("defaultWithArea", "{area}/{controller=Home}/{action=Index}/{id?}");
            });
        }

        /// <summary>
        /// Angular client routes that must be rewritten to wwwroot/index.html.
        /// </summary>
        private static bool IsAngularSpaPath(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "/")
            {
                return false;
            }

            if (Path.HasExtension(path))
            {
                return false;
            }

            if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/signalr", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/Abp", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/Home", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/AntiForgery", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/health", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/robots.txt", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/sitemap.xml", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        private void ConfigureSwagger(IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc(_apiVersion, new OpenApiInfo
                {
                    Version = _apiVersion,
                    Title = "SmartPos API",
                    Description = "SmartPos",
                    // uncomment if needed TermsOfService = new Uri("https://example.com/terms"),
                    Contact = new OpenApiContact
                    {
                        Name = "SmartPos",
                        Email = string.Empty,
                        Url = new Uri("https://twitter.com/aspboilerplate"),
                    },
                    License = new OpenApiLicense
                    {
                        Name = "MIT License",
                        Url = new Uri("https://github.com/aspnetboilerplate/aspnetboilerplate/blob/dev/LICENSE"),
                    }
                });
                options.DocInclusionPredicate((docName, description) => true);

                // Define the BearerAuth scheme that's in use
                options.AddSecurityDefinition("bearerAuth", new OpenApiSecurityScheme()
                {
                    Description =
                        "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey
                });

                //add summaries to swagger
                bool canShowSummaries = _appConfiguration.GetValue<bool>("Swagger:ShowSummaries");
                if (canShowSummaries)
                {
                    var hostXmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                    var hostXmlPath = Path.Combine(AppContext.BaseDirectory, hostXmlFile);
                    options.IncludeXmlComments(hostXmlPath);

                    var applicationXml = $"SmartPos.Application.xml";
                    var applicationXmlPath = Path.Combine(AppContext.BaseDirectory, applicationXml);
                    options.IncludeXmlComments(applicationXmlPath);

                    var webCoreXmlFile = $"SmartPos.Web.Core.xml";
                    var webCoreXmlPath = Path.Combine(AppContext.BaseDirectory, webCoreXmlFile);
                    options.IncludeXmlComments(webCoreXmlPath);
                }
            });
        }
    }
}
