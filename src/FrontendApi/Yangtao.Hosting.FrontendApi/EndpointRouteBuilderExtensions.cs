using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Yangtao.Hosting.Extensions;

namespace Yangtao.Hosting.FrontendApi
{
    public static class EndpointRouteBuilderExtensions
    {
        public static IEndpointRouteBuilder UseFrontendConfiguration(this IEndpointRouteBuilder routeBuilder, Action<FrontendApiConfigurationOptions> optionAction)
        {
            var options = new FrontendApiConfigurationOptions();
            optionAction(options);
            if (options.DefaultServiceName.IsNullOrEmpty()) throw new InvalidOperationException($"DefaultServiceName can not be null or empty.");

            return routeBuilder.UseFrontendConfiguration(options);
        }

        private static IEndpointRouteBuilder UseFrontendConfiguration(this IEndpointRouteBuilder endpointRouteBuilder, FrontendApiConfigurationOptions options)
        {
            var loggerFactory = endpointRouteBuilder.ServiceProvider.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger("FrontendApi");

            var componentBuilder = new FrontendComponentBuilder(options, logger);
            var routeHandlerBuilder = endpointRouteBuilder.MapGet(options.Endpoint, async (HttpResponse response, CancellationToken cancellationToken) =>
            {
                var jsonResult = componentBuilder.GetJsonResult();
                response.ContentType = options.ResponseContentType;
                await response.WriteAsync(jsonResult, cancellationToken);
                await response.CompleteAsync();
            });

            if (options.RequireAuthorization) routeHandlerBuilder.RequireAuthorization();

            // 只在 Development 环境生成 TypeScript 接口文件下载端点；
            // 其它环境不注册该最小 API，避免生产环境暴露接口描述。
            var environment = endpointRouteBuilder.ServiceProvider.GetService<IWebHostEnvironment>();

            // 启动期先扫描一次 Controller 路由，校验 regex 等非基础类型约束；
            // 该校验不依赖 Development 环境，发现非法约束会直接阻止应用启动。
            var actionApiGenerator = new ActionApiGenerator(options, logger);
            actionApiGenerator.Generate();

            if (environment?.IsDevelopment() == true && options.ActionApiEndpoint.NotNullAndEmpty())
            {
                var actionApiRoute = endpointRouteBuilder.MapGet(options.ActionApiEndpoint, async (HttpResponse response, CancellationToken cancellationToken) =>
                {
                    // 每次请求时实时生成，保证源码改动后无需重启即可拿到最新 .ts。
                    var content = actionApiGenerator.Generate().BuildTypeScript();
                    response.ContentType = "text/plain; charset=utf-8";
                    response.Headers["Content-Disposition"] = $"attachment; filename=\"{actionApiGenerator.FileName}\"";
                    await response.WriteAsync(content, cancellationToken);
                    await response.CompleteAsync();
                });

                if (options.ActionApiRequireAuthorization) actionApiRoute.RequireAuthorization();

                logger.LogInformation(
                    "Registered FrontendApi ActionApi, Endpoint:{Endpoint}, FileName:{FileName}.",
                    options.ActionApiEndpoint, actionApiGenerator.FileName);
            }

            logger.LogInformation("Registered FrontendApi, ServiceName:{ServiceName}.", options.DefaultServiceName);
            return endpointRouteBuilder;
        }
    }
}
