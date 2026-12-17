using System;
using System.Reflection;

namespace BGC.Scripting
{
    public class IndexerOperation : IResolvableValue, IValueGetter, IValueSetter
    {
        private readonly IValueGetter containerArg;
        private readonly IValueGetter indexArg;
        private readonly Type containerType;
        private readonly Type indexerType;
        private readonly Type getType;
        private readonly MethodInfo indexGetter;
        private readonly MethodInfo indexSetter;

        public IndexerOperation(
            IValueGetter containerArg,
            IValueGetter indexArg,
            Token source)
        {
            containerType = containerArg.GetValueType();

            indexerType = containerType.GetIndexingType()!;

            if (indexerType == null)
            {
                throw new ScriptParsingException(
                    source: source,
                    message: $"Indexer used on non-Indexable type: type {containerType.Name}");
            }

            getType = containerType.GetIndexingReturnType()!;

            if (!indexerType.AssignableOrConvertableFromType(indexArg.GetValueType()))
            {
                throw new ScriptParsingException(
                    source: source,
                    message: $"Indexer value must be of type {indexerType.Name}: type {indexArg.GetValueType().Name}");
            }

            this.containerArg = containerArg;
            this.indexArg = indexArg;

            if (!containerType.IsArray)
            {
                indexGetter = containerType.GetMethod("get_Item", new Type[] { indexerType })!;
                indexSetter = containerType.GetMethod("set_Item", new Type[] { indexerType, getType! })!;

                if (indexGetter == null)
                {
                    throw new ScriptParsingException(
                        source: source,
                        message: $"Failed to get indexGetter for type: type {containerType.Name}");
                }

                if (indexSetter == null)
                {
                    throw new ScriptParsingException(
                        source: source,
                        message: $"Failed to get indexSetter for type: type {containerType.Name}");
                }
            }
        }

        public T GetAs<T>(RuntimeContext context)
        {
            CheckGetType(typeof(T));
            EvaluateOperands(context, out object container, out object index);

            return GetElementAs<T>(container, index);
        }

        public void Set(RuntimeContext context, object value)
        {
            value = ConvertForSet(value, value?.GetType() ?? typeof(object));
            EvaluateOperands(context, out object container, out object index);

            SetElement(container, index, value);
        }

        public void SetAs<T>(RuntimeContext context, T value)
        {
            object convertedValue = ConvertForSet(value, typeof(T));
            EvaluateOperands(context, out object container, out object index);

            SetElement(container, index, convertedValue);
        }

        public IValue ResolveLocation(RuntimeContext context)
        {
            EvaluateOperands(context, out object container, out object index);

            return new ResolvedElement(this, container, index);
        }

        /// <summary>
        /// Evaluates the container expression and then the index expression, left to right as
        /// written. The index is converted to the type the container's indexer takes.
        /// </summary>
        private void EvaluateOperands(RuntimeContext context, out object container, out object index)
        {
            if (!containerType.IsArray)
            {
                container = containerArg.GetAs<object>(context);
                index = indexArg.GetAs<object>(context);

                if (!indexerType.IsAssignableFrom(indexArg.GetValueType()))
                {
                    index = Convert.ChangeType(index, indexerType);
                }
            }
            else
            {
                container = containerArg.GetAs<Array>(context)!;
                index = indexArg.GetAs<int>(context);
            }
        }

        private void CheckGetType(Type returnType)
        {
            if (!returnType.AssignableOrConvertableFromType(getType))
            {
                throw new ScriptRuntimeException($"Tried to retrieve result of Indexing with type {getType.Name} as type {returnType.Name}");
            }
        }

        private T GetElementAs<T>(object container, object index)
        {
            Type returnType = typeof(T);

            object value;

            if (!containerType.IsArray)
            {
                value = indexGetter!.Invoke(container, new object[] { index! });
            }
            else
            {
                value = ((Array)container).GetValue((int)index);
            }

            if (!returnType.IsAssignableFrom(getType))
            {
                return (T)Convert.ChangeType(value, returnType);
            }

            return (T)value;
        }

        private object ConvertForSet(object value, Type valueType)
        {
            if (!getType.AssignableOrConvertableFromType(valueType))
            {
                throw new ScriptRuntimeException($"Tried to set result of Indexing with type {getType.Name} as type {valueType.Name}");
            }

            if (!getType.IsAssignableFrom(valueType))
            {
                value = Convert.ChangeType(value, getType);
            }

            return value;
        }

        private void SetElement(object container, object index, object convertedValue)
        {
            if (!containerType.IsArray)
            {
                indexSetter!.Invoke(container, new object[] { index!, convertedValue! });
            }
            else
            {
                ((Array)container).SetValue(convertedValue, (int)index);
            }
        }

        /// <summary>
        /// One element of one container: the container and index are already evaluated.
        /// </summary>
        private sealed class ResolvedElement : IValue
        {
            private readonly IndexerOperation indexer;
            private readonly object container;
            private readonly object index;

            public ResolvedElement(IndexerOperation indexer, object container, object index)
            {
                this.indexer = indexer;
                this.container = container;
                this.index = index;
            }

            public T GetAs<T>(RuntimeContext context)
            {
                indexer.CheckGetType(typeof(T));
                return indexer.GetElementAs<T>(container, index);
            }

            public void Set(RuntimeContext context, object value) =>
                indexer.SetElement(container, index, indexer.ConvertForSet(value, value?.GetType() ?? typeof(object)));

            public void SetAs<T>(RuntimeContext context, T value) =>
                indexer.SetElement(container, index, indexer.ConvertForSet(value, typeof(T)));

            public Type GetValueType() => indexer.getType;
        }

        public Type GetValueType() => getType;

    }
}