using Yangtao.Hosting.Extensions;
using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    /// <summary>
    /// http 操作特性基类
    /// </summary>
    public abstract class HttpActionAttributeBase : Attribute, IHttpAction
    {
        protected HttpActionAttributeBase()
        {
        }

        protected HttpActionAttributeBase(Type controllerType, string actionName)
        {
            controllerType.ValidateControllerType();

            ControllerType = controllerType;
            ActionName = actionName;

            var actionInfo = controllerType.GetMethod(actionName) ?? throw new ArgumentException($"{actionName} does not exist in the {controllerType.FullName}");
            var httpAction = actionInfo.BuildHttpAction(controllerType, out bool httpMethodDefault);
            HttpMethodDefault = httpMethodDefault;

            ActionApi = httpAction.ActionApi;
            ApiVersion = httpAction.ApiVersion;
            HttpMethodType = httpAction.HttpMethodType;

            PathParameterResolver.ValidateRouteConstraints(
                ActionApi, $"{controllerType.FullName}.{actionName}");
        }

        protected HttpActionAttributeBase(string? actionApi, HttpMethodType httpActionType)
        {
            ActionApi = actionApi;
            HttpMethodType = httpActionType;

            PathParameterResolver.ValidateRouteConstraints(ActionApi, ActionApi);
        }

        public string? ActionApi { set; get; }

        public virtual HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Get;

        public ApiVersion ApiVersion { set; get; } = ApiVersion.v1;

        public string? ServiceName { set; get; }

        internal Type? ControllerType { set; get; }

        internal string? ActionName { set; get; }

        internal bool HttpMethodDefault { set; get; } = false;


        /// <summary>
        /// 是否可用
        /// <para>true 可用</para>
        /// <para>false 不可用</para>
        /// </summary>
        public bool IsValid => ActionApi.NotNullAndEmpty();
    }

    /// <summary>
    /// http 操作
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class HttpActionAttribute : HttpActionAttributeBase
    {
        public HttpActionAttribute(Type controllerType, string actionName) : base(controllerType, actionName)
        {

        }

        public HttpActionAttribute(string? actionApi, HttpMethodType httpMethodType) : base(actionApi, httpMethodType)
        {

        }
    }
}
