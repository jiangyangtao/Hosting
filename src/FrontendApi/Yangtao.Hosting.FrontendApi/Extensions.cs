using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Yangtao.Hosting.Extensions;
using Yangtao.Hosting.FrontendApi.Abstractions;
using Yangtao.Hosting.FrontendApi.Actions;
using Yangtao.Hosting.FrontendApi.Attributes;
using Yangtao.Hosting.FrontendApi.Controls;
using Yangtao.Hosting.FrontendApi.Enums;
using Yangtao.Hosting.FrontendApi.Fields;
using Yangtao.Hosting.Mvc.FormatResult;

namespace Yangtao.Hosting.FrontendApi
{
    internal static class Extensions
    {
        public static IHttpAction BuildHttpAction(this MethodInfo method, out bool isDefault, ApiVersion version = ApiVersion.v1, string serviceName = "")
        {
            var controllerType = method.DeclaringType;
            return controllerType == null
                ? throw new InvalidOperationException($"{method.Name} has no declaring controller type.")
                : method.BuildHttpAction(controllerType, out isDefault, version, serviceName);
        }

        /// <summary>
        /// 根据实际 Controller 类型推导 ActionApi。
        /// <para>当 action 方法声明在基类、但由派生 Controller 继承时，必须传入派生类型，
        /// 才能使用最新派生类的 RouteAttribute。</para>
        /// </summary>
        public static IHttpAction BuildHttpAction(this MethodInfo method, Type controllerType, out bool isDefault, ApiVersion version = ApiVersion.v1, string serviceName = "")
        {
            (HttpMethodType httpType, isDefault) = method.GetHttpType();

            // 默认路由特性保留原有语义；非默认路由根据 Controller 的 RouteAttribute
            // 与 HttpMethodAttribute.Template 推导 ActionApi，并解析接口版本。
            var (actionApi, resolvedVersion) = RouteTemplateResolver.Resolve(controllerType, method, isDefault);
            return new HttpAction(actionApi, httpType, resolvedVersion ?? version, serviceName);
        }

        private static (HttpMethodType httpType, bool isDefault) GetHttpType(this MethodInfo method)
        {
            var httpDefaultGet = method.GetCustomAttribute(StaticKeys.HttpDefaultGetType, false);
            if (httpDefaultGet != null) return (HttpMethodType.Get, true);

            var httpGet = method.GetCustomAttribute(StaticKeys.HttpGetType, false);
            if (httpGet != null) return (HttpMethodType.Get, false);



            var httpDefaultPost = method.GetCustomAttribute(StaticKeys.HttpDefaultPostType, false);
            if (httpDefaultPost != null) return (HttpMethodType.Post, true);

            var httpPost = method.GetCustomAttribute(StaticKeys.HttpPostType, false);
            if (httpPost != null) return (HttpMethodType.Post, false);



            var httpDefaultPut = method.GetCustomAttribute(StaticKeys.HttpDefaultPutType, false);
            if (httpDefaultPut != null) return (HttpMethodType.Put, true);

            var httpPut = method.GetCustomAttribute(StaticKeys.HttpPutType, false);
            if (httpPut != null) return (HttpMethodType.Put, false);



            var httpDefaultPatch = method.GetCustomAttribute(StaticKeys.HttpDefaultPatchType, false);
            if (httpDefaultPatch != null) return (HttpMethodType.Patch, true);

            var httpPatch = method.GetCustomAttribute(StaticKeys.HttpPatchType, false);
            if (httpPatch != null) return (HttpMethodType.Patch, false);



            var httpDefaultDelete = method.GetCustomAttribute(StaticKeys.HttpDefaultDeleteType, false);
            if (httpDefaultDelete != null) return (HttpMethodType.Delete, true);

            var httpDelete = method.GetCustomAttribute(StaticKeys.HttpDeleteType, false);
            if (httpDelete != null) return (HttpMethodType.Delete, false);

            throw new ArgumentException($"{method.Name} not exist http method the attribute");
        }

        public static FieldType GetFieldType(this PropertyInfo propertyInfo)
        {
            var propertyType = propertyInfo.PropertyType.GetReadProperty();

            var tagsAttr = propertyInfo.GetCustomAttribute<TagsAttribute>();
            if (tagsAttr != null) return FieldType.Tags;

            if (propertyType == StaticKeys.ShortType || propertyType == StaticKeys.ShortNullableType ||
                propertyType == StaticKeys.IntType || propertyType == StaticKeys.IntNullableType ||
                propertyType == StaticKeys.Int64Type || propertyType == StaticKeys.Int64NullableType) return FieldType.Integer;
            if (propertyType == StaticKeys.DecimalType || propertyType == StaticKeys.DecimalNullableType ||
                propertyType == StaticKeys.DoubleType || propertyType == StaticKeys.DoubleNullableType ||
                propertyType == StaticKeys.FloatType || propertyType == StaticKeys.FloatNullableType) return FieldType.Decimal;

            if (propertyType == StaticKeys.DateTimeType ||
                propertyType == StaticKeys.DateTimeNullableType ||
                propertyType == StaticKeys.DateTimeOffsetType ||
                propertyType == StaticKeys.DateTimeOffsetNullableType) return FieldType.DateTime;
            if (propertyType.IsEnum) return FieldType.Enum;
            if (propertyType == StaticKeys.BooleanType || propertyType == StaticKeys.BooleanNullableType) return FieldType.Boolean;
            if (propertyType.IsArray) return FieldType.Set;
            if (propertyType.IsGenericType)
            {
                var gengericType = propertyType.GetGenericTypeDefinition();
                if (gengericType == StaticKeys.GenericIListType || gengericType == StaticKeys.GenericListType || gengericType == StaticKeys.GenericEnumerableType) return FieldType.Set;
            }

            return FieldType.String;
        }

        public static IEnumerable<ControlBase> BuildControls(this Type formType)
        {
            var properties = formType.GetProperties();
            var controls = new List<ControlBase>();
            foreach (var property in properties)
            {
                if (property.HasIgnoreAttribute()) continue;
                if (property.DeclaringType == StaticKeys.PaginationType) continue;

                var control = property.BuildPropertyControl();
                controls.Add(control);
            }

            return controls;
        }

        public static ControlBase BuildControl(this PropertyInfo property)
        {
            return property.BuildPropertyControl();
        }

        private static ControlBase BuildPropertyControl(this PropertyInfo property)
        {
            var fieldType = GetFieldType(property);

            var rangePickerAttr = property.GetCustomAttribute<RangePickerAttribute>();
            if (rangePickerAttr != null) return new RangePickerControl(rangePickerAttr, property);

            var selectAttr = property.GetCustomAttribute<SelectAttribute>();
            if (selectAttr != null) return new SelectControl(selectAttr, property, fieldType);

            var radioGroupAttr = property.GetCustomAttribute<RadioGroupAttribute>();
            if (radioGroupAttr != null) return new RadioGroupControl(radioGroupAttr, property, fieldType);

            var segmentedAttr = property.GetCustomAttribute<SegmentedAttribute>();
            if (segmentedAttr != null) return new SegmentedControl(segmentedAttr, property);

            var tagsAttr = property.GetCustomAttribute<TagsAttribute>();
            if (tagsAttr != null) return new TagsControl(tagsAttr, property);
            if (fieldType == FieldType.DateTime) return new DatePickerControl(property);
            if (fieldType == FieldType.Integer) return new InputNumberControl(property);
            if (fieldType == FieldType.Decimal) return new InputDecimalControl(property);
            if (fieldType == FieldType.Boolean)
            {
                var switchAttr = property.GetCustomAttribute<SwitchAttribute>();
                if (switchAttr != null) return new SwitchControl(switchAttr, property);

                return new SwitchControl(property);
            }

            if (fieldType == FieldType.Enum)
            {
                var switchAttr = property.GetCustomAttribute<SwitchAttribute>();
                if (switchAttr != null) return new SwitchControl(switchAttr, property);

                var radioGroupAttribute = property.GetCustomAttribute<RadioGroupAttribute>();
                if (radioGroupAttribute != null)
                {
                    return new RadioGroupControl(radioGroupAttribute, property, fieldType);
                }

                return new SelectControl(property, fieldType);
            }

            var textArea = property.GetCustomAttribute<TextAreaAttribute>();
            if (textArea != null) return new TextAreaControl(textArea, property);

            var uploadAttr = property.GetCustomAttribute<UploadAttribute>();
            if (uploadAttr != null) return new UploadControl(uploadAttr, property);

            var passwordAttr = property.GetCustomAttribute<PasswordAttribute>();
            if (passwordAttr != null) return new PasswordControl(passwordAttr, property);

            return new InputControl(property);
        }

        public static IEnumerable<TextValueOption> GetValueOptions(this Type enumType)
        {
            enumType = enumType.GetReadProperty();

            if (enumType.IsEnum == false) return TextValueOption.Empty();

            var options = new List<TextValueOption>();
            var fields = enumType.GetFields();
            foreach (var field in fields)
            {
                if (field.FieldType.IsEnum == false) continue;

                var text = StaticDocument.DocumentHandler.GetFieldSummary(field);
                var description = string.Empty;

                if (text.IsNullOrEmpty())
                {
                    var display = field.GetCustomAttribute<DisplayAttribute>();
                    if (display != null)
                    {
                        text = display.Name;
                        description = display.Description;
                    }
                }
                if (text.IsNullOrEmpty()) StaticDocument.Logger.LogError("{fieldFullName}.{fieldName} not DisplayAttribute or summary.", field.FieldType.FullName, field.Name);

                var textValueOption = new TextValueOption(field.Name, text, description);
                options.Add(textValueOption);
            }

            return options;
        }

        public static Type GetReadProperty(this PropertyInfo property) => property.PropertyType.GetReadProperty();

        private static Type GetReadProperty(this Type propertyType)
        {
            if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == StaticKeys.NullableType)
            {
                var genericArguments = propertyType.GetGenericArguments();
                if (genericArguments.NotNullAndEmpty()) return propertyType.GetGenericArguments()[0];
            }

            return propertyType;
        }

        public static string RemoveLastControllerName(this string controller)
        {
            if (controller.IsNullOrEmpty()) return controller;
            if (controller.Contains(StaticKeys.ControllerKey, StringComparison.OrdinalIgnoreCase) == false) return controller;

            var lastString = controller[^StaticKeys.ControllerKey.Length..];
            if (lastString.Equals(StaticKeys.ControllerKey, StringComparison.OrdinalIgnoreCase) == false) return controller;

            return controller[..^StaticKeys.ControllerKey.Length];
        }

        public static IEnumerable<FieldBase> BuildFields(this Type dataType)
        {
            return dataType.GetProperties().Where(property => property.HasIgnoreAttribute() == false).Select(a => a.BuildField());
        }

        public static bool HasIgnoreAttribute(this PropertyInfo property)
        {
            if (property.GetIndexParameters().Length > 0) return true;
            if (property.GetCustomAttribute(StaticKeys.NewtonsoftJsonIgnoreType) != null) return true;
            if (property.GetCustomAttribute(StaticKeys.SerializationJsonIgnoreType) != null) return true;
            if (property.GetCustomAttribute(StaticKeys.IgnoreDataMemberType) != null) return true;

            return false;
        }

        public static IEnumerable<ParamField> BuildParamFields(this Type dataType)
        {
            return dataType.GetProperties().Where(property => property.HasIgnoreAttribute() == false).Select(property => new ParamField(property));
        }

        public static FieldBase BuildField(this PropertyInfo property)
        {
            var fieldType = property.GetFieldType();
            if (fieldType == FieldType.Enum) return new EnumField(property);

            if (fieldType == FieldType.Boolean)
            {
                var booleanAttr = property.GetCustomAttribute<BooleanFieldAttribute>();
                if (booleanAttr != null) return new BooleanField(booleanAttr, property);
            }

            return new Field(fieldType, property);
        }

        public static void ValidateControllerType(this Type controllerType)
        {
            if (controllerType.IsSubclassOf(StaticKeys.ControllerBaseType) == false) throw new InvalidOperationException($"{controllerType.FullName} only supports inheritance from the Microsoft.AspNetCore.Mvc.ControllerBase.");
        }

        public static string GetPropertyFullName(this PropertyInfo property)
        {
            if (property.DeclaringType != null && string.IsNullOrEmpty(property.DeclaringType.FullName) == false) return property.DeclaringType.FullName;
            if (property.ReflectedType != null && string.IsNullOrEmpty(property.ReflectedType.FullName) == false) return property.ReflectedType.FullName;

            return property.Name;
        }

        public static string GetPropertyFullNamePath(this PropertyInfo property)
        {
            var fullName = property.GetPropertyFullName();
            if (fullName.NotNullAndEmpty()) return $"{fullName}.{property.Name}";

            return property.Name;
        }
    }
}
