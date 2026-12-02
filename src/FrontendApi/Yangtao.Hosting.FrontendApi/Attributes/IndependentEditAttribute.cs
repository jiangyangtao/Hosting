using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    [AttributeUsage(AttributeTargets.Property)]
    public class IndependentEditAttribute : RequestActionAttributeBase, IRequestAction
    {
        public IndependentEditAttribute(Type requestData, string? actionApi, HttpMethodType httpActionType) : base(actionApi, httpActionType)
        {
            RequestDataType = requestData;
        }

        public IndependentEditAttribute(Type requestData, Type controllerType, string methodName) : base(controllerType, methodName)
        {
            RequestDataType = requestData;
        }

        public override HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Patch;
    }
}
