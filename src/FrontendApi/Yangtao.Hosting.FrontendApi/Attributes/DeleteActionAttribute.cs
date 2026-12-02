using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class DeleteActionAttribute : RequestActionAttributeBase
    {
        public DeleteActionAttribute(Type? requestData, string? actionApi, HttpMethodType httpMethodType = HttpMethodType.Delete) : base(actionApi, httpMethodType)
        {
            RequestDataType = requestData;
        }

        public DeleteActionAttribute(Type? requestData, Type controllerType, string methodName) : base(controllerType, methodName)
        {
            RequestDataType = requestData;
        }

        public override HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Delete;
    }
}
