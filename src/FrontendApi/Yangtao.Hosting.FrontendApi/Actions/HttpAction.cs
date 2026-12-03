using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Attributes;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Actions
{
    /// <summary>
    /// Http 操作
    /// </summary>
    internal class HttpAction : IHttpAction
    {
        public HttpAction() { }

        public HttpAction(RequestActionAttributeBase httpAction)
        {
            HttpMethodType = httpAction.HttpMethodType;
            ActionApi = httpAction.ActionApi;
            ApiVersion = httpAction.ApiVersion;
            ServiceName = StaticDocument.DocumentHandler?.GetServiceName(httpAction.ServiceName) ?? httpAction.ServiceName;
            HttpMethodDefault = httpAction.HttpMethodDefault;
        }

        public HttpAction(string? actionApi, HttpMethodType httpMethodType, ApiVersion version = ApiVersion.v1, string serviceName = "")
        {
            HttpMethodType = httpMethodType;
            ActionApi = actionApi;
            ApiVersion = version;
            ServiceName = StaticDocument.DocumentHandler?.GetServiceName(serviceName) ?? serviceName;
        }

        public string? ActionApi { set; get; }

        [JsonConverter(typeof(StringEnumConverter))]
        public virtual HttpMethodType HttpMethodType { protected set; get; } = HttpMethodType.Get;

        [JsonConverter(typeof(StringEnumConverter))]
        public ApiVersion ApiVersion { set; get; } = ApiVersion.v1;

        public string? ServiceName { set; get; }

        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public bool HttpMethodDefault { set; get; } = false;
    }
}
