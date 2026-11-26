using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    /// <summary>
    /// 批量删除
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class BatchDeleteActionAttribute : HttpActionAttributeBase, IAction
    {
        public BatchDeleteActionAttribute(Type? requestData, string? actionApi, HttpMethodType httpMethodType = HttpMethodType.Delete) : base(actionApi, httpMethodType)
        {
            RequestData = requestData;
        }

        public BatchDeleteActionAttribute(Type? requestData, Type controllerType, string methodName) : base(controllerType, methodName)
        {
            RequestData = requestData;
        }

        public Type? RequestData { get; }

        public override HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Delete;
    }
}
