using System;
using System.Reflection;
using System.Runtime.CompilerServices;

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

        /// <summary>
        /// The expression that holds the object this member belongs to, when that expression can
        /// be assigned to.
        /// </summary>
        protected virtual IValue Receiver => null;

        private bool IsStatic => fieldInfo.IsStatic;

        /// <summary>
        /// A value type is copied when it is read, so a member written on the copy is stored by
        /// assigning the changed copy back to the expression that holds it.
        /// </summary>
        private bool WritesBackToReceiver => !IsStatic && fieldInfo.DeclaringType.IsValueType && Receiver is not null;

        public T GetAs<T>(RuntimeContext context) => GetAs<T>(GetInstanceValue(context));

        public void Set(RuntimeContext context, object newValue)
        {
            if (WritesBackToReceiver)
            {
                ResolveLocation(context).Set(context, newValue);
                return;
            }

            Set(GetInstanceValue(context), newValue);
        }

        public void SetAs<T>(RuntimeContext context, T newValue)
        {
            if (WritesBackToReceiver)
            {
                ResolveLocation(context).SetAs(context, newValue);
                return;
            }

            SetAs(GetInstanceValue(context), newValue);
        }

        public IValue ResolveLocation(RuntimeContext context)
        {
            if (IsStatic)
            {
                //No object to evaluate
                return this;
            }

            if (WritesBackToReceiver)
            {
                return new ResolvedValueTypeMember(this, ValueLocation.Resolve(Receiver, context));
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

        /// <summary>
        /// The field of a value held at one location: the location is already resolved. Each
        /// write reads the value, changes the member on a copy of it, and assigns the copy back.
        /// The copy keeps the write from reaching another variable that holds the same boxed value.
        /// </summary>
        private sealed class ResolvedValueTypeMember : IValue
        {
            private readonly RegisteredSettableFieldOperation member;
            private readonly IValue receiver;

            public ResolvedValueTypeMember(RegisteredSettableFieldOperation member, IValue receiver)
            {
                this.member = member;
                this.receiver = receiver;
            }

            public T GetAs<T>(RuntimeContext context) => member.GetAs<T>(receiver.GetAs<object>(context));

            public void Set(RuntimeContext context, object newValue)
            {
                object boxedValue = RuntimeHelpers.GetObjectValue(receiver.GetAs<object>(context));
                member.Set(boxedValue, newValue);
                receiver.Set(context, boxedValue);
            }

            public void SetAs<T>(RuntimeContext context, T newValue)
            {
                object boxedValue = RuntimeHelpers.GetObjectValue(receiver.GetAs<object>(context));
                member.SetAs(boxedValue, newValue);
                receiver.Set(context, boxedValue);
            }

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
        protected override IValue Receiver => value as IValue;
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