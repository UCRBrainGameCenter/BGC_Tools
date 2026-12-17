using System;
using System.Reflection;
using System.Runtime.CompilerServices;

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

        /// <summary>
        /// The expression that holds the object this member belongs to, when that expression can
        /// be assigned to.
        /// </summary>
        protected virtual IValue Receiver => null;

        private bool IsStatic => (propertyInfo.GetMethod ?? propertyInfo.SetMethod).IsStatic;

        /// <summary>
        /// A value type is copied when it is read, so a member written on the copy is stored by
        /// assigning the changed copy back to the expression that holds it.
        /// </summary>
        private bool WritesBackToReceiver => !IsStatic && propertyInfo.DeclaringType.IsValueType && Receiver is not null;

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

        /// <summary>
        /// The property of a value held at one location: the location is already resolved. Each
        /// write reads the value, changes the member on a copy of it, and assigns the copy back.
        /// The copy keeps the write from reaching another variable that holds the same boxed value.
        /// </summary>
        private sealed class ResolvedValueTypeMember : IValue
        {
            private readonly RegisteredSettablePropertyOperation member;
            private readonly IValue receiver;

            public ResolvedValueTypeMember(RegisteredSettablePropertyOperation member, IValue receiver)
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
        protected override IValue Receiver => value as IValue;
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