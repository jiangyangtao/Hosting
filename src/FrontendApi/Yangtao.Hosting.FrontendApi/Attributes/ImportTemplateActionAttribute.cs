using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    /// <summary>
    /// 导入模板操作
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class ImportTemplateActionAttribute : RequestActionAttributeBase
    {
        public ImportTemplateActionAttribute(string? actionApi, Type? requestData, HttpMethodType httpActionType = HttpMethodType.Get) : base(actionApi, httpActionType)
        {
            RequestDataType = requestData;
        }

        public ImportTemplateActionAttribute(Type controllerType, string methodName, Type? requestData = null) : base(controllerType, methodName)
        {
            RequestDataType = requestData;
        }

        public override HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Get;
    }
}
