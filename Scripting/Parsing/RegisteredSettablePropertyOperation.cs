using System;
using System.Reflection;

namespace BGC.Scripting.Parsing
{
    public abstract class RegisteredSettablePropertyOperation : IResolvableValue
    {
        private readonly PropertyInfo propertyInfo;
        private readonly Type propertyType;
        private readonly Token source;

        protected abstract object GetInstanceValue(RuntimeContext context);

        public RegisteredSettablePropertyOperation(
            PropertyInfo propertyInfo,
            Token source)
        {
            this.propertyInfo = propertyInfo;
            this.source = source;
            propertyType = propertyInfo.PropertyType;
        }

        public T GetAs<T>(RuntimeContext context) => GetAs<T>(GetInstanceValue(context));
        public void Set(RuntimeContext context, object newValue) => Set(GetInstanceValue(context), newValue);
        public void SetAs<T>(RuntimeContext context, T newValue) => SetAs(GetInstanceValue(context), newValue);

        public IValue ResolveLocation(RuntimeContext context)
        {
            //A static member has no object to evaluate. A member of a value type is written
            //through the expression that holds the value, so that expression is not captured.
            if ((propertyInfo.GetMethod ?? propertyInfo.SetMethod).IsStatic || propertyInfo.DeclaringType.IsValueType)
            {
                return this;
            }

            return new ResolvedMember(this, GetInstanceValue(context));
        }

        private T GetAs<T>(object instance)
        {
            Type returnType = typeof(T);

            if (!returnType.AssignableOrConvertableFromType(propertyType))
            {
                throw new ScriptRuntimeException($"Tried to retrieve Property {propertyInfo.Name} with type {propertyType.Name} as type {returnType.Name}");
            }

            object result = propertyInfo.GetValue(instance);

            if (!returnType.IsAssignableFrom(propertyType))
            {
                return (T)Convert.ChangeType(result, returnType);
            }

            return (T)result;
        }

        private void Set(object instance, object newValue)
        {
            Type inputType = newValue?.GetType() ?? typeof(object);

            if (!propertyType.AssignableOrConvertableFromType(inputType))
            {
                throw new ScriptRuntimeException($"Tried to set Property {propertyInfo.Name} with type {propertyType.Name} as type {inputType.Name}");
            }

            object convertedValue = newValue;

            if (!propertyType.IsAssignableFrom(inputType))
            {
                convertedValue = Convert.ChangeType(convertedValue, propertyType);
            }

            propertyInfo.SetValue(instance, convertedValue);
        }

        private void SetAs<T>(object instance, T newValue)
        {
            Type inputType = typeof(T);

            if (!propertyType.AssignableOrConvertableFromType(inputType))
            {
                throw new ScriptRuntimeException($"Tried to set Property {propertyInfo.Name} with type {propertyType.Name} as type {inputType.Name}");
            }

            object convertedValue = newValue;

            if (!propertyType.IsAssignableFrom(inputType))
            {
                convertedValue = Convert.ChangeType(convertedValue, propertyType);
            }

            propertyInfo.SetValue(instance, convertedValue);
        }

        /// <summary>
        /// The property of one object: the expression that produces the object is already evaluated.
        /// </summary>
        private sealed class ResolvedMember : IValue
        {
            private readonly RegisteredSettablePropertyOperation member;
            private readonly object instance;

            public ResolvedMember(RegisteredSettablePropertyOperation member, object instance)
            {
                this.member = member;
                this.instance = instance;
            }

            public T GetAs<T>(RuntimeContext context) => member.GetAs<T>(instance);
            public void Set(RuntimeContext context, object newValue) => member.Set(instance, newValue);
            public void SetAs<T>(RuntimeContext context, T newValue) => member.SetAs(instance, newValue);
            public Type GetValueType() => member.propertyType;
        }

        public Type GetValueType() => propertyType;
        public override string ToString() => $"{GetType()}: From {source}.";
    }

    public class RegisteredSettableInstancePropertyOperation : RegisteredSettablePropertyOperation
    {
        private readonly IValueGetter value;

        public RegisteredSettableInstancePropertyOperation(
            IValueGetter value,
            PropertyInfo propertyInfo,
            Token source)
            : base(propertyInfo, source)
        {
            this.value = value;
        }

        protected override object GetInstanceValue(RuntimeContext context) => value.GetAs<object>(context);
    }

    public class RegisteredSettableStaticPropertyOperation : RegisteredSettablePropertyOperation
    {
        public RegisteredSettableStaticPropertyOperation(
            PropertyInfo propertyInfo,
            Token source)
            : base(propertyInfo, source)
        {
        }

        protected override object GetInstanceValue(RuntimeContext context) => null;
    }
}