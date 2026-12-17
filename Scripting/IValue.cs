namespace BGC.Scripting
{
    public interface IValue : IValueGetter, IValueSetter { }

    /// <summary>
    /// A settable value that is reached through other expressions, such as the container and
    /// index of an indexer or the object a member belongs to.
    /// </summary>
    public interface IResolvableValue : IValue
    {
        /// <summary>
        /// Evaluates the expressions this value is reached through once, and returns a value that
        /// reads and writes the location they named.
        /// </summary>
        IValue ResolveLocation(RuntimeContext context);
    }

    public static class ValueLocation
    {
        /// <summary>
        /// Returns a value that can be read and then written without evaluating any part of
        /// <paramref name="value"/> a second time. An operation that reads and writes its target
        /// (a compound assignment, an increment) resolves the target once and uses the result for
        /// both, so <c>a[i++] += 1</c> advances i once and writes the element it read.
        /// </summary>
        public static IValue Resolve(IValue value, RuntimeContext context) =>
            value is IResolvableValue resolvable ? resolvable.ResolveLocation(context) : value;
    }
}