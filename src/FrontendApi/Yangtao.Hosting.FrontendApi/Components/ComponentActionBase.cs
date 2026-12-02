using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Reflection;
using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Attributes;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Components
{
    internal abstract class ComponentActionBase : ComponentBase, IHttpAction
    {
        protected ComponentActionBase(Type type, IModuleType? module = null) : base(type, module)
        {
            var httpActionAttribute = type.GetCustomAttribute<HttpActionAttribute>(false) ?? throw new InvalidOperationException($"{type.FullName} must config HttpActionAttribute.");
            SetHttpAction(httpActionAttribute);
        }

        protected void SetHttpAction(IHttpAction httpAction)
        {
            ActionApi = httpAction.ActionApi;
            HttpMethodType = httpAction.HttpMethodType;
            ApiVersion = httpAction.ApiVersion;
            ServiceName = StaticDocument.DocumentHandler.GetServiceName(httpAction.ServiceName);
        }

        public string? ActionApi { set; get; }

        [JsonConverter(typeof(StringEnumConverter))]
        public virtual HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Post;

        [JsonConverter(typeof(StringEnumConverter))]
        public ApiVersion ApiVersion { set; get; } = ApiVersion.v1;

        public string? ServiceName { set; get; }
    }
}
