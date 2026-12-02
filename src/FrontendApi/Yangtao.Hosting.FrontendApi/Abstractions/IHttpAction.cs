using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Abstractions
{
    /// <summary>
    /// Http 操作接口
    /// </summary>
    internal interface IHttpAction
    {
        string? ActionApi { get; }

        HttpMethodType HttpMethodType { get; }

        ApiVersion ApiVersion { get; }

        string? ServiceName { get; }
    }

}
