using System;
using System.Threading;

namespace BGC.Scripting
{
    public class UnaryValueOperation : IValueGetter, IExecutable
    {
        private readonly IValue arg;
        private readonly Operator operatorType;
        private readonly Type valueType;

        private readonly bool prefix;

        public UnaryValueOperation(
            IValue arg,
            OperatorToken operatorToken,
            bool prefix)
        {
            Type argType = arg.GetValueType();

            if (!argType.IsExtendedPrimitive() && !argType.IsEnum || argType == typeof(string))
            {
                string operatorName = operatorToken.operatorType switch
                {
                    Operator.Increment => "op_Increment",
                    Operator.Decrement => "op_Decrement",
                    _ => null,
                };
                if (operatorName == null)
                {
                    throw new ArgumentException($"Unexpected Operator: {operatorToken.operatorType}");
                }

                var (canInvoke, error) = argType.CanInvokeStaticMethod(operatorName, argType);
                if (!canInvoke)
                {
                    throw new ScriptParsingException(operatorToken, error);
                }
            }

            this.arg = arg;
            this.prefix = prefix;
            valueType = argType;
            operatorType = operatorToken.operatorType;
        }


        public T GetAs<T>(RuntimeContext context)
        {
            Type returnType = typeof(T);

            if (!returnType.AssignableOrConvertableFromType(valueType))
            {
                throw new ScriptRuntimeException($"Tried to retrieve result of applying {operatorType} to {arg} of type {valueType.Name} as type {returnType.Name}");
            }

            Modify(ValueLocation.Resolve(arg, context), context, out object original, out object replacement);

            //Prefix yields the stored value, postfix the value that was there before
            object value = prefix ? replacement : original;

            if (!returnType.IsAssignableFrom(valueType))
            {
                value = Convert.ChangeType(value, returnType);
            }

            return (T)value;
        }

        public FlowState Execute(
            ScopeRuntimeContext context,
            CancellationToken ct)
        {
            Modify(ValueLocation.Resolve(arg, context), context, out _, out _);

            return FlowState.Nominal;
        }

        public Type GetValueType() => valueType;

        /// <summary>
        /// Reads the target once, stores the incremented or decremented value, and reports both.
        /// </summary>
        private void Modify(IValue target, RuntimeContext context, out object original, out object replacement)
        {
            object value = target.GetAs<object>(context)!;
            Type declaredType = this.valueType;

            if (value.GetType() != declaredType && (declaredType.IsPrimitive || declaredType == typeof(decimal)))
            {
                //A variable can hold a value the host supplied as a narrower type. The arithmetic
                //is done in the target's declared type, so it wraps only at that type's range.
                if (value is char character)
                {
                    //A char converts to the floating-point and decimal types through its code
                    value = (int)character;
                }

                value = Convert.ChangeType(value, declaredType);
            }

            Type valueType = value.GetType();
            original = value;

            if (operatorType == Operator.Increment)
            {
                switch (value)
                {
                    case bool: throw new ArgumentException($"Operator {operatorType} cannot be applied to bool");
                    case byte prim: value = unchecked((byte)(prim + 1)); break;
                    case sbyte prim: value = unchecked((sbyte)(prim + 1)); break;
                    case short prim: value = unchecked((short)(prim + 1)); break;
                    case ushort prim: value = unchecked((ushort)(prim + 1)); break;
                    case int prim: value = prim + 1; break;
                    case uint prim: value = prim + 1; break;
                    case long prim: value = prim + 1; break;
                    case ulong prim: value = prim + 1; break;
                    case nint prim: value = prim + 1; break;
                    case nuint prim: value = prim + 1; break;
                    case char prim: value = unchecked((char)(prim + 1)); break;
                    case decimal prim: value = prim + 1; break;
                    case float prim: value = prim + 1; break;
                    case double prim: value = prim + 1; break;
                    default:
                    {
                        if (valueType.IsEnum)
                        {
                            value = Enum.ToObject(valueType, Convert.ToInt32(value) + 1);
                        }
                        else
                        {
                            value = valueType.InvokeStaticMethod("op_Increment", value);
                        }
                        break;
                    }
                }
            }
            else if (operatorType == Operator.Decrement)
            {
                switch (value)
                {
                    case bool: throw new ArgumentException($"Operator {operatorType} cannot be applied to bool");
                    case byte prim: value = unchecked((byte)(prim - 1)); break;
                    case sbyte prim: value = unchecked((sbyte)(prim - 1)); break;
                    case short prim: value = unchecked((short)(prim - 1)); break;
                    case ushort prim: value = unchecked((ushort)(prim - 1)); break;
                    case int prim: value = prim - 1; break;
                    case uint prim: value = prim - 1; break;
                    case long prim: value = prim - 1; break;
                    case ulong prim: value = prim - 1; break;
                    case nint prim: value = prim - 1; break;
                    case nuint prim: value = prim - 1; break;
                    case char prim: value = unchecked((char)(prim - 1)); break;
                    case decimal prim: value = prim - 1; break;
                    case float prim: value = prim - 1; break;
                    case double prim: value = prim - 1; break;
                    default:
                    {
                        if (valueType.IsEnum)
                        {
                            value = Enum.ToObject(valueType, Convert.ToInt32(value) - 1);
                        }
                        else
                        {
                            value = valueType.InvokeStaticMethod("op_Decrement", value);
                        }
                        break;
                    }
                }
            }
            else
            {
                throw new ArgumentException($"Unexpected Operator {operatorType}");
            }

            replacement = value;
            target.Set(context, value);
        }
    }
}