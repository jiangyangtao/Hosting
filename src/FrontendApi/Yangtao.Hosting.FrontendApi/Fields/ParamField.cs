using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Reflection;
using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Attributes;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Fields
{
    internal class ParamField : IField
    {
        public ParamField(PropertyInfo property)
        {
            Name = property.Name;
            Text = StaticDocument.DocumentHandler.GetPropertySummary(property);

            FieldType = property.GetFieldType();

            var formatAttribute = property.GetCustomAttribute<FormatterAttribute>();
            if (formatAttribute != null) Format = formatAttribute.Formatter;

            var uniqueKey = property.GetCustomAttribute<UniqueKeyAttribute>();
            if (uniqueKey != null) IsKey = true;
        }

        public string? Name { protected set; get; }

        public string? Text { protected set; get; }

        public string? Format { protected set; get; }

        [JsonConverter(typeof(StringEnumConverter))]
        public FieldType FieldType { protected set; get; }

        public bool IsKey { protected set; get; }

        /// <summary>
        /// 是否为路径参数。
        /// <para>true：该参数需要写入 URL 路径；false：普通请求参数。</para>
        /// </summary>
        public bool IsPathParameter { get; private set; }

        /// <summary>
        /// 路径参数在路由模板中的顺序（从 1 开始）。
        /// <para>非路径参数为 0。</para>
        /// </summary>
        public int PathOrder { get; private set; }

        /// <summary>
        /// 标记为路径参数。
        /// </summary>
        /// <param name="order">在路由模板中的顺序（从 1 开始）。</param>
        internal void SetPathParameter(int order)
        {
            IsPathParameter = true;
            PathOrder = order;
        }

        public static ParamField[] Empty => Array.Empty<ParamField>();
    }
}
