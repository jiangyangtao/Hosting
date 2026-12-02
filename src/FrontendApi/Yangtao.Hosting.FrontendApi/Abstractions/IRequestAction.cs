namespace Yangtao.Hosting.FrontendApi.Abstractions
{
    /// <summary>
    /// 请求操作接口
    /// </summary>
    internal interface IRequestAction : IHttpAction
    {
        /// <summary>
        /// 请求数据类型
        /// </summary>
        Type? RequestDataType { get; }
    }
}
