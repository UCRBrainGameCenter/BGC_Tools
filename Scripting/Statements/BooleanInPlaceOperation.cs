using System;
using System.Threading;

namespace BGC.Scripting
{
    public class BooleanInPlaceOperation : Statement
    {
        private readonly IValue assignee;
        private readonly IValueGetter value;
        private readonly Operator operatorType;

        public BooleanInPlaceOperation(
            IValue assignee,
            IValueGetter value,
            OperatorToken operatorToken)
        {
            if (assignee.GetValueType() != typeof(bool))
            {
                throw new ScriptParsingException(
                    source: operatorToken,
                    message: $"Left Argument {assignee} of Operator {operatorToken} is not a bool: type {assignee.GetValueType().Name}");
            }

            if (value.GetValueType() != typeof(bool))
            {
                throw new ScriptParsingException(
                    source: operatorToken,
                    message: $"Right Argument {value} of Operator {operatorToken} is not a bool.");
            }

            this.assignee = assignee;
            this.value = value;
            operatorType = operatorToken.operatorType;

            switch (operatorType)
            {
                case Operator.AndEquals:
                case Operator.OrEquals:
                    //Acceptable
                    break;

                default:
                    throw new ArgumentException($"Unexpected Operator: {operatorType}");
            }
        }

        public override FlowState Execute(
            ScopeRuntimeContext context,
            CancellationToken ct)
        {
            IValue target = ValueLocation.Resolve(assignee, context);

            switch (operatorType)
            {
                case Operator.AndEquals:
                    if (!target.GetAs<bool>(context))
                    {
                        //Short Circuiting
                        //No need to set anything
                        break;
                    }
                    target.SetAs(context, value.GetAs<bool>(context));
                    break;

                case Operator.OrEquals:
                    if (target.GetAs<bool>(context))
                    {
                        //Short Circuiting
                        //No need to set anything
                        break;
                    }
                    target.SetAs(context, value.GetAs<bool>(context));
                    break;

                default:
                    throw new ArgumentException($"Unexpected Operator: {operatorType}");
            }

            return FlowState.Nominal;
        }
    }
}