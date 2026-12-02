using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    [AttributeUsage(AttributeTargets.Property)]
    public class ExistValidationAttribute : RequestActionAttributeBase
    {
        public ExistValidationAttribute(Type requestData, string? actionApi, HttpMethodType httpActionType = HttpMethodType.Get) : base(actionApi, httpActionType)
        {
            RequestDataType = requestData;
        }

        public ExistValidationAttribute(Type requestData, Type controllerType, string methodName) : base(controllerType, methodName)
        {
            RequestDataType = requestData;
        }

        public override HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Get;
    }
}
