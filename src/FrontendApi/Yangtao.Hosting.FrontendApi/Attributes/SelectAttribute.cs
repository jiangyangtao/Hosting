using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class SelectAttribute : HttpActionAttributeBase
    {
        public SelectAttribute() { }

        public SelectAttribute(string serviceName, string apiSource, HttpMethodType actionType = HttpMethodType.Get) : base(apiSource, actionType)
        {
            SourceType = SelectSourceType.API;
            ServiceName = serviceName;
        }

        public SelectAttribute(Type controllerType, string methodName) : base(controllerType, methodName)
        {
            SourceType = SelectSourceType.API;
        }

        public SelectAttribute(Type enumSource)
        {
            Source = enumSource;
            SourceType = SelectSourceType.Enum;
        }

        public SelectMode SelectMode { set; get; } = SelectMode.Tags;

        public SelectSourceType SourceType { set; get; } = SelectSourceType.Enum;

        public override HttpMethodType HttpMethodType { set; get; } = HttpMethodType.Get;

        public bool Bordered { set; get; } = true;

        public bool AllowClear { set; get; } = true;

        public bool ShowSearch { set; get; } = true;

        public Type? Source { get; }

        public string TrueText { set; get; } = "是";

        public string FalseText { set; get; } = "否";

        /// <summary>
        /// 多选合并
        /// </summary>
        public bool MultipleMerge { set; get; } = false;
    }
}
