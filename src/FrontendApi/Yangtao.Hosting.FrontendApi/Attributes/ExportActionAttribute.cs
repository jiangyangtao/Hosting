using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    /// <summary>
    /// 导出操作
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class ExportActionAttribute : RequestActionAttributeBase
    {

        public ExportActionAttribute(string? actionApi, Type? requestData, HttpMethodType httpMethodType = HttpMethodType.Get) : base(actionApi, httpMethodType)
        {
            RequestDataType = requestData;
        }

        public ExportActionAttribute(Type controllerType, string methodName, Type? requestData = null) : base(controllerType, methodName)
        {
            RequestDataType = requestData;
        }

        public override HttpMethodType HttpMethodType { get; set; } = HttpMethodType.Get;
    }
}
