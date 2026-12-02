using System.Text.RegularExpressions;
using Yangtao.Hosting.Extensions;
using Yangtao.Hosting.FrontendApi.Actions;
using Yangtao.Hosting.FrontendApi.Fields;

namespace Yangtao.Hosting.FrontendApi
{
    /// <summary>
    /// 路径参数解析器。
    /// <para>从 action 的 ActionApi（路由模板）中提取 {id}、{id:int}、{*path} 等占位符，</para>
    /// <para>把对应 ParamField 标记为路径参数，并校验请求参数类型中确实存在这些属性。</para>
    /// </summary>
    internal static class PathParameterResolver
    {
        /// <summary>
        /// 匹配路由参数：
        /// <para>{id}</para>
        /// <para>{id:int}</para>
        /// <para>{id?}</para>
        /// <para>{*path}</para>
        /// <para>{**path}</para>
        /// </summary>
        private static readonly Regex RouteParameterRegex = new(
            @"\{(?:\*{1,2})?(?<name>[A-Za-z_][A-Za-z0-9_]*)(?:\??(?::(?<constraint>[^}]*))?)?\}",
            RegexOptions.Compiled);

        /// <summary>
        /// 允许的路由参数基础类型约束。
        /// <para>路由参数只支持基础类型，不支持 regex、minlength、range、alpha 等其它约束。</para>
        /// </summary>
        private static readonly HashSet<string> BasicRouteConstraints = new(StringComparer.OrdinalIgnoreCase)
        {
            "int", "long", "short", "byte", "bool", "datetime",
            "decimal", "double", "float", "guid"
        };

        /// <summary>
        /// 校验路由参数约束是否属于基础类型。
        /// <para>regex 以及其它非基础类型约束不允许使用，发现后直接阻止应用启动。</para>
        /// </summary>
        public static void ValidateRouteConstraints(string? actionApi, string? actionFullName)
        {
            if (actionApi.IsNullOrEmpty()) return;

            var displayName = actionFullName.NotNullAndEmpty() ? actionFullName : actionApi;

            if (actionApi!.Contains(":regex", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Action '{displayName}' (API: '{actionApi}') uses the regex route constraint, " +
                    $"which is not supported. Only basic route constraints are allowed: " +
                    $"{string.Join(", ", BasicRouteConstraints)}.");
            }

            foreach (var (parameterName, constraint) in GetPathParameter(actionApi))
            {
                if (constraint.IsNullOrEmpty()) continue;

                // 支持多个约束，例如 {id:int:min(1)}，每个约束都必须属于基础类型。
                foreach (var segment in constraint.Split(':'))
                {
                    var constraintName = segment.Split('(')[0].Trim();
                    if (constraintName.IsNullOrEmpty()) continue;
                    if (constraintName.Equals("apiVersion", StringComparison.OrdinalIgnoreCase)) continue;
                    if (BasicRouteConstraints.Contains(constraintName)) continue;

                    throw new InvalidOperationException(
                        $"Action '{displayName}' (API: '{actionApi}') route parameter '{parameterName}' " +
                        $"uses constraint '{constraintName}', which is not supported. " +
                        $"Only basic route constraints are allowed: {string.Join(", ", BasicRouteConstraints)}.");
                }
            }
        }

        /// <summary>
        /// 按路由模板中的出现顺序获取路径参数名（去重，保持首次出现顺序）。
        /// </summary>
        public static IReadOnlyList<string> GetPathParameterNames(string? actionApi)
        {
            if (actionApi.IsNullOrEmpty()) return Array.Empty<string>();

            var names = new List<string>();
            foreach (var match in RouteParameterRegex.Matches(actionApi!).Cast<Match>())
            {
                // {v:ApiVersion} 是框架版本占位符，不是业务路径参数。
                if (match.Groups["constraint"].Value.Contains("apiVersion", StringComparison.OrdinalIgnoreCase)) continue;

                var name = match.Groups["name"].Value;
                if (names.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
                names.Add(name);
            }

            return names;
        }

        /// <summary>
        /// 把路由模板中的路径参数替换为 TypeScript 模板字符串插值。
        /// <para>{id} -> ${id}</para>
        /// <para>{id:int} -> ${id}</para>
        /// <para>{id?} -> ${id}</para>
        /// <para>{*path} -> ${path}</para>
        /// <para>只替换路径参数本身，不修改路由中的静态片段。</para>
        /// </summary>
        public static string BuildTypeScriptUrl(string? actionApi)
        {
            if (actionApi.IsNullOrEmpty()) return string.Empty;

            return RouteParameterRegex.Replace(actionApi!, match =>
            {
                // 版本占位符通常已被 RouteTemplateResolver 替换；若仍存在则保持原样。
                if (match.Groups["constraint"].Value.Contains("apiVersion", StringComparison.OrdinalIgnoreCase))
                    return match.Value;

                return "${" + match.Groups["name"].Value + "}";
            });
        }

        /// <summary>
        /// 按路由模板中的出现顺序获取路径参数名（去重，保持首次出现顺序）。
        /// </summary>
        public static IReadOnlyList<(string, string)> GetPathParameter(string? actionApi)
        {
            if (string.IsNullOrEmpty(actionApi)) return Array.Empty<(string, string)>();

            var names = new Dictionary<string, string>();
            foreach (var match in RouteParameterRegex.Matches(actionApi!).Cast<Match>())
            {
                // {v:ApiVersion} 是框架版本占位符，不是业务路径参数。
                if (match.Groups["constraint"].Value.Contains("apiVersion", StringComparison.OrdinalIgnoreCase)) continue;

                var name = match.Groups["name"].Value;
                var constraint = match.Groups["constraint"].Value;
                if (names.ContainsKey(name)) continue;
                names.Add(name, constraint);
            }

            return names.Select(a => (a.Key, a.Value)).ToList();
        }

        /// <summary>
        /// 校验并标记路径参数。
        /// <para>异常信息会包含 action 的 FullName、路由模板、请求参数类型和缺失的参数名，便于排查。</para>
        /// </summary>
        public static IEnumerable<ParamField> Resolve(IEnumerable<ParamField> fields, RequestAction action)
        {
            var fieldList = fields ?? ParamField.Empty;
            var parameterNames = GetPathParameterNames(action.ActionApi);
            if (parameterNames.Count == 0) return fieldList;

            var actionFullName = action.ActionFullName;
            if (actionFullName.IsNullOrEmpty()) actionFullName = action.ActionName;

            if (action.RequestDataType == null)
            {
                throw new InvalidOperationException(
                    $"Action '{actionFullName}' (API: '{action.ActionApi}') defines path parameter(s) " +
                    $"[{string.Join(", ", parameterNames)}], but request data is null. " +
                    $"Please configure requestData with matching properties.");
            }

            for (var index = 0; index < parameterNames.Count; index++)
            {
                var name = parameterNames[index];
                var field = fieldList.FirstOrDefault(a =>
                    string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

                if (field == null)
                {
                    var available = string.Join(", ", fieldList.Select(a => a.Name));
                    throw new InvalidOperationException(
                        $"Action '{actionFullName}' (API: '{action.ActionApi}') route parameter '{name}' " +
                        $"(order {index + 1}) does not exist in request data type " +
                        $"'{action.RequestDataType.FullName}'. Available parameters: [{available}]. " +
                        $"Check HttpMethodAttribute template and request data properties.");
                }

                // PathOrder 从 1 开始，前端按该顺序把参数写入 URL。
                field.SetPathParameter(index + 1);
            }

            return fieldList;
        }
    }
}
