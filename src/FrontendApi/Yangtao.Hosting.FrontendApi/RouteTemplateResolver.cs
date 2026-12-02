using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using System.Reflection;
using System.Text.RegularExpressions;
using Yangtao.Hosting.Extensions;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi
{
    /// <summary>
    /// 路由解析器
    /// </summary>
    internal static class RouteTemplateResolver
    {
        /// <summary>
        /// 路由版本占位符：{v:ApiVersion}、{version:apiVersion}。
        /// </summary>
        private static readonly Regex VersionPlaceholderRegex = new(
            @"v?\{(?<name>v|version):(?<constraint>apiVersion)\}",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// 路由中字面量版本：/v2/、/v1。
        /// </summary>
        private static readonly Regex VersionLiteralRegex = new(
            @"(?:^|/)v(?<version>[1-9])(?=/|$)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ControllerTokenRegex = new(
            @"\[controller\]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ActionTokenRegex = new(
            @"\[action\]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DuplicateSlashRegex = new(
            @"/{2,}",
            RegexOptions.Compiled);

        public static ApiVersion[] ApiVersions = Enum.GetValues<ApiVersion>();

        /// <summary>
        /// 推导 ActionApi 和 ApiVersion。
        /// </summary>
        /// <param name="controllerType">实际被请求的 Controller 类型（可能是方法声明类型的派生类）。</param>
        /// <param name="method">Controller 的 action 方法。</param>
        /// <param name="isDefaultRoute">是否为 HttpGetDefaultAttribute 等默认路由特性。</param>
        public static (string ActionApi, ApiVersion? ApiVersion) Resolve(Type controllerType, MethodInfo method, bool isDefaultRoute)
        {
            var controllerName = controllerType.Name.RemoveLastControllerName();
            if (controllerName.IsNullOrEmpty()) controllerName = controllerType.Name;

            // 默认路由特性（HttpGetDefaultAttribute 等）直接沿用原有 Controller 推导，
            // 不读取它们的模板，避免破坏原语义。
            if (isDefaultRoute) return (controllerName, null);

            var controllerTemplate = GetControllerRouteTemplate(controllerType);
            var methodTemplate = GetMethodRouteTemplate(method);

            string route;
            if (methodTemplate.NotNullAndEmpty())
            {
                if (IsAbsoluteTemplate(methodTemplate!))
                {
                    // 方法模板以 / 或 ~/ 开头：绝对路由，忽略 Controller 路由。
                    route = TrimTemplate(methodTemplate!);
                }
                else if (controllerTemplate.NotNullAndEmpty())
                {
                    // 方法模板是相对路径：拼接 Controller 路由。
                    route = Combine(controllerTemplate!, methodTemplate!);
                }
                else
                {
                    route = methodTemplate!;
                }
            }
            else if (controllerTemplate.NotNullAndEmpty())
            {
                // 没有方法模板：使用 Controller 路由（通常包含 [action]）。
                route = controllerTemplate!;
            }
            else
            {
                // 没有 Controller 路由，也没有方法模板：保留原有 Controller/Action 语义。
                route = $"{controllerName}/{method.Name}";
            }

            var apiVersion = ResolveApiVersion(route);
            route = ReplaceVersionPlaceholder(route, apiVersion ?? ApiVersion.v1);
            route = ControllerTokenRegex.Replace(route, controllerName);
            route = ActionTokenRegex.Replace(route, method.Name);
            route = TrimTemplate(route);
            route = RemovePrefix(route);

            return (route, apiVersion);
        }

        /// <summary>
        /// 从 Controller 继承链中取最新派生类的 RouteAttribute。
        /// <para>派生类有 RouteAttribute 时优先使用派生类；没有时才向基类查找。</para>
        /// </summary>
        private static string? GetControllerRouteTemplate(Type controllerType)
        {
            for (var type = controllerType; type != null && type != typeof(object); type = type.BaseType)
            {
                var route = type.GetCustomAttribute<RouteAttribute>(inherit: false);
                if (route != null && route.Template.NotNullAndEmpty()) return route.Template;
            }

            return null;
        }

        /// <summary>
        /// 获取 HttpMethodAttribute.Template；没有 HTTP 方法特性时返回 null。
        /// </summary>
        private static string? GetMethodRouteTemplate(MethodInfo method)
        {
            var attribute = method.GetCustomAttributes(false)
                .OfType<HttpMethodAttribute>()
                .FirstOrDefault();

            return attribute?.Template;
        }

        /// <summary>
        /// 是否为绝对路由模板。
        /// </summary>
        private static bool IsAbsoluteTemplate(string template)
        {
            return template.StartsWith('/') || template.StartsWith("~/", StringComparison.Ordinal);
        }

        /// <summary>
        /// 拼接 Controller 路由和相对方法路由，并去掉重复的 /。
        /// </summary>
        private static string Combine(string controllerTemplate, string methodTemplate)
        {
            var controller = controllerTemplate.Trim().TrimEnd('/');
            var method = methodTemplate.Trim().TrimStart('/');
            return $"{controller}/{method}";
        }

        /// <summary>
        /// 去掉首尾空白、~ 前缀和多余斜杠，返回不带前导 / 的 ActionApi。
        /// </summary>
        private static string TrimTemplate(string template)
        {
            var value = template.Trim();
            if (value.StartsWith("~/", StringComparison.Ordinal)) value = value[2..];
            value = DuplicateSlashRegex.Replace(value, "/");
            return value.Trim('/');
        }

        private static string RemovePrefix(string route)
        {
            foreach (var ApiVersion in ApiVersions)
            {
                route = route.Replace($"{ApiVersion}/", "");
            }
            return route.Replace("api/", "");
        }

        /// <summary>
        /// 从路由中解析接口版本。
        /// <para>优先匹配 {v:ApiVersion}/{version:apiVersion}，其次匹配 /v2/ 这样的字面量。</para>
        /// </summary>
        private static ApiVersion? ResolveApiVersion(string route)
        {
            if (VersionPlaceholderRegex.IsMatch(route)) return ApiVersion.v1;

            var match = VersionLiteralRegex.Match(route);
            if (match.Success == false) return null;

            var versionText = $"v{match.Groups["version"].Value}";
            return Enum.TryParse<ApiVersion>(versionText, true, out var version) ? version : null;
        }

        /// <summary>
        /// 把版本占位符替换成实际值：
        /// <para>{v:ApiVersion} -> v1</para>
        /// <para>{version:apiVersion} -> 1（如果路由是 v{version:apiVersion}，结果仍是 v1）</para>
        /// </summary>
        private static string ReplaceVersionPlaceholder(string route, ApiVersion version)
        {
            var versionNumber = ((int)version + 1).ToString();
            return VersionPlaceholderRegex.Replace(route, match =>
            {
                // 匹配值可能是 "{v:ApiVersion}" 或 "v{version:apiVersion}"；
                // 后者说明路由中已经有字面量 v，直接整体替换为 v1。
                if (match.Value.StartsWith("v", StringComparison.OrdinalIgnoreCase)) return $"v{versionNumber}";

                var name = match.Groups["name"].Value;
                return string.Equals(name, "v", StringComparison.OrdinalIgnoreCase)
                    ? $"v{versionNumber}"
                    : versionNumber;
            });
        }
    }
}
