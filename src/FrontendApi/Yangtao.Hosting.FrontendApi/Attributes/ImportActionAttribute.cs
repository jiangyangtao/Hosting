using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    /// <summary>
    /// 导入操作
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class ImportActionAttribute : RequestActionAttributeBase
    {
        public ImportActionAttribute(string? actionApi, Type? requestData, HttpMethodType httpMethodType = HttpMethodType.Post) : base(actionApi, httpMethodType)
        {
            RequestDataType = requestData;
        }

        public ImportActionAttribute(Type controllerType, string methodName, Type? requestData = null) : base(controllerType, methodName)
        {
            RequestDataType = requestData;
        }

        public override HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Post;
    }
}
