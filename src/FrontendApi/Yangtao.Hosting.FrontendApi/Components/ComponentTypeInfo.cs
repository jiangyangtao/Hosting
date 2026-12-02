namespace Yangtao.Hosting.FrontendApi.Components
{
    internal class ComponentTypeInfo<TAttribute> where TAttribute : Attribute
    {
        public ComponentTypeInfo(Type componentType, TAttribute componentAttribute)
        {
            ComponentType = componentType;
            ComponentAttribute = componentAttribute;
        }

        public Type ComponentType { protected set; get; }

        public TAttribute ComponentAttribute { protected set; get; }
    }
}
