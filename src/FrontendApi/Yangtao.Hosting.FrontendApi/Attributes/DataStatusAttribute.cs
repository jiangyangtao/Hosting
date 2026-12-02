using System.Reflection;
using Yangtao.Hosting.FrontendApi.Enums;

namespace Yangtao.Hosting.FrontendApi.Attributes
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class DataStatusAttribute : Attribute
    {
        public DataStatusAttribute(
            Type requestDataType,
            Type controllerType,
            string enableAction,
            string disableAction,
            ApiVersion enableApiVersion = ApiVersion.v1,
            ApiVersion disableApiVersion = ApiVersion.v1,
            string serviceName = "")
        {
            controllerType.ValidateControllerType();

            ControllerType = controllerType;
            RequestDataType = requestDataType;
            EnableApiVersion = enableApiVersion;
            DisableApiVersion = disableApiVersion;
            ServiceName = serviceName;

            EnableAction = controllerType.GetMethod(enableAction) ?? throw new ArgumentException($"{enableAction} not exist {controllerType.FullName}");
            DisableAction = controllerType.GetMethod(disableAction) ?? throw new ArgumentException($"{disableAction} not exist {controllerType.FullName}");
        }

        internal Type RequestDataType { get; }

        internal Type ControllerType { get; }

        internal MethodInfo EnableAction { get; }

        internal MethodInfo DisableAction { get; }

        internal ApiVersion EnableApiVersion { get; }

        internal ApiVersion DisableApiVersion { get; }

        internal string ServiceName { get; }

        public string TrueText { set; get; } = "启用";

        public string FalseText { set; get; } = "禁用";
    }
}
