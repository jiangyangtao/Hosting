using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Reflection;
using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Actions;
using Yangtao.Hosting.FrontendApi.Attributes;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Fields
{
    internal class DataStatus : FieldBase, IDataStatus
    {
        public DataStatus(PropertyInfo property) : base(property)
        {
            var fieldType = property.GetFieldType();
            if (fieldType != FieldType.Enum && fieldType != FieldType.Boolean) throw new InvalidOperationException($"{property.Name} the DataStatus only supports Enum or Boolean.");

            FieldType = fieldType;
            RequestParams = Array.Empty<ParamField>();

            var dataStatusAttribute = property.GetCustomAttribute<DataStatusAttribute>() ??
                throw new InvalidOperationException($"{property.Name} not exist [DataStatusAttribute].");

            TrueText = dataStatusAttribute.TrueText;
            FalseText = dataStatusAttribute.FalseText;
            RequestDataType = dataStatusAttribute.RequestDataType;

            var enableHttpAction = new RequestAction(dataStatusAttribute.ControllerType, dataStatusAttribute.EnableAction, dataStatusAttribute.RequestDataType)
            {
                ApiVersion = dataStatusAttribute.EnableApiVersion,
                ServiceName = StaticDocument.DocumentHandler.GetServiceName(dataStatusAttribute.ServiceName)
            };

            var disableHttpAction = new RequestAction(dataStatusAttribute.ControllerType, dataStatusAttribute.DisableAction, dataStatusAttribute.RequestDataType)
            {
                ApiVersion = dataStatusAttribute.DisableApiVersion,
                ServiceName = StaticDocument.DocumentHandler.GetServiceName(dataStatusAttribute.ServiceName)
            };

            // DataStatus 只暴露一份 RequestParams，因此要求 Enable/Disable 使用相同的路径参数名和顺序。
            // 如果两个接口的路径参数不同，前端无法用同一份 PathOrder 同时构造两个 URL，必须在启动期阻止。
            ValidatePathParameters(property, enableHttpAction, disableHttpAction);

            EnableHttpAction = enableHttpAction;
            DisableHttpAction = disableHttpAction;
            RequestParams = enableHttpAction.RequestParams;
        }

        private static void ValidatePathParameters(PropertyInfo property, RequestAction enableAction, RequestAction disableAction)
        {
            var enablePaths = GetPathParameters(enableAction);
            var disablePaths = GetPathParameters(disableAction);

            if (enablePaths.SequenceEqual(disablePaths, StringComparer.OrdinalIgnoreCase)) return;

            throw new InvalidOperationException($"DataStatus property '{property.Name}' has different path parameters. Enable action '{enableAction.ActionFullName}' (API: '{enableAction.ActionApi}') uses [{string.Join(", ", enablePaths)}], Disable action '{disableAction.ActionFullName}' (API: '{disableAction.ActionApi}') uses [{string.Join(", ", disablePaths)}]. DataStatus requires both actions to use the same path parameter names and order.");
        }

        private static IEnumerable<string> GetPathParameters(RequestAction action)
        {
            return action.RequestParams
                .Where(a => a.IsPathParameter)
                .OrderBy(a => a.PathOrder)
                .Select(a => a.Name ?? string.Empty);
        }

        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public Type? RequestDataType { set; get; }

        public IEnumerable<ParamField> RequestParams { set; get; } = ParamField.Empty;

        public IHttpAction EnableHttpAction { set; get; }

        public IHttpAction DisableHttpAction { set; get; }

        [JsonConverter(typeof(StringEnumConverter))]
        public override FieldType FieldType { get; }

        public string TrueText { set; get; } = "启用";

        public string FalseText { set; get; } = "禁用";
    }
}
