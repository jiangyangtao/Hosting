using Newtonsoft.Json;
using System.Data;
using System.Reflection;
using System.Text;
using Yangtao.Hosting.Extensions;
using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Attributes;
using Yangtao.Hosting.FrontendApi.Enums;
using Yangtao.Hosting.FrontendApi.Fields;

namespace Yangtao.Hosting.FrontendApi.Actions
{
    internal class RequestAction : HttpAction, IRequestAction
    {
        public RequestAction()
        {
        }

        public RequestAction(Type controllerType, MethodInfo actionInfo, Type? requestDataType = null)
        {
            controllerType.ValidateControllerType();

            ControllerType = controllerType;
            ActionName = actionInfo.Name;
            RequestDataType = requestDataType;

            var httpAction = actionInfo.BuildHttpAction(controllerType, out bool httpMethodDefault);
            HttpMethodDefault = httpMethodDefault;

            ActionApi = httpAction.ActionApi;
            ApiVersion = httpAction.ApiVersion;
            HttpMethodType = httpAction.HttpMethodType;
            ServiceName = StaticDocument.DocumentHandler.GetServiceName();

            PathParameterResolver.ValidateRouteConstraints(ActionApi, ActionFullName);
            BuildParamFields();
        }

        public RequestAction(RequestActionAttributeBase requestActionAttribute) : base(requestActionAttribute)
        {
            RequestDataType = requestActionAttribute.RequestDataType;
            ControllerType = requestActionAttribute.ControllerType;
            ActionName = requestActionAttribute.ActionName;

            PathParameterResolver.ValidateRouteConstraints(ActionApi, ActionFullName);
            BuildParamFields();
        }

        public RequestAction(string? actionApi, HttpMethodType httpMethodType, Type? requestDataType = null, ApiVersion version = ApiVersion.v1, string serviceName = "")
            : base(actionApi, httpMethodType, version, serviceName)
        {
            RequestDataType = requestDataType;

            PathParameterResolver.ValidateRouteConstraints(ActionApi, ActionFullName);
            BuildParamFields();
        }


        private void BuildParamFields()
        {
            if (RequestDataType == null) return;
            var requestParams = RequestDataType.BuildParamFields().ToArray() ?? ParamField.Empty;

            // 从 ActionApi 路由模板解析路径参数，并校验 RequestData 中是否存在对应属性。
            // 校验失败会抛出包含 action FullName 的异常，阻止应用启动。
            RequestParams = PathParameterResolver.Resolve(requestParams, this);
        }


        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public virtual Type? RequestDataType { set; get; }

        /// <summary>
        /// 控制器类型
        /// </summary>
        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public Type? ControllerType { set; get; }

        /// <summary>
        /// Action
        /// </summary>
        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public string? ActionName { set; get; }



        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public string? ActionKey
        {
            get
            {
                var actionApi = PathParameterResolver.BuildTypeScriptUrl(ActionApi);
                return $"{ActionName}=>{actionApi}=>{HttpMethodType}=>{HttpMethodDefault}";
            }
        }

        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public string ActionFullName
        {
            get
            {
                if (ControllerType == null) return string.Empty;
                if (ActionName.IsNullOrEmpty()) return string.Empty;

                return $"{ControllerType.FullName}.{ActionName}";
            }
        }

        public IEnumerable<ParamField> RequestParams { set; get; } = ParamField.Empty;

        private string BuildActionMethodName(bool hasSameActionName)
        {
            if (HttpMethodDefault == false)
            {
                if (hasSameActionName) return $"{HttpMethodType}{ActionName}: ";
                return $"{ActionName}: ";
            }

            return $"{HttpMethodType}: ";
        }

        public string BuildTypeScript(bool hasSameActionName)
        {
            var actionMethodName = BuildActionMethodName(hasSameActionName);
            var stringBuilder = new StringBuilder($"{actionMethodName}");
            var pathParameters = PathParameterResolver.GetPathParameterNames(ActionApi);
            if (pathParameters.Count > 0)
            {
                stringBuilder.Append("( ");
                var parameters = pathParameters.Select(name => $"{name}: string");
                stringBuilder.Append(string.Join(", ", parameters));
                stringBuilder.Append("): HttpAction => {\r\n    return ");
                stringBuilder.Append(BuildTypeScriptProperty(true));
                stringBuilder.Append(';');
                stringBuilder.AppendLine();
                stringBuilder.Append("},");
                stringBuilder.AppendLine();
            }
            else
            {
                stringBuilder.Append(BuildTypeScriptProperty());
                stringBuilder.Append(" satisfies HttpAction,");
                stringBuilder.AppendLine();
            }

            return stringBuilder.ToString();
        }

        public string BuildTypeScriptProperty(bool hasPathParameter = false)
        {
            var stringBuilder = new StringBuilder("{ ");
            if (hasPathParameter == false) stringBuilder.Append($"ActionApi: '{ActionApi}', HttpMethodType: HttpMethodType.{HttpMethodType}, ApiVersion: ApiVersion.{ApiVersion}, ServiceName: '{ServiceName}'");
            if (hasPathParameter == true)
            {
                // 只保留参数名，去掉 :guid、:long、?、*、** 等路由修饰；
                // 支持所有 ASP.NET Core 路由约束，而不是只针对 :int 做替换。
                var actionApi = PathParameterResolver.BuildTypeScriptUrl(ActionApi);
                stringBuilder.Append($"ActionApi: `{actionApi}`, HttpMethodType: HttpMethodType.{HttpMethodType}, ApiVersion: ApiVersion.{ApiVersion}, ServiceName: '{ServiceName}'");
            }
            stringBuilder.Append(" }");

            return stringBuilder.ToString();
        }
    }
}
