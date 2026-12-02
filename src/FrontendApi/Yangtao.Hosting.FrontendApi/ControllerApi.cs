using System.Collections;
using System.Reflection;
using System.Text;
using Yangtao.Hosting.Extensions;
using Yangtao.Hosting.FrontendApi.Actions;

namespace Yangtao.Hosting.FrontendApi
{
    internal class ControllerApi
    {
        private readonly IDictionary<string, RequestAction> _actionDictionary;

        public ControllerApi(string controllerName)
        {
            _actionDictionary = new Dictionary<string, RequestAction>();
            ControllerName = controllerName;
        }

        public string ControllerName { get; }

        public IEnumerable<RequestAction> RequestActions => _actionDictionary.Values;

        public bool TryAddAction(RequestAction requestAction)
        {
            // 同一 Controller 内 action 名称必须唯一。
            // 同名重载无法在 TS 中生成稳定的属性名，也会让 ActionKey/ActionApi 语义不清晰，
            // 因此直接阻止启动，要求业务方修改 action 名。
            var sameNameAction = _actionDictionary.Values.FirstOrDefault(
                a => string.Equals(a.ActionName, requestAction.ActionName, StringComparison.OrdinalIgnoreCase));

            if (sameNameAction != null)
            {
                throw new InvalidOperationException(
                    $"Controller '{ControllerName}' contains multiple actions named '{requestAction.ActionName}'. " +
                    $"Action names must be unique per controller; rename one of the actions. " +
                    $"Existing action API: '{sameNameAction.ActionApi}', new action API: '{requestAction.ActionApi}'.");
            }

            var exist = _actionDictionary.ContainsKey(requestAction.ActionKey);
            if (exist) return false;

            _actionDictionary.Add(requestAction.ActionKey, requestAction);
            return true;
        }

        public string BuildTypeScript()
        {
            if (_actionDictionary.Values.IsNullOrEmpty()) return string.Empty;

            var stringBuilder = new StringBuilder($"const {ControllerName}");
            stringBuilder.Append(" = {");
            stringBuilder.AppendLine();
            foreach (var requestAction in _actionDictionary.Values)
            {
                stringBuilder.Append(requestAction.BuildTypeScript());
            }
            stringBuilder.Append("};");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine();
            return stringBuilder.ToString();
        }
    }


    internal class ControllerApis : IEnumerable<ControllerApi>
    {
        private readonly IDictionary<string, ControllerApi> _controllerApiDictionary;

        public ControllerApis()
        {
            _controllerApiDictionary = new Dictionary<string, ControllerApi>();
        }

        public bool TryAddControllerApi(string controller, RequestAction requestAction)
        {
            var exist = _controllerApiDictionary.TryGetValue(controller, out ControllerApi? controllerApi);
            if (exist == false || controllerApi == null) controllerApi = new ControllerApi(controller);

            controllerApi.TryAddAction(requestAction);
            return _controllerApiDictionary.TryAdd(controller, controllerApi);
        }

        public bool TryAddControllerApi(string controller, Type controllerType, MethodInfo actionInfo)
        {
            var exist = _controllerApiDictionary.TryGetValue(controller, out ControllerApi? controllerApi);
            if (exist == false || controllerApi == null) controllerApi = new ControllerApi(controller);

            controllerApi.TryAddAction(new RequestAction(controllerType, actionInfo));
            return _controllerApiDictionary.TryAdd(controller, controllerApi);
        }

        public IEnumerator<ControllerApi> GetEnumerator() => _controllerApiDictionary.Values.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();


        public string BuildTypeScript()
        {
            if (_controllerApiDictionary.Values.IsNullOrEmpty()) return string.Empty;

            var stringBuilder = new StringBuilder("import { ApiVersion, HttpMethodType, type HttpAction } from './http.action';");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine();

            foreach (var controllerApi in _controllerApiDictionary.Values)
            {
                stringBuilder.Append(controllerApi.BuildTypeScript());
            }

            return stringBuilder.ToString();
        }

        public void Clear() => _controllerApiDictionary.Clear();
    }
}
