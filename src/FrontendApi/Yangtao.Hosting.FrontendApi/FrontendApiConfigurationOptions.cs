using System.Net.Mime;

namespace Yangtao.Hosting.FrontendApi
{
    public class FrontendApiConfigurationOptions
    {
        /// <summary>
        /// Get Frontend Configuration the endpoint,Default "/Frontend/Configuration"
        /// </summary>
        public string Endpoint { set; get; } = "/Frontend/Configuration";

        public bool RequireAuthorization { set; get; } = true;

        public string DefaultServiceName { set; get; } = string.Empty;

        /// <summary>
        /// Enum Result the ContentType,Default application/json
        /// </summary>
        public string ResponseContentType { set; get; } = $"{MediaTypeNames.Application.Json};charset=utf-8";

        /// <summary>
        /// TypeScript action API download endpoint. Default: api/v1/Frontend/actionapi
        /// <para>仅在 Development 环境注册该最小 API。</para>
        /// </summary>
        public string ActionApiEndpoint { set; get; } = "api/v1/Frontend/actionapi";

        /// <summary>
        /// Whether the TypeScript action API endpoint requires authorization. Default: false
        /// </summary>
        public bool ActionApiRequireAuthorization { set; get; } = false;
    }
}
