using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    /// <summary>
    /// 请求操作特性基类
    /// </summary>
    public abstract class RequestActionAttributeBase : HttpActionAttributeBase, IRequestAction
    {
        protected RequestActionAttributeBase(Type controllerType, string methodName) : base(controllerType, methodName)
        {

        }

        protected RequestActionAttributeBase(string? actionApi, HttpMethodType httpActionType) : base(actionApi, httpActionType)
        {

        }

        /// <summary>
        /// 请求数据类型
        /// </summary>
        public virtual Type? RequestDataType { set; get; }
    }
}
