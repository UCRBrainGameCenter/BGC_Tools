using System;
using System.Reflection;

namespace BGC.Scripting.Parsing
{
    public abstract class RegisteredSettableFieldOperation : IResolvableValue
    {
        private readonly FieldInfo fieldInfo;
        private readonly Type fieldType;
        private readonly Token source;

        protected abstract object GetInstanceValue(RuntimeContext context);

        public RegisteredSettableFieldOperation(
            FieldInfo fieldInfo,
            Token source)
        {
            this.fieldInfo = fieldInfo;
            this.source = source;
            fieldType = fieldInfo.FieldType;
        }

        public T GetAs<T>(RuntimeContext context) => GetAs<T>(GetInstanceValue(context));
        public void Set(RuntimeContext context, object newValue) => Set(GetInstanceValue(context), newValue);
        public void SetAs<T>(RuntimeContext context, T newValue) => SetAs(GetInstanceValue(context), newValue);

        public IValue ResolveLocation(RuntimeContext context)
        {
            //A static member has no object to evaluate. A member of a value type is written
            //through the expression that holds the value, so that expression is not captured.
            if (fieldInfo.IsStatic || fieldInfo.DeclaringType.IsValueType)
            {
                return this;
            }

            return new ResolvedMember(this, GetInstanceValue(context));
        }

        private T GetAs<T>(object instance)
        {
            Type returnType = typeof(T);

            if (!returnType.AssignableOrConvertableFromType(fieldType))
            {
                throw new ScriptRuntimeException($"Tried to retrieve Field {fieldInfo.Name} with type {fieldType.Name} as type {returnType.Name}");
            }

            object result = fieldInfo.GetValue(instance);

            if (!returnType.IsAssignableFrom(fieldType))
            {
                return (T)Convert.ChangeType(result, returnType);
            }

            return (T)result;
        }

        private void Set(object instance, object newValue)
        {
            Type inputType = newValue?.GetType() ?? typeof(object);

            if (!fieldType.AssignableOrConvertableFromType(inputType))
            {
                throw new ScriptRuntimeException($"Tried to set Field with {fieldInfo.Name} type {fieldType.Name} as type {inputType.Name}");
            }

            object convertedValue = newValue;

            if (!fieldType.IsAssignableFrom(inputType))
            {
                convertedValue = Convert.ChangeType(convertedValue, fieldType);
            }

            fieldInfo.SetValue(instance, convertedValue);
        }

        private void SetAs<T>(object instance, T newValue)
        {
            Type inputType = typeof(T);

            if (!fieldType.AssignableOrConvertableFromType(inputType))
            {
                throw new ScriptRuntimeException($"Tried to set Field {fieldInfo.Name} with type {fieldType.Name} as type {inputType.Name}");
            }

            object convertedValue = newValue;

            if (!fieldType.IsAssignableFrom(inputType))
            {
                convertedValue = Convert.ChangeType(convertedValue, fieldType);
            }

            fieldInfo.SetValue(instance, convertedValue);
        }

        /// <summary>
        /// The field of one object: the expression that produces the object is already evaluated.
        /// </summary>
        private sealed class ResolvedMember : IValue
        {
            private readonly RegisteredSettableFieldOperation member;
            private readonly object instance;

            public ResolvedMember(RegisteredSettableFieldOperation member, object instance)
            {
                this.member = member;
                this.instance = instance;
            }

            public T GetAs<T>(RuntimeContext context) => member.GetAs<T>(instance);
            public void Set(RuntimeContext context, object newValue) => member.Set(instance, newValue);
            public void SetAs<T>(RuntimeContext context, T newValue) => member.SetAs(instance, newValue);
            public Type GetValueType() => member.fieldType;
        }

        public Type GetValueType() => fieldType;
        public override string ToString() => $"{GetType()}: From {source}.";
    }

    public class RegisteredSettableInstanceFieldOperation : RegisteredSettableFieldOperation
    {
        private readonly IValueGetter value;

        public RegisteredSettableInstanceFieldOperation(
            IValueGetter value,
            FieldInfo fieldInfo,
            Token source)
            : base(fieldInfo, source)
        {
            this.value = value;
        }

        protected override object GetInstanceValue(RuntimeContext context) => value.GetAs<object>(context);
    }

    public class RegisteredSettableStaticFieldOperation : RegisteredSettableFieldOperation
    {
        public RegisteredSettableStaticFieldOperation(
            FieldInfo fieldInfo,
            Token source)
            : base(fieldInfo, source)
        {
        }

        protected override object GetInstanceValue(RuntimeContext context) => null;
    }
}