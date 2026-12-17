using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NUnit.Framework;
using BGC.Scripting;
using BGC.Reports;
using BGC.Scripting.Parsing;

namespace BGC.Tests
{
    public class ScriptParsing
    {
        [Test]
        public void InitialScriptTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            globalContext.DeclareVariable("localPreInc", typeof(int), 0);
            globalContext.DeclareVariable("localPostInc", typeof(int), 101);
            globalContext.DeclareVariable("globalPreInc", typeof(int), 1000);

            string testScript = @"
            //These initialization expressions should be skipped
            global int localPreInc = 1000;
            global int localPostInc;
            global int globalPreInc = 200;

            //This one will not be skipped
            global int globalPostInc = 201;

            int argInt;

            void SetupFunction(int argument)
            {
                argInt = argument;

                globalPreInc = 200;
                for (int i = 0; i < 10; i++)
                {
                    localPostInc++;
                    ++globalPreInc;
                    globalPostInc++;
                    ++localPreInc;
                }
            }

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(localPreInc == 10);
                tests.Add(localPostInc == 111);
                tests.Add(globalPreInc == 210);
                tests.Add(globalPostInc == 211);
                tests.Add(argInt == 666);

                return tests;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "SetupFunction",
                        returnType: typeof(void),
                        arguments: new ArgumentData("argument", typeof(int))),
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            script.ExecuteFunction("SetupFunction", context, 666);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Assert(globalContext.GetExistingValue<int>("localPreInc") == 10,
                $"localPreInc should be {10}, but was {globalContext.GetExistingValue<int>("localPreInc")}");

            Debug.Assert(globalContext.GetExistingValue<int>("localPostInc") == 111,
                $"localPostInc should be {111}, but was {globalContext.GetExistingValue<int>("localPostInc")}");

            Debug.Assert(globalContext.GetExistingValue<int>("globalPreInc") == 210,
                $"globalPreInc should be {210}, but was {globalContext.GetExistingValue<int>("globalPreInc")}");

            Debug.Assert(globalContext.GetExistingValue<int>("globalPostInc") == 211,
                $"globalPostInc should be {211}, but was {globalContext.GetExistingValue<int>("globalPostInc")}");


            Debug.Log($"Ran {tests.Count + 4} Initial tests");
        }

        [Test]
        public void BreakTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            //Some global variables  (all default initialize to 0)
            global int countLessThan10;
            global int countLessThanEqualTo15;
            global int countLessThan50;
            global int endI;

            //Local Variable
            int testEndI;

            void SetupFunction()
            {
                for (int i = 0; i < 50; i++)
                {
                    if (i < 10)
                        countLessThan10++;

                    if (i <= 15)
                    {
                        countLessThanEqualTo15++;
                    }

                    if (i < 50) countLessThan50++;

                    if (i == 30)
                    {
                        testEndI = i;
                        break;
                    }
                }
                endI = testEndI;
            }

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(countLessThan10 == 10);
                tests.Add(countLessThanEqualTo15 == 16);
                tests.Add(countLessThan50 == 31);
                tests.Add(endI == 30);

                return tests;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "SetupFunction",
                        returnType: typeof(void)),
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            script.ExecuteFunction("SetupFunction", context);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Break tests");
        }

        [Test]
        public void NaNTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            double testValue = 1.0;
            testValue = (ulong)testValue ^ 2;

            string testScript = @"
            //This is a test of some features of Double
            global double testValue = NaN;
            global string testString = ""Original String""; //Another inline comment
            /* A block comment */

            void SetupFunction()
            {
                if (double.IsNaN(testValue))
                {
                    testValue = 3.0*4.0 + 2.0 * 6;
                    testValue ^= 2;

                    testString = ""New String"";
                }
            }

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(testValue == 576);
                tests.Add(testString == ""New String"");
                return tests;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "SetupFunction",
                        returnType: typeof(void)),
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            script.ExecuteFunction("SetupFunction", context);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Assert(context.GetExistingValue<double>("testValue") == 576,
                $"testValue should be {576}, but was {context.GetExistingValue<double>("testValue")}");

            Debug.Assert(context.GetExistingValue<string>("testString") == "New String",
                $"testString should be {"New String"}, but was {context.GetExistingValue<string>("testString")}");

            Debug.Log($"Ran {tests.Count + 2} NaN and Comment tests");
        }

        [Test]
        public void WhileTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            //This will test some While features
            global int primeFactors = 0;

            // 45750
            int numberToFactorize = 2*3*5*5*5*61;
            global bool matchesExpectation = numberToFactorize == 45750;

            int factor = 2;

            void SetupFunction()
            {
                while (numberToFactorize > 1)
                {
                    while (numberToFactorize % factor == 0)
                    {
                        primeFactors++;
                        numberToFactorize /= factor;
                    }

                    if (factor == 2)
                    {
                        factor += 1;
                    }
                    else
                    {
                        factor += 2;
                    }
                }
            }

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(matchesExpectation == true);
                tests.Add(primeFactors == 6);
                return tests;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "SetupFunction",
                        returnType: typeof(void)),
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            script.ExecuteFunction("SetupFunction", context);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} While tests");
        }

        [Test]
        public void TernaryTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            //This will test the ternary operator
            global double assignee1 = 0;
            global double assignee2 = 0;
            global double assignee3 = 0;

            bool test = false;

            void SetupFunction()
            {
                assignee1 = !test ? 1 : 2;
                assignee2 = test ? 1.0 : 2;
                assignee3 = test ? 1.0 : 2.0;
            }

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(assignee1 == 1);
                tests.Add(assignee2 == 2);
                tests.Add(assignee3 == 2);
                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "SetupFunction",
                        returnType: typeof(void)),
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            script.ExecuteFunction("SetupFunction", context);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Ternary tests");
        }

        [Test]
        public void ReturnTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScriptA = @"
            double tempA = 0.0;

            bool TestFunction()
            {
                if (tempA < 1.0)
                    return true;
                else
                    return false;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScriptA,
                    new FunctionSignature(
                        identifier: "TestFunction",
                        returnType: typeof(bool)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            bool returnValue = script.ExecuteFunction<bool>("TestFunction", context);

            Debug.Assert(returnValue == true,
                $"return value should be {true}, but was {returnValue}");

            string testScriptB = @"
            double tempA = 0.0;

            bool TestFunction()
            {
                if (tempA < 1.0)
                    return true;
                else
                    return;
            }";

            Assert.Throws<ScriptParsingException>(
                () => ScriptParser.LexAndParseScript(testScriptB,
                    new FunctionSignature("TestFunction", typeof(bool))));
        }

        [Test]
        public void StringConcatenationTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            string testString1 = ""Oh Hai"";
            string testString2 = ""!"";
            global string testString3 = testString1 + testString2 + 3;
            global string testString4;
            global int testLength1; 
            global int testLength3; 
            global int testLength4;

            void SetupFunction()
            {
                testString4 += ""Test "";
                testString4 += 4;

                testLength1 = ""Oh Hai"".Length;
                testLength3 = testString3.Length;
                testLength4 = testString4.Length;
            }

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(testString3 == ""Oh Hai!3"");
                tests.Add(testString4 == ""Test 4"");
                tests.Add(testLength1 == 6);
                tests.Add(testLength3 == 8);
                tests.Add(testLength4 == 6);
                return tests;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "SetupFunction",
                        returnType: typeof(void)),
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            script.ExecuteFunction("SetupFunction", context);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} String Concatenation tests");
        }

        [Test]
        public void ListTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            globalContext.DeclareVariable("boolList", typeof(List<bool>), new List<bool>() { true, false, true });

            string testScript = @"
            global List<int> intList = new List<int>();
            global List<double> doubleList = new List<double>();
            global List<string> stringList = new List<string>();

            extern List<bool> boolList;

            global bool testBool = boolList[2];
            global bool intListTest1;
            global bool intListTest2;
            global int intListTest3;

            void SetupFunction()
            {
                boolList[1] = true;

                intList.Add(5);

                intListTest1 = intList.Contains(5);
                intListTest2 = intList.Contains(6);

                intList.Add(6);
                intListTest3 = intList.IndexOf(6);
            }

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(intList != null);
                tests.Add(doubleList != null);
                tests.Add(stringList != null);
                tests.Add(boolList != null);
                tests.Add(boolList[1] == true);
                tests.Add(testBool == true);

                tests.Add(intList.Count == 2);
                tests.Add(intList[0] == 5);
                tests.Add(intListTest1 == true);
                tests.Add(intListTest2 == false);
                tests.Add(intListTest3 == 1);

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "SetupFunction",
                        returnType: typeof(void)),
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            script.ExecuteFunction("SetupFunction", context);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} List tests");
        }

        [Test]
        public void QueueTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            Queue<int> intQueue = new Queue<int>();

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                for (int i = 0; i < 12; i++)
                {
                    intQueue.Enqueue(i);
                }

                tests.Add(intQueue.Dequeue() == 0 && intQueue.Dequeue() == 1);
                tests.Add(intQueue.Contains(4));
                tests.Add(!intQueue.Contains(1));
                tests.Add(intQueue.Peek() == 2);
                tests.Add(intQueue.Count == 10);
                intQueue.Enqueue(100);
                tests.Add(intQueue.Count == 11);

                while (intQueue.Count > 1)
                {
                    intQueue.Dequeue();
                }

                tests.Add(intQueue.Dequeue() == 100);

                return tests;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Queue tests");
        }

        [Test]
        public void StackTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            Stack<int> intStack = new Stack<int>();

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                for (int i = 0; i < 12; i++)
                {
                    intStack.Push(i);
                }

                tests.Add(intStack.Pop() == 11 && intStack.Pop() == 10);
                tests.Add(intStack.Contains(8));
                tests.Add(!intStack.Contains(10));
                tests.Add(intStack.Peek() == 9);
                tests.Add(intStack.Count == 10);
                intStack.Push(100);
                tests.Add(intStack.Count == 11);

                while (intStack.Count > 1)
                {
                    intStack.Pop();
                }

                tests.Add(intStack.Pop() == 0);

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Stack tests");
        }

        [Test]
        public void RingBufferTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            RingBuffer<int> intBuffer = new RingBuffer<int>(10);

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                intBuffer.Push(0);
                intBuffer.Push(0);
                intBuffer.Push(0);

                tests.Add(intBuffer.Count == 3);

                for (int i = 0; i < 12; i++)
                {
                    intBuffer.Push(i);
                }

                tests.Add(intBuffer.Count == 10);
                tests.Add(intBuffer.Head == 11);
                tests.Add(intBuffer.Tail == 2);

                intBuffer.Push(12);
                tests.Add(intBuffer.Head == 12);
                tests.Add(intBuffer.Tail == 3);

                tests.Add(intBuffer.PopBack() == 3);
                tests.Add(intBuffer.Count == 9);


                tests.Add(intBuffer.PeekHead() == 12);
                tests.Add(intBuffer.PeekTail() == 4);
                tests.Add(intBuffer[3] == 9);
                intBuffer.RemoveAt(3);
                tests.Add(intBuffer[3] == 8);
                intBuffer.Add(99);
                tests.Add(intBuffer.Head == 99);

                tests.Add(intBuffer.Contains(99));
                tests.Add(intBuffer.Remove(99));
                tests.Add(intBuffer.Contains(99) == false);

                int index = intBuffer.GetIndex(6);
                tests.Add(index != -1);
                intBuffer.RemoveAt(index);
                tests.Add(intBuffer.GetIndex(6) == -1);


                intBuffer.Clear();
                tests.Add(intBuffer.Count == 0);
                tests.Add(intBuffer.Size == 10);
        
                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} RingBuffer tests");
        }

        [Test]
        public void MathTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"


            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

        
                tests.Add(Math.Floor(10.1) == 10);
                tests.Add(Math.Floor(10.0) == 10);
                tests.Add(Math.Floor(9.9999) == 9);

                tests.Add(Math.Ceiling(10.1) == 11);
                tests.Add(Math.Ceiling(10.0) == 10);
                tests.Add(Math.Ceiling(9.9999) == 10);

                tests.Add(Math.Round(10.1) == 10);
                tests.Add(Math.Round(10.0) == 10);
                tests.Add(Math.Round(9.9999) == 10);

                tests.Add(Math.Log(Math.E) == 1);

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Math tests");
        }

        [Test]
        public void RandomTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                Random random = new Random();
                int randomSeed = random.Next();
                Debug.Log(""Random Seed: "" + randomSeed);

                Random randomA = new Random(randomSeed);
                Random randomB = new Random(randomSeed);

        
                tests.Add(randomA.Next() == randomB.Next());
                tests.Add(randomA.Next() == randomB.Next());
                tests.Add(randomA.Next() == randomB.Next());
                tests.Add(randomA.Next() == randomB.Next());

                tests.Add(randomA.NextDouble() == randomB.NextDouble());
                tests.Add(randomA.NextDouble() == randomB.NextDouble());
                tests.Add(randomA.NextDouble() == randomB.NextDouble());
                tests.Add(randomA.NextDouble() == randomB.NextDouble());

                int lowerBound = random.Next(10);
                int upperBound = random.Next(lowerBound + 10, lowerBound + 20);

                tests.Add(randomA.Next(lowerBound, upperBound) == randomB.Next(lowerBound, upperBound));
                tests.Add(randomA.Next(lowerBound, upperBound) == randomB.Next(lowerBound, upperBound));
                tests.Add(randomA.Next(lowerBound, upperBound) == randomB.Next(lowerBound, upperBound));
                tests.Add(randomA.Next(lowerBound, upperBound) == randomB.Next(lowerBound, upperBound));

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Random tests");
        }

        [Test]
        public void InitializerTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            bool exampleBoolA = true;
            bool exampleBoolB = false;
        
            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>() { true, exampleBoolA, !exampleBoolB };

                List<int> listTests = new List<int>() {1, 2, 3, 4, 5};

                tests.Add(listTests.Count == 5);
                tests.Add(listTests[2] == 3);

                Queue<double> queueTests = new Queue<double>() { 1, 2.0, 3.5 };
                tests.Add(queueTests.Count == 3);
                tests.Add(queueTests.Dequeue() == 1.0);
                tests.Add(queueTests.Dequeue() == 2.0);
                tests.Add(queueTests.Dequeue() == 3.5);

                Stack<double> stackTests = new Stack<double>() { 3.5, 2.0, 1 };
                tests.Add(stackTests.Count == 3);
                tests.Add(stackTests.Pop() == 1);
                tests.Add(stackTests.Pop() == 2.0);
                tests.Add(stackTests.Pop() == 3.5);

                RingBuffer<double> ringBufferTests = new RingBuffer<double>(5) { 1, 2, 3 };
                tests.Add(ringBufferTests.Count == 3);
                tests.Add(ringBufferTests.Pop() == 3);
                tests.Add(ringBufferTests.PopBack() == 1);
                tests.Add(ringBufferTests.PeekHead() == 2);
                tests.Add(ringBufferTests.PeekTail() == 2);

                DepletableBag<double> depletableBagTests = new DepletableBag<double>() { 1, 2, 3 };
                tests.Add(depletableBagTests.Count == 3);

                DepletableList<string> depletableListTests = new DepletableList<string>() {
                    ""first"", ""second"", ""third""
                };
                tests.Add(depletableListTests.Count == 3);
                tests.Add(depletableListTests.PopNext() == ""first"");

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Initializer tests");
        }

        [Test]
        public void DepletableTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                DepletableBag<double> depletableBagTests = new DepletableBag<double>();
                depletableBagTests.Add(1);
                depletableBagTests.Add(2);
                depletableBagTests.Add(3);
                tests.Add(depletableBagTests.Count == 3);

                double nextValue = depletableBagTests.PopNext();
                tests.Add(nextValue == 1 || nextValue == 2 || nextValue == 3);

                DepletableList<string> depletableListTests = new DepletableList<string>() {
                    ""first"", ""second"", ""third""
                };
                tests.Add(depletableListTests.Count == 3);
                tests.Add(depletableListTests.PopNext() == ""first"");

                Random randomTest1 = new Random(100);
                Random randomTest2 = new Random(100);

                DepletableBag<int> depletableBag1 = new DepletableBag<int>(randomTest1) {1, 2, 3, 4, 5, 6, 7, 8, 9, 10};
                DepletableBag<int> depletableBag2 = new DepletableBag<int>(randomTest2) {1, 2, 3, 4, 5, 6, 7, 8, 9, 10};

                while (depletableBag1.Count > 0)
                {
                    tests.Add(depletableBag1.PopNext() == depletableBag2.PopNext());
                }

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Depletable tests");
        }

        [Test]
        public void ForEachTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                List<int> items = new List<int>() {1, 2, 3, 4, 5};

                for (int i = 6; i <= 10; i++)
                {
                    items.Add(i);
                }

                int index = 0;
                foreach(int item in items)
                {
                    tests.Add(item == ++index);
                }

                index = 0;
                foreach(int item in new List<int>() {1, 2, 3, 4, 5})
                {
                    tests.Add(item == ++index);
                }
                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} ForEach tests");
        }

        [Test]
        public void ListAssignmentAndNullTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                List<int> items = new List<int>() {1, 2, 3, 4, 5};
                List<int> newItems = null;
                List<int> newItems2;
                List<int> newItems3 = new List<int>(items);

                tests.Add(newItems == newItems2);

                tests.Add(newItems == null);
                tests.Add(newItems != items);

                newItems = items;

                tests.Add(newItems != null);
                tests.Add(newItems == items);
                tests.Add(newItems[0] == 1);
                tests.Add(newItems[4] == 5);
        
                items.Clear();
                tests.Add(newItems.Count == 0);

                tests.Add(newItems3[0] == 1);
                tests.Add(newItems3[4] == 5);

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} List Assignment And Null tests");
        }

        [Test]
        public void RecursionTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            int testValue = 0;

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                tests.Add(FibonacciNumber(-1) == 0);
                tests.Add(FibonacciNumber(0) == 1);
                tests.Add(FibonacciNumber(1) == 1);
                tests.Add(FibonacciNumber(2) == 2);
                tests.Add(FibonacciNumber(3) == 3);
                tests.Add(FibonacciNumber(4) == 5);
                tests.Add(FibonacciNumber(5) == 8);
                tests.Add(FibonacciNumber(6) == 13);


                tests.Add(testValue == 0);

                IncrementBy(10);
                tests.Add(testValue == 10);
                IncrementBy(10);
                tests.Add(testValue == 20);
                IncrementBy(FibonacciNumber(6));
                tests.Add(testValue == 33);
                IncrementBy(FibonacciNumber(FibonacciNumber(4)));
                tests.Add(testValue == 41);

                return tests;
            }

            int FibonacciNumber(int index)
            {
                if (index < 0)
                    return 0;
                if (index < 2)
                    return 1;

                return FibonacciNumber(index - 1) + FibonacciNumber(index - 2);
            }
            
            void IncrementBy(int value)
            {
                testValue += value;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)),
                    new FunctionSignature(
                        identifier: "FibonacciNumber",
                        returnType: typeof(int),
                        arguments: new ArgumentData("index", typeof(int))));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            //int fib25 = script.ExecuteFunction<int>("FibonacciNumber", context, 25);
            //Debug.Log($"25th fibonacci number: {fib25}");

            Debug.Log($"Ran {tests.Count} Recursion tests");
        }

        [Test]
        public void DictionaryRecursionTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            int testValue = 0;
            Dictionary<int,int> cachedValues = new Dictionary<int,int>();

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                tests.Add(FibonacciNumber(-1) == 0);
                tests.Add(FibonacciNumber(0) == 1);
                tests.Add(FibonacciNumber(1) == 1);
                tests.Add(FibonacciNumber(2) == 2);
                tests.Add(FibonacciNumber(3) == 3);
                tests.Add(FibonacciNumber(4) == 5);
                tests.Add(FibonacciNumber(5) == 8);
                tests.Add(FibonacciNumber(6) == 13);


                tests.Add(testValue == 0);

                IncrementBy(10);
                tests.Add(testValue == 10);
                IncrementBy(10);
                tests.Add(testValue == 20);
                IncrementBy(FibonacciNumber(6));
                tests.Add(testValue == 33);
                IncrementBy(FibonacciNumber(FibonacciNumber(4)));
                tests.Add(testValue == 41);

                return tests;
            }

            int FibonacciNumber(int index)
            {
                if (index < 0) return 0;
                if (index < 2) return 1;

                if (!cachedValues.ContainsKey(index))
                {
                    cachedValues.Add(index, FibonacciNumber(index - 1) + FibonacciNumber(index - 2));
                }

                return cachedValues[index];
            }
            
            void IncrementBy(int value)
            {
                testValue += value;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)),
                    new FunctionSignature(
                        identifier: "FibonacciNumber",
                        returnType: typeof(int),
                        arguments: new ArgumentData("index", typeof(int))));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);
            int fib25 = script.ExecuteFunction<int>("FibonacciNumber", context, 25);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"25th fibonacci number: {fib25}");

            Debug.Log($"Ran {tests.Count} Dictionary Recursion tests");
        }

        [Test]
        public void DictionaryTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            int testValue = 0;
            Dictionary<string,double> map = new Dictionary<string,double>();

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                map.Add(""A"",0);
                map.Add(""B"",1);
                map.Add(""C"",2.1);
                map.Add(""D"",3);
                map.Add(""E"",4);
                map.Add(""F"",5);
                map.Add(""G"",6);
                map.Add(""H"",7);
                map.Add(""Trevor"",99);


                tests.Add(map.Count == 9);
                tests.Add(map.ContainsKey(""Trevor""));
                tests.Add(!map.ContainsKey(""I""));
                tests.Add(map[""B""] == 1);
                tests.Add(map[""Trevor""] == 99);
                tests.Add(map.Remove(""Trevor""));
                tests.Add(!map.Remove(""Trevor""));
                tests.Add(!map.ContainsKey(""Trevor""));
                tests.Add(map.ContainsValue(2.1));
                tests.Add(!map.ContainsValue(2));

                Queue<string> keys = new Queue<string>(map.Keys);
                Queue<double> values = new Queue<double>(map.Values);

                foreach(string key in map.Keys)
                {
                    tests.Add(keys.Dequeue() == key);
                }

                foreach(double value in map.Values)
                {
                    tests.Add(values.Dequeue() == value);
                }

                tests.Add(keys.Count == 0);
                tests.Add(values.Count == 0);

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} Dictionary tests");
        }

        [Test]
        public void HashSetTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                List<int> startingFactors = new List<int>() {2, 2, 2, 2, 3, 3, 3, 17};
                int number = 1;
                List<int> calculatedFactors = new List<int>();
                HashSet<int> testedNumbers = new HashSet<int>();

                //Multiply factors together
                foreach(int factor in startingFactors)
                {
                    number *= factor;
                }

                int nextFactor;
                while (number > 1)
                {
                    nextFactor = Factorize(number, testedNumbers);
                    if (nextFactor > 0)
                    {
                        calculatedFactors.Add(nextFactor);
                        number /= nextFactor;
                    }
                }

                tests.Add(calculatedFactors.Count == startingFactors.Count);

                for (int i = 0; i < calculatedFactors.Count; i++)
                {
                    tests.Add(calculatedFactors[i] == startingFactors[i]);
                }

                return tests;
            }


            int Factorize(int number, HashSet<int> testedNumbers)
            {
                int factorToTest = 2;
                while (testedNumbers.Contains(factorToTest))
                {
                    factorToTest++;
                }

                if (number % factorToTest == 0)
                    return factorToTest;

                testedNumbers.Add(factorToTest);
                return 0;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} HashSet tests");
        }

        [Test]
        public void ConstTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            const int testInt = 100;
            const int otherTestInt = testInt + 100;
            const double testDouble = 100.0;

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
            
                tests.Add(testInt == 100);
                tests.Add(otherTestInt == 200);
                tests.Add(testDouble == 100.0);

                if (testInt == 100)
                {
                    tests.Add(true);
                }
                else
                    tests.Add(false);

                const int otherTest = 20;

                tests.Add(otherTest == 20);

                tests.Add(5 * otherTest == testInt);

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} const tests");
        }

        [Test]
        public void GlobalDelcarationErrorTest()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            //Initialized with integer literal
            global double testDouble = 25;
            const double testConstDouble = 50;
            double localDouble = 75;

            void RunTest()
            {
                double testA = testDouble + 1.0;
                double testB = testDouble + 1;
                double testC = testConstDouble + 1;
                double testD = testConstDouble + 1.0;
                double testE = localDouble + 1;
                double testF = localDouble + 1.0;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTest",
                        returnType: typeof(void)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            script.ExecuteFunction("RunTest", context);
        }

        [Test]
        public void ConstantEqualityTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            int RunTests()
            {
                if ( 1.0 != 1 )
                {
                    return 1;
                }

                if ( 1.0 == 1 )
                {
                    //Continue
                }
                else
                {
                    return 2;
                }

                return 0;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(int)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            int failedTest = script.ExecuteFunction<int>("RunTests", context);

            Debug.Assert(failedTest == 0, $"Failed test {failedTest}");
        }

        void RunTests()
        {
            DataFile dataFile = new DataFile("asdf" + "_ % T");
            dataFile.AddField("UserName");
            dataFile.AddField("FirstField");
            dataFile.AddField("SecondField");
            dataFile.AddField("ThirdField");

            dataFile.AddValue("FirstField", "Here is an example Value");
            dataFile.AddValue("UserName", "The First User");
            dataFile.AddValue("ThirdField", "" + 5);

            dataFile.Save();

            dataFile.NextRecord();

            dataFile.AddValue("UserName", "The Second User");
            dataFile.AddValue("FirstField", "Testerson");
            dataFile.AddValue("SecondField", "" + 10);
            dataFile.AddValue("ThirdField", "" + 6);

            dataFile.NextRecord();
            dataFile.Save();
        }


        [Test]
        public void DataFileTestsA()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            void RunTests()
            {
                DataFile dataFile = new DataFile(User.GetUserName() + ""_%T"");

                dataFile.AddField(""UserName"");
                dataFile.AddField(""FirstField"");
                dataFile.AddField(""SecondField"");
                dataFile.AddField(""ThirdField"");

                dataFile.AddValue(""FirstField"", ""Here is an example Value"");
                dataFile.AddValue(""UserName"", ""The First User"");
                dataFile.AddValue(""ThirdField"", """" + 5);

                dataFile.Save();

                dataFile.NextRecord();

                dataFile.AddValue(""UserName"", ""The Second User"");
                dataFile.AddValue(""FirstField"", ""Testerson"");
                dataFile.AddValue(""SecondField"", """" + 10);
                dataFile.AddValue(""ThirdField"", """" + 6);

                dataFile.NextRecord();
                dataFile.Save();
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(void)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);
            script.ExecuteFunction("RunTests", context);
        }

        [Test]
        public void DataFileTestsB()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();

                List<string> fieldNames = new List<string>() { ""UserName"", ""FirstField"", ""SecondField"", ""ThirdField"" };
                DataFile dataFile = new DataFile(""Special Test File"", fieldNames, ""|"", ""\n"", false);

                dataFile.AddValue(""FirstField"", ""Here is an example Value"");
                dataFile.AddValue(""UserName"", ""The First User"");
                dataFile.AddValue(""ThirdField"", """" + 5);

                dataFile.Save();

                dataFile.NextRecord();

                dataFile.AddValue(""UserName"", ""The Second User"");
                dataFile.AddValue(""FirstField"", ""Testerson"");
                dataFile.AddValue(""SecondField"", """" + 10);
                dataFile.AddValue(""ThirdField"", """" + 6);

                dataFile.NextRecord();
                dataFile.Save();

                dataFile = null;
                fieldNames = null;

                fieldNames = new List<string>() { ""UserName"", ""FirstField"", ""ThirdField"", ""FourthField"" };
                dataFile = new DataFile(""Special Test File"", fieldNames, ""|"", ""\n"", true);

                dataFile.SetRecordNumber(0);

                tests.Add(dataFile.GetValue(""UserName"") == ""The First User"");
                tests.Add(dataFile.GetValue(1) == ""Here is an example Value"");
                tests.Add(dataFile.GetValue(2) == """");
                tests.Add(dataFile.GetValue(3) == ""5"");

                dataFile.SetRecordNumber(1);
                tests.Add(dataFile.GetValue(0) == ""The Second User"");
                tests.Add(dataFile.GetValue(""FirstField"") == ""Testerson"");
                tests.Add(dataFile.GetValue(""SecondField"") == ""10"");
                tests.Add(dataFile.GetValue(2) == ""10"");
                tests.Add(dataFile.GetValue(3) == ""6"");

                dataFile.AddValue(1, ""Overwritten Value"");
                dataFile.AddValue(""FourthField"", ""New Value"");
                dataFile.NextRecord();

                dataFile.AddValue(""UserName"", ""The Third User"");
                dataFile.AddValue(""FirstField"", ""Testerson 2"");
                dataFile.AddValue(""SecondField"", """" + 1);

                dataFile.UpdateFileName(""A New Test File"");

                dataFile.Save();

                return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(
                    script: testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} List tests");
        }

        [Test]
        public void ToStringTests()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            string testScript = @"
            double testValue = 1054.32179;

            List<bool> RunTests()
            {
                List<bool> tests = new List<bool>();
                tests.Add(testValue.ToString(""E"") == ""1.054322E+003"");
                tests.Add(testValue.ToString(""E0"") == ""1E+003"");
                tests.Add(testValue.ToString(""E1"") == ""1.1E+003"");

                tests.Add(testValue.ToString(""e"") == ""1.054322e+003"");
                tests.Add(testValue.ToString(""e0"") == ""1e+003"");
                tests.Add(testValue.ToString(""e1"") == ""1.1e+003"");

                tests.Add((1054.32179).ToString(""F"") == ""1054.32"");
                tests.Add(testValue.ToString(""F0"") == ""1054"");
                tests.Add(testValue.ToString(""F1"") == ""1054.3"");

                tests.Add(testValue.ToString(""N"") == ""1,054.32"");
                tests.Add(testValue.ToString(""N0"") == ""1,054"");
                tests.Add(testValue.ToString(""N1"") == ""1,054.3"");

                return tests;
            }";


            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} ToString tests");
        }

        struct ValueTypeFixture
        {
            public int x;

            public int Y { get; set; }

            public ValueTypeFixture(int x)
            {
                this.x = x;
                Y = 0;
            }
        }

        struct OuterValueTypeFixture
        {
            public ValueTypeFixture inner;

            public OuterValueTypeFixture(int x)
            {
                inner = new ValueTypeFixture(x);
            }
        }

        class NullingIncrementFixture
        {
            public static NullingIncrementFixture operator ++(NullingIncrementFixture fixture) => null;
            public static NullingIncrementFixture operator --(NullingIncrementFixture fixture) => null;
        }

        class ImmutableCounterFixture
        {
            public readonly int val;

            public ImmutableCounterFixture(int val)
            {
                this.val = val;
            }

            public static ImmutableCounterFixture operator ++(ImmutableCounterFixture counter) => new ImmutableCounterFixture(counter.val + 1);
            public static ImmutableCounterFixture operator --(ImmutableCounterFixture counter) => new ImmutableCounterFixture(counter.val - 1);
        }

        class CompoundAssignmentFixture
        {
            public int number = 10;
            public string text = "a";
            public bool flag = false;
            public int fetchCount = 0;

            public int Property { get; set; } = 10;

            public List<int> first = new List<int>() { 1, 2 };
            public List<int> second = new List<int>() { 3, 4 };
            public int cursor = 0;

            public List<int> NextList() => cursor++ == 0 ? first : second;

            public int countedReads = 0;
            private int counted = 10;

            public int Counted
            {
                get
                {
                    countedReads++;
                    return counted;
                }
                set
                {
                    counted = value;
                }
            }

            public ValueTypeFixture MakeValue() => new ValueTypeFixture(1);

            public CompoundAssignmentFixture Fetch()
            {
                fetchCount++;
                return this;
            }
        }

        class IHaveOverloadedOperators : IEquatable<IHaveOverloadedOperators>
        {
            public int val = 0;

            public IHaveOverloadedOperators(int val)
            {
                this.val = val;
            }

            public static IHaveOverloadedOperators operator +(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val + b);
            }

            public static IHaveOverloadedOperators operator +(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val + b.val);
            }

            public static IHaveOverloadedOperators operator -(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val - b);
            }

            public static IHaveOverloadedOperators operator -(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val - b.val);
            }

            public static IHaveOverloadedOperators operator *(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val * b);
            }

            public static IHaveOverloadedOperators operator *(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val * b.val);
            }

            public static IHaveOverloadedOperators operator /(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val / b);
            }

            public static IHaveOverloadedOperators operator /(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val / b.val);
            }

            public static IHaveOverloadedOperators operator %(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val % b);
            }

            public static IHaveOverloadedOperators operator %(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val % b.val);
            }

            public static IHaveOverloadedOperators operator <<(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val << b);
            }

            public static IHaveOverloadedOperators operator >>(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val >> b);
            }

            //The script language's ^ is a power operator and must never dispatch to these
            public static IHaveOverloadedOperators operator ^(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val ^ b);
            }

            public static IHaveOverloadedOperators operator ^(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val ^ b.val);
            }

            public static IHaveOverloadedOperators operator &(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val & b);
            }

            public static IHaveOverloadedOperators operator &(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val & b.val);
            }

            public static IHaveOverloadedOperators operator |(IHaveOverloadedOperators a, int b)
            {
                return new IHaveOverloadedOperators(a.val | b);
            }

            public static IHaveOverloadedOperators operator |(IHaveOverloadedOperators a, IHaveOverloadedOperators b)
            {
                return new IHaveOverloadedOperators(a.val | b.val);
            }

            public static IHaveOverloadedOperators operator -(IHaveOverloadedOperators a)
            {
                return new IHaveOverloadedOperators(-a.val);
            }

            public static IHaveOverloadedOperators operator ~(IHaveOverloadedOperators a)
            {
                return new IHaveOverloadedOperators(~a.val);
            }

            public static bool operator ==(IHaveOverloadedOperators obj1, IHaveOverloadedOperators obj2)
            {
                if (ReferenceEquals(obj1, obj2))
                    return true;
                if (ReferenceEquals(obj1, null))
                    return false;
                if (ReferenceEquals(obj2, null))
                    return false;
                return obj1.Equals(obj2);
            }
            public static bool operator !=(IHaveOverloadedOperators obj1, IHaveOverloadedOperators obj2) => !(obj1 == obj2);

            public static bool operator ==(IHaveOverloadedOperators obj1, int val2) => obj1.val == val2;
            public static bool operator !=(IHaveOverloadedOperators obj1, int val2) => obj1.val != val2;


            public bool Equals(IHaveOverloadedOperators other)
            {
                if (ReferenceEquals(other, null))
                {
                    return false;
                }
                if (ReferenceEquals(this, other))
                {
                    return true;
                }

                return val == other.val;
            }
            public override bool Equals(object obj) => Equals(obj as IHaveOverloadedOperators);

            public override int GetHashCode() => val.GetHashCode();

            public static bool operator <(IHaveOverloadedOperators obj1, IHaveOverloadedOperators obj2) => obj1.val < obj2.val;
            public static bool operator <=(IHaveOverloadedOperators obj1, IHaveOverloadedOperators obj2) => obj1.val <= obj2.val;
            public static bool operator >(IHaveOverloadedOperators obj1, IHaveOverloadedOperators obj2) => obj1.val > obj2.val;
            public static bool operator >=(IHaveOverloadedOperators obj1, IHaveOverloadedOperators obj2) => obj1.val >= obj2.val;

            public static bool operator <(IHaveOverloadedOperators obj1, int val2) => obj1.val < val2;
            public static bool operator <=(IHaveOverloadedOperators obj1, int val2) => obj1.val <= val2;
            public static bool operator >(IHaveOverloadedOperators obj1, int val2) => obj1.val > val2;
            public static bool operator >=(IHaveOverloadedOperators obj1, int val2) => obj1.val >= val2;

            public static IHaveOverloadedOperators operator++(IHaveOverloadedOperators obj)
            {
                obj.val++;
                return obj;
            }

            public static IHaveOverloadedOperators operator --(IHaveOverloadedOperators obj)
            {
                obj.val--;
                return obj;
            }
        }

        [Test]
        public void TestAssignOperators()
        {
            ClassRegistrar.TryRegisterClass(typeof(IHaveOverloadedOperators));

            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();
            string testScript = @"
            List<bool> RunTests()
            {
	            List<bool> tests = new List<bool>();
                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(0);
	                int testInt = 0;
	                tests.Add(testValue.val == 0);
	                tests.Add(testInt == 0);
	                tests.Add(testValue.val == testInt);

	                testInt += 1;
	                testValue += 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);
	
	                testValue += 2;
	                testInt += 2;
	                tests.Add(testValue.val == 3);
	                tests.Add(testInt == 3);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue += testValue5;
	                testInt += testInt5;
	                tests.Add(testValue.val == 8);
	                tests.Add(testInt == 8);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(0);
	                int testInt = 0;
	                tests.Add(testValue.val == 0);
	                tests.Add(testInt == 0);
	                tests.Add(testValue.val == testInt);

	                testInt -= 1;
	                testValue -= 1;
	                tests.Add(testValue.val == -1);
	                tests.Add(testInt == -1);
	                tests.Add(testValue.val == testInt);
	
	                testValue -= 2;
	                testInt -= 2;
	                tests.Add(testValue.val == -3);
	                tests.Add(testInt == -3);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue -= testValue5;
	                testInt -= testInt5;
	                tests.Add(testValue.val == -8);
	                tests.Add(testInt == -8);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(1);
	                int testInt = 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);

	                testInt *= 2;
	                testValue *= 2;
	                tests.Add(testValue.val == 2);
	                tests.Add(testInt == 2);
	                tests.Add(testValue.val == testInt);
	
	                testValue *= 3;
	                testInt *= 3;
	                tests.Add(testValue.val == 6);
	                tests.Add(testInt == 6);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue *= testValue5;
	                testInt *= testInt5;
	                tests.Add(testValue.val == 30);
	                tests.Add(testInt == 30);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(30);
	                int testInt = 30;
	                tests.Add(testValue.val == 30);
	                tests.Add(testInt == 30);
	                tests.Add(testValue.val == testInt);

	                testInt /= 2;
	                testValue /= 2;
	                tests.Add(testValue.val == 15);
	                tests.Add(testInt == 15);
	                tests.Add(testValue.val == testInt);
	
	                testValue /= 3;
	                testInt /= 3;
	                tests.Add(testValue.val == 5);
	                tests.Add(testInt == 5);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue /= testValue5;
	                testInt /= testInt5;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(30);
	                int testInt = 30;
	                tests.Add(testValue.val == 30);
	                tests.Add(testInt == 30);
	                tests.Add(testValue.val == testInt);

	                testInt %= 16;
	                testValue %= 16;
	                tests.Add(testValue.val == 14);
	                tests.Add(testInt == 14);
	                tests.Add(testValue.val == testInt);
	
	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue %= testValue5;
	                testInt %= testInt5;
	                tests.Add(testValue.val == 4);
	                tests.Add(testInt == 4);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(1);
	                int testInt = 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);

	                testInt <<= 1;
	                testValue <<= 1;
	                tests.Add(testValue.val == 2);
	                tests.Add(testInt == 2);
	                tests.Add(testValue.val == testInt);
	
	                testValue <<= 2;
	                testInt <<= 2;
	                tests.Add(testValue.val == 8);
	                tests.Add(testInt == 8);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(8);
	                int testInt = 8;
	                tests.Add(testValue.val == 8);
	                tests.Add(testInt == 8);
	                tests.Add(testValue.val == testInt);

	                testInt >>= 1;
	                testValue >>= 1;
	                tests.Add(testValue.val == 4);
	                tests.Add(testInt == 4);
	                tests.Add(testValue.val == testInt);
	
	                testValue >>= 2;
	                testInt >>= 2;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(65535);
	                int testInt = 65535;
	                tests.Add(testValue.val == 65535);
	                tests.Add(testInt == 65535);
	                tests.Add(testValue.val == testInt);

	                testInt &= 32772;
	                testValue &= 32772;
	                tests.Add(testValue.val == 32772);
	                tests.Add(testInt == 32772);
	                tests.Add(testValue.val == testInt);
	
	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue &= testValue5;
	                testInt &= testInt5;
	                tests.Add(testValue.val == 4);
	                tests.Add(testInt == 4);
	                tests.Add(testValue.val == testInt);
                }


                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(1);
	                int testInt = 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);

	                testInt |= 32768;
	                testValue |= 32768;
	                tests.Add(testValue.val == 32769);
	                tests.Add(testInt == 32769);
	                tests.Add(testValue.val == testInt);
	
	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue |= testValue5;
	                testInt |= testInt5;
	                tests.Add(testValue.val == 32773);
	                tests.Add(testInt == 32773);
	                tests.Add(testValue.val == testInt);
                }

                {
                    double testDouble = 0;
                    tests.Add(testDouble == 0);
                    testDouble += 1.5;
	                tests.Add(testDouble == 1.5);

                    testDouble = 2;
                    testDouble += 1.5;
	                tests.Add(testDouble == 3.5);

                    int testInt = 1;
                    double testDouble2 = testInt;
                    testDouble2 += 1.5;
	                tests.Add(testDouble2 == 2.5);
                }

	            return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} TestAssignOperators tests");
        }

        [Test]
        public void TestBinaryNumericalOperators()
        {
            ClassRegistrar.TryRegisterClass(typeof(IHaveOverloadedOperators));

            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();
            string testScript = @"
            List<bool> RunTests()
            {
	            List<bool> tests = new List<bool>();
                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(0);
	                int testInt = 0;
	                tests.Add(testValue.val == 0);
	                tests.Add(testInt == 0);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt + 1;
	                testValue = testValue + 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);
	
	                testValue = testValue + 2;
	                testInt = testInt + 2;
	                tests.Add(testValue.val == 3);
	                tests.Add(testInt == 3);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue = testValue + testValue5;
	                testInt = testInt + testInt5;
	                tests.Add(testValue.val == 8);
	                tests.Add(testInt == 8);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(0);
	                int testInt = 0;
	                tests.Add(testValue.val == 0);
	                tests.Add(testInt == 0);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt - 1;
	                testValue = testValue - 1;
	                tests.Add(testValue.val == -1);
	                tests.Add(testInt == -1);
	                tests.Add(testValue.val == testInt);
	
	                testValue = testValue - 2;
	                testInt = testInt - 2;
	                tests.Add(testValue.val == -3);
	                tests.Add(testInt == -3);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue = testValue - testValue5;
	                testInt = testInt - testInt5;
	                tests.Add(testValue.val == -8);
	                tests.Add(testInt == -8);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(1);
	                int testInt = 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt * 2;
	                testValue = testValue * 2;
	                tests.Add(testValue.val == 2);
	                tests.Add(testInt == 2);
	                tests.Add(testValue.val == testInt);
	
	                testValue = testValue * 3;
	                testInt = testInt * 3;
	                tests.Add(testValue.val == 6);
	                tests.Add(testInt == 6);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue = testValue * testValue5;
	                testInt = testInt * testInt5;
	                tests.Add(testValue.val == 30);
	                tests.Add(testInt == 30);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(30);
	                int testInt = 30;
	                tests.Add(testValue.val == 30);
	                tests.Add(testInt == 30);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt / 2;
	                testValue = testValue / 2;
	                tests.Add(testValue.val == 15);
	                tests.Add(testInt == 15);
	                tests.Add(testValue.val == testInt);
	
	                testValue = testValue / 3;
	                testInt = testInt / 3;
	                tests.Add(testValue.val == 5);
	                tests.Add(testInt == 5);
	                tests.Add(testValue.val == testInt);

	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue = testValue / testValue5;
	                testInt = testInt / testInt5;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(30);
	                int testInt = 30;
	                tests.Add(testValue.val == 30);
	                tests.Add(testInt == 30);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt % 16;
	                testValue = testValue % 16;
	                tests.Add(testValue.val == 14);
	                tests.Add(testInt == 14);
	                tests.Add(testValue.val == testInt);
	
	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue = testValue % testValue5;
	                testInt = testInt % testInt5;
	                tests.Add(testValue.val == 4);
	                tests.Add(testInt == 4);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(1);
	                int testInt = 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt << 1;
	                testValue = testValue << 1;
	                tests.Add(testValue.val == 2);
	                tests.Add(testInt == 2);
	                tests.Add(testValue.val == testInt);
	
	                testValue = testValue << 2;
	                testInt = testInt << 2;
	                tests.Add(testValue.val == 8);
	                tests.Add(testInt == 8);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(8);
	                int testInt = 8;
	                tests.Add(testValue.val == 8);
	                tests.Add(testInt == 8);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt >> 1;
	                testValue = testValue >> 1;
	                tests.Add(testValue.val == 4);
	                tests.Add(testInt == 4);
	                tests.Add(testValue.val == testInt);
	
	                testValue = testValue >> 2;
	                testInt = testInt >> 2;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);
                }

                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(65535);
	                int testInt = 65535;
	                tests.Add(testValue.val == 65535);
	                tests.Add(testInt == 65535);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt & 32772;
	                testValue = testValue & 32772;
	                tests.Add(testValue.val == 32772);
	                tests.Add(testInt == 32772);
	                tests.Add(testValue.val == testInt);
	
	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue = testValue & testValue5;
	                testInt = testInt & testInt5;
	                tests.Add(testValue.val == 4);
	                tests.Add(testInt == 4);
	                tests.Add(testValue.val == testInt);
                }


                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(1);
	                int testInt = 1;
	                tests.Add(testValue.val == 1);
	                tests.Add(testInt == 1);
	                tests.Add(testValue.val == testInt);

	                testInt = testInt | 32768;
	                testValue = testValue | 32768;
	                tests.Add(testValue.val == 32769);
	                tests.Add(testInt == 32769);
	                tests.Add(testValue.val == testInt);
	
	                int testInt5 = 5;
	                IHaveOverloadedOperators testValue5 = new IHaveOverloadedOperators(testInt5);
	                testValue = testValue | testValue5;
	                testInt = testInt | testInt5;
	                tests.Add(testValue.val == 32773);
	                tests.Add(testInt == 32773);
	                tests.Add(testValue.val == testInt);
                }

                {
                    double testDouble = 0;
                    tests.Add(testDouble == 0);
                    testDouble = testDouble + 1.5;
	                tests.Add(testDouble == 1.5);

                    testDouble = 2;
                    testDouble = testDouble + 1.5;
	                tests.Add(testDouble == 3.5);

                    int testInt = 1;
                    double testDouble2 = testInt;
                    testDouble2 = testDouble2 + 1.5;
	                tests.Add(testDouble2 == 2.5);
                }

	            return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} TestBinaryNumericalOperators tests");
        }

        /// <summary>
        /// Runs the statements as the body of a script function returning double.
        /// </summary>
        private static double RunDoubleScript(string body)
        {
            string testScript = "double Run()\n{\n" + body + "\n}";

            Script script = ScriptParser.LexAndParseScript(testScript,
                new FunctionSignature(
                    identifier: "Run",
                    returnType: typeof(double)));

            ScriptRuntimeContext context = script.PrepareScript(new GlobalRuntimeContext());

            return script.ExecuteFunction<double>("Run", context);
        }

        /// <summary>
        /// The two expressions deployed batteries use to set the starting value of a second
        /// adaptive pass from the first pass's threshold. They were written when ^ was a power
        /// operator that bound tighter than multiplication, and must keep that value.
        /// </summary>
        [Test]
        public void TestPowerOperatorInDeployedBatteryScripts()
        {
            //Listen Battery - Gap In Noise: four 1.2x steps above the measured threshold
            Assert.AreEqual(5.0 * Math.Pow(1.2, 4.0), RunDoubleScript("double GapThreshold = 5.0; return GapThreshold * 1.2^(4.0);"), 1e-12);
            Assert.AreEqual(5.0 * 2.0736, RunDoubleScript("double GapThreshold = 5.0; return GapThreshold * 1.2^(4.0);"), 1e-12);

            //Listen Battery - FM
            Assert.AreEqual(3.0 * Math.Pow(2.0, 0.8), RunDoubleScript("double FMThreshold = 3.0; return FMThreshold * 2.0^(8.0/10.0);"), 1e-12);
        }

        [Test]
        public void TestPowerOperatorOperandTypes()
        {
            //Every numeric pairing is a power, and the result is always a double
            Assert.AreEqual(8.0, RunDoubleScript("return 2^3;"), 1e-12);
            Assert.AreEqual(8.0, RunDoubleScript("return 2.0^3;"), 1e-12);
            Assert.AreEqual(8.0, RunDoubleScript("return 2^3.0;"), 1e-12);
            Assert.AreEqual(8.0, RunDoubleScript("return 2.0^3.0;"), 1e-12);
            Assert.AreEqual(3.0, RunDoubleScript("return 9^0.5;"), 1e-12);
            Assert.AreEqual(1024.0, RunDoubleScript("int a = 2; int b = 10; return a^b;"), 1e-12);
            Assert.AreEqual(1024.0, RunDoubleScript("long a = 2; int b = 10; return a^b;"), 1e-12);
            Assert.AreEqual(2.25, RunDoubleScript("double a = 1.5; int b = 2; return a^b;"), 1e-12);
            Assert.AreEqual(Math.Pow(2.0, 1.5), RunDoubleScript("int a = 2; double b = 1.5; return a^b;"), 1e-12);

            //Integer operands are not truncated back to an integer
            Assert.AreEqual(0.5, RunDoubleScript("return 2^-1;"), 1e-12);
            Assert.AreEqual(24.5, RunDoubleScript("return 7^2 / 2;"), 1e-12);
        }

        [Test]
        public void TestPowerOperatorPrecedence()
        {
            //Tighter than multiplication, division, modulo, addition, and subtraction
            Assert.AreEqual(18.0, RunDoubleScript("return 2 * 3^2;"), 1e-12);
            Assert.AreEqual(12.0, RunDoubleScript("return 2^2 * 3;"), 1e-12);
            Assert.AreEqual(2.0, RunDoubleScript("return 18 / 3^2;"), 1e-12);
            Assert.AreEqual(3.0, RunDoubleScript("return 2^3 % 5;"), 1e-12);
            Assert.AreEqual(9.0, RunDoubleScript("return 1 + 2^3;"), 1e-12);
            Assert.AreEqual(-3.0, RunDoubleScript("return 1 - 2^2;"), 1e-12);
            Assert.AreEqual(36.0, RunDoubleScript("return (2 * 3)^2;"), 1e-12);

            //Chained powers group from the right, as in written mathematics
            Assert.AreEqual(512.0, RunDoubleScript("return 2^3^2;"), 1e-12);
            Assert.AreEqual(64.0, RunDoubleScript("return (2^3)^2;"), 1e-12);

            //A leading minus applies to the whole power; a minus in the exponent applies to the exponent
            Assert.AreEqual(-4.0, RunDoubleScript("double r = -2^2; return r;"), 1e-12);
            Assert.AreEqual(4.0, RunDoubleScript("return (-2)^2;"), 1e-12);
            Assert.AreEqual(-9.0, RunDoubleScript("double x = 3.0; double r = -x^2; return r;"), 1e-12);
            Assert.AreEqual(0.25, RunDoubleScript("return 2^-2;"), 1e-12);
            Assert.AreEqual(Math.Pow(2.0, -9.0), RunDoubleScript("return 2^-3^2;"), 1e-15);
            Assert.AreEqual(5.0, RunDoubleScript("return 9 - 2^2;"), 1e-12);

            //A cast directly in front of the base applies to the base alone
            Assert.AreEqual(4.0, RunDoubleScript("double x = 2.7; return (int)x^2;"), 1e-12);
            Assert.AreEqual(7.0, RunDoubleScript("double x = 2.7; return (int)(x^2);"), 1e-12);
            Assert.AreEqual(-4.0, RunDoubleScript("double x = 2.7; double r = -(int)x^2; return r;"), 1e-12);
            Assert.AreEqual(4.0, RunDoubleScript("double x = 2.9; return 2^(int)x;"), 1e-12);

            //Prefix operators on the exponent keep their written nesting
            Assert.AreEqual(0.25, RunDoubleScript("return 2^-(int)2.7;"), 1e-12);
            Assert.AreEqual(4.0, RunDoubleScript("return 2^(int)(double)2;"), 1e-12);
            Assert.AreEqual(0.125, RunDoubleScript("int i = 2; return 2^-++i;"), 1e-12);

            //A prefix increment directly in front of the base applies to the base alone
            Assert.AreEqual(9.0, RunDoubleScript("int i = 2; return ++i^2;"), 1e-12);
            Assert.AreEqual(512.0, RunDoubleScript("int i = 2; return 2^++i^2;"), 1e-12);
            Assert.AreEqual(4.0, RunDoubleScript("int i = 2; return i++^2;"), 1e-12);

            //Function calls bind tighter than the power
            Assert.AreEqual(9.0, RunDoubleScript("return Math.Floor(3.7)^2;"), 1e-12);
            Assert.AreEqual(81.0, RunDoubleScript("return 3^Math.Floor(4.2);"), 1e-12);
        }

        [Test]
        public void TestPowerEqualsOperator()
        {
            Assert.AreEqual(9.0, RunDoubleScript("double x = 3.0; x ^= 2; return x;"), 1e-12);
            Assert.AreEqual(4.0, RunDoubleScript("double x = 16.0; x ^= 0.5; return x;"), 1e-12);
            Assert.AreEqual(0.25, RunDoubleScript("double x = 2.0; x ^= -2; return x;"), 1e-12);

            //The exponent does not need to convert to the assignee's type
            Assert.AreEqual(8.0, RunDoubleScript("float x = 2; x ^= 3.0; return x;"), 1e-12);
            Assert.AreEqual(8.0, RunDoubleScript("double x = 2; decimal y = 3; x ^= y; return x;"), 1e-12);
            Assert.AreEqual(8.0, RunDoubleScript("float x = 2; x ^= 3; return x;"), 1e-12);

            //The result is a double, so an integer cannot hold it
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("int x = 3; x ^= 2; return x;"));
        }

        [Test]
        public void TestPowerOperatorRejectsNonNumbers()
        {
            ClassRegistrar.TryRegisterClass(typeof(IHaveOverloadedOperators));

            //^ is never exclusive-or
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("bool a = true; bool b = false; bool c = a ^ b; return 0.0;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("bool a = true; return a ^ 2;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("string a = \"2\"; return a ^ 2;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("IHaveOverloadedOperators a = new IHaveOverloadedOperators(1); a = a ^ 2; return 0.0;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("IHaveOverloadedOperators a = new IHaveOverloadedOperators(1); a ^= 2; return 0.0;"));

            //Dangling operators
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("return 2^;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("return ^2;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("return 2^-;"));
        }

        [Test]
        public void TestGeneralMathXor()
        {
            Assert.AreEqual(32767.0, RunDoubleScript("int a = 65535; int b = 32768; return GeneralMath.Xor(a, b);"), 0.0);
            Assert.AreEqual(32762.0, RunDoubleScript("int a = 32767; int b = 5; int c = GeneralMath.Xor(a, b); return c;"), 0.0);
            Assert.AreEqual(6.0, RunDoubleScript("long a = 5; long b = 3; return GeneralMath.Xor(a, b);"), 0.0);
            Assert.AreEqual(1.0, RunDoubleScript("byte a = 2; byte b = 3; return GeneralMath.Xor(a, b);"), 0.0);
            Assert.AreEqual(1.0, RunDoubleScript("ushort a = 2; ushort b = 3; return GeneralMath.Xor(a, b);"), 0.0);
            Assert.AreEqual(1.0, RunDoubleScript("bool a = true; bool b = false; if (GeneralMath.Xor(a, b)) { return 1.0; } return 0.0;"), 0.0);
            Assert.AreEqual(0.0, RunDoubleScript("bool a = true; bool b = true; if (GeneralMath.Xor(a, b)) { return 1.0; } return 0.0;"), 0.0);
        }

        private static double RunDoubleFunction(string testScript)
        {
            Script script = ScriptParser.LexAndParseScript(testScript,
                new FunctionSignature(
                    identifier: "Run",
                    returnType: typeof(double)));

            ScriptRuntimeContext context = script.PrepareScript(new GlobalRuntimeContext());

            return script.ExecuteFunction<double>("Run", context);
        }

        /// <summary>
        /// A minus sign is a negation wherever no value precedes it, and a subtraction wherever
        /// one does.
        /// </summary>
        [Test]
        public void TestUnaryMinusPositions()
        {
            //At the start of a returned expression
            Assert.AreEqual(-2.0, RunDoubleScript("return -2.0;"), 1e-12);
            Assert.AreEqual(-3.0, RunDoubleScript("double x = 3.0; return -x;"), 1e-12);
            Assert.AreEqual(-4.0, RunDoubleScript("return -2^2;"), 1e-12);
            Assert.AreEqual(-1.0, RunDoubleScript("double x = 3.0; return -x + 2;"), 1e-12);
            Assert.AreEqual(-2.0, RunDoubleFunction("double Run() => -2.0;"), 1e-12);

            //In either branch of a ternary
            Assert.AreEqual(-3.0, RunDoubleScript("double x = 3.0; return x > 0 ? -x : x;"), 1e-12);
            Assert.AreEqual(-3.0, RunDoubleScript("double x = 3.0; return x < 0 ? x : -x;"), 1e-12);
            Assert.AreEqual(-3.0, RunDoubleScript("double x = 3.0; double r = x < 0 ? x : -x; return r;"), 1e-12);

            //Directly after a cast
            Assert.AreEqual(-2.0, RunDoubleScript("double x = 2.7; return (int)-x;"), 1e-12);
            Assert.AreEqual(-2.7, RunDoubleScript("float x = 2.7f; double r = (double)-x; return r;"), 1e-6);
            Assert.AreEqual(1.0, RunDoubleScript("double x = 2.7; return 3 + (int)-x;"), 1e-12);

            //At the start of an index or a collection initializer
            Assert.AreEqual(20.0, RunDoubleScript("List<double> l = new List<double>() { 10.0, 20.0 }; int i = 2; return l[-1 + i];"), 1e-12);
            Assert.AreEqual(-1.5, RunDoubleScript("List<double> l = new List<double>() { -1.5, 2.0 }; return l[0];"), 1e-12);

            //Positions that already negated
            Assert.AreEqual(-3.0, RunDoubleScript("double x = 3.0; double r = -x; return r;"), 1e-12);
            Assert.AreEqual(7.0, RunDoubleScript("double x = 5.0; return x - -2;"), 1e-12);
            Assert.AreEqual(-10.0, RunDoubleScript("double x = 5.0; return x * -2;"), 1e-12);
            Assert.AreEqual(2.0, RunDoubleScript("return Math.Max(-3.0, -(-2.0));"), 1e-12);

            //A minus after a value is still a subtraction
            Assert.AreEqual(3.0, RunDoubleScript("return 5 - 2;"), 1e-12);
            Assert.AreEqual(3.0, RunDoubleScript("double x = 5.0; return x-2;"), 1e-12);
            Assert.AreEqual(3.0, RunDoubleScript("double x = 5.0; return (x)-2;"), 1e-12);
            Assert.AreEqual(4.0, RunDoubleScript("return (2 + 3)-1;"), 1e-12);
            Assert.AreEqual(8.0, RunDoubleScript("List<double> l = new List<double>() { 10.0, 20.0 }; return l[0]-2;"), 1e-12);
            Assert.AreEqual(1.0, RunDoubleScript("return Math.Max(2.0, 3.0)-2;"), 1e-12);
            Assert.AreEqual(3.0, RunDoubleScript("int i = 5; double r = i-- - 2; return r;"), 1e-12);
        }

        /// <summary>
        /// A compound assignment or an increment reads and writes one location. An index or an
        /// object the target is reached through is evaluated once, so a side effect in it happens
        /// once and the write lands on the element that was read.
        /// </summary>
        [Test]
        public void TestCompoundAssignmentEvaluatesTargetOnce()
        {
            //Each numerical operator, applied to the first element of a list through an index that increments
            (string op, int expected)[] integerCases = new[]
            {
                ("+=", 14), ("-=", 10), ("*=", 24), ("/=", 6), ("%=", 0),
                ("<<=", 48), (">>=", 3), ("&=", 0), ("|=", 14)
            };

            foreach ((string op, int expected) in integerCases)
            {
                double result = RunDoubleScript(
                    "List<int> l = new List<int>() { 12, 100, 500 }; int i = 0; l[i++] " + op + " 2; return l[0] * 1000000.0 + l[1] * 1000.0 + i;");

                Assert.AreEqual(expected * 1000000.0 + 100 * 1000.0 + 1, result, 0.0, $"Operator {op}");
            }

            Assert.AreEqual(144.0 * 1000000.0 + 100 * 1000.0 + 1,
                RunDoubleScript("List<double> l = new List<double>() { 12.0, 100.0, 500.0 }; int i = 0; l[i++] ^= 2; return l[0] * 1000000.0 + l[1] * 1000.0 + i;"), 0.0);

            //Arrays
            Assert.AreEqual(15.0 * 10000.0 + 20 * 100.0 + 1,
                RunDoubleScript("int[] a = new int[3]; a[0] = 10; a[1] = 20; int i = 0; a[i++] += 5; return a[0] * 10000.0 + a[1] * 100.0 + i;"), 0.0);

            //String concatenation
            Assert.AreEqual(1.0,
                RunDoubleScript("List<string> l = new List<string>() { \"a\", \"b\" }; int i = 0; l[i++] += \"x\"; if (l[0] == \"ax\" && l[1] == \"b\" && i == 1) { return 1.0; } return 0.0;"), 0.0);

            //Boolean and, or
            Assert.AreEqual(1.0,
                RunDoubleScript("List<bool> l = new List<bool>() { true, true }; int i = 0; l[i++] &= false; if (!l[0] && l[1] && i == 1) { return 1.0; } return 0.0;"), 0.0);
            Assert.AreEqual(1.0,
                RunDoubleScript("List<bool> l = new List<bool>() { false, false }; int i = 0; l[i++] |= true; if (l[0] && !l[1] && i == 1) { return 1.0; } return 0.0;"), 0.0);

            //Increment and decrement, as a statement and as a value
            Assert.AreEqual(11.0 * 10000.0 + 20 * 100.0 + 1,
                RunDoubleScript("List<int> l = new List<int>() { 10, 20, 30 }; int i = 0; l[i++]++; return l[0] * 10000.0 + l[1] * 100.0 + i;"), 0.0);
            Assert.AreEqual(9.0 * 10000.0 + 20 * 100.0 + 1,
                RunDoubleScript("List<int> l = new List<int>() { 10, 20, 30 }; int i = 0; --l[i++]; return l[0] * 10000.0 + l[1] * 100.0 + i;"), 0.0);
            Assert.AreEqual(10.0 * 1000000.0 + 11.0 * 10000.0 + 20 * 100.0 + 1,
                RunDoubleScript("List<int> l = new List<int>() { 10, 20, 30 }; int i = 0; int v = l[i++]++; return v * 1000000.0 + l[0] * 10000.0 + l[1] * 100.0 + i;"), 0.0);
            Assert.AreEqual(11.0 * 1000000.0 + 11.0 * 10000.0 + 20 * 100.0 + 1,
                RunDoubleScript("List<int> l = new List<int>() { 10, 20, 30 }; int i = 0; int v = ++l[i++]; return v * 1000000.0 + l[0] * 10000.0 + l[1] * 100.0 + i;"), 0.0);

            //A field or property reached through a method call: the call runs once
            ClassRegistrar.TryRegisterClass(typeof(CompoundAssignmentFixture));

            Assert.AreEqual(15.0 * 100.0 + 1,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Fetch().number += 5; return f.number * 100.0 + f.fetchCount;"), 0.0);
            Assert.AreEqual(15.0 * 100.0 + 1,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Fetch().Property += 5; return f.Property * 100.0 + f.fetchCount;"), 0.0);
            Assert.AreEqual(11.0 * 100.0 + 1,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Fetch().number++; return f.number * 100.0 + f.fetchCount;"), 0.0);
            Assert.AreEqual(1.0,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Fetch().text += \"x\"; if (f.text == \"ax\" && f.fetchCount == 1) { return 1.0; } return 0.0;"), 0.0);
            Assert.AreEqual(1.0,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Fetch().flag |= true; if (f.flag && f.fetchCount == 1) { return 1.0; } return 0.0;"), 0.0);

            //The target is read once: a property getter runs once per operation
            Assert.AreEqual(1.0,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Counted += 5; double reads = f.countedReads; return reads;"), 0.0);
            Assert.AreEqual(1.0,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Counted++; double reads = f.countedReads; return reads;"), 0.0);
            Assert.AreEqual(10.0 * 100.0 + 1,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); int v = f.Counted++; return v * 100.0 + f.countedReads;"), 0.0);
            Assert.AreEqual(11.0 * 100.0 + 1,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); int v = ++f.Counted; return v * 100.0 + f.countedReads;"), 0.0);
            Assert.AreEqual(11.0,
                RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.Counted++; return f.Counted;"), 0.0);

            //Increments of the small integer types keep their type
            Assert.AreEqual(66.0, RunDoubleScript("byte b = 5; byte c = ++b; return c * 10.0 + b;"), 0.0);
            Assert.AreEqual(56.0, RunDoubleScript("byte b = 5; byte c = b++; return c * 10.0 + b;"), 0.0);
            Assert.AreEqual(44.0, RunDoubleScript("short b = 5; short c = --b; return c * 10.0 + b;"), 0.0);
            Assert.AreEqual(2.5, RunDoubleScript("double d = 1.5; double e = ++d; return e;"), 0.0);

            //A container is evaluated before its index, left to right as written
            const string newFixture = "CompoundAssignmentFixture f = new CompoundAssignmentFixture(); ";
            Assert.AreEqual(2.0 * 10.0 + 1, RunDoubleScript(newFixture + "int v = f.NextList()[f.cursor]; return v * 10.0 + f.cursor;"), 0.0);
            Assert.AreEqual(7.0 * 100.0 + 1.0 * 10.0 + 1, RunDoubleScript(newFixture + "f.NextList()[f.cursor] += 5; return f.first[1] * 100.0 + f.first[0] * 10.0 + f.cursor;"), 0.0);
            Assert.AreEqual(9.0 * 100.0 + 1.0 * 10.0 + 1, RunDoubleScript(newFixture + "f.NextList()[f.cursor] = 9; return f.first[1] * 100.0 + f.first[0] * 10.0 + f.cursor;"), 0.0);

            //A plain assignment locates its target before it evaluates the assigned value
            Assert.AreEqual(5.0 * 10000.0 + 20 * 100.0 + 1,
                RunDoubleScript("List<int> l = new List<int>() { 10, 20, 30 }; int i = 0; l[i] = i++ + 5; return l[0] * 10000.0 + l[1] * 100.0 + i;"), 0.0);
            Assert.AreEqual(1.0 * 10.0 + 2, RunDoubleScript(newFixture + "f.NextList()[f.cursor] = f.cursor++; return f.first[1] * 10.0 + f.cursor;"), 0.0);
            Assert.AreEqual(7.0, RunDoubleScript("List<int> l = new List<int>() { 10, 20 }; l[1] = 7; return l[1];"), 0.0);
            Assert.AreEqual(7.5, RunDoubleScript("List<double> l = new List<double>() { 10.0, 20.0 }; int i = 1; l[i] = 7.5; return l[1];"), 0.0);

            //A prefix increment yields the target's declared type when the host supplied a narrower value
            {
                Script script = ScriptParser.LexAndParseScript(
                    "double Run(double x) { return ++x / 2; }",
                    new FunctionSignature(
                        identifier: "Run",
                        returnType: typeof(double),
                        arguments: new ArgumentData("x", typeof(double))));

                ScriptRuntimeContext context = script.PrepareScript(new GlobalRuntimeContext());

                Assert.AreEqual(1.5, script.ExecuteFunction<double>("Run", 2_000, context, new object[] { 2 }), 0.0);
            }

            //A member of a value type is written to the variable that holds the value, also when
            //the assigned expression replaces that value
            ClassRegistrar.TryRegisterClass(typeof(ValueTypeFixture));

            const string valueTypeScript = "global ValueTypeFixture p = new ValueTypeFixture(1);\nint Reset() { p = new ValueTypeFixture(3); return 7; }\n";
            Assert.AreEqual(6.0, RunDoubleFunction(valueTypeScript + "double Run() { p.x += 5; return p.x; }"), 0.0);
            Assert.AreEqual(2.0, RunDoubleFunction(valueTypeScript + "double Run() { p.x++; return p.x; }"), 0.0);
            Assert.AreEqual(8.0, RunDoubleFunction(valueTypeScript + "double Run() { p.x += Reset(); return p.x; }"), 0.0);
            Assert.AreEqual(7.0, RunDoubleFunction(valueTypeScript + "double Run() { p.x = Reset(); return p.x; }"), 0.0);

            //Targets with nothing to evaluate behave as before
            Assert.AreEqual(15.0, RunDoubleScript("int x = 10; x += 5; return x;"), 0.0);
            Assert.AreEqual(15.0, RunDoubleScript("List<int> l = new List<int>() { 10, 20 }; l[0] += 5; return l[0];"), 0.0);
            Assert.AreEqual(25.0, RunDoubleScript("List<int> l = new List<int>() { 10, 20 }; int i = 0; l[i + 1] += 5; return l[1];"), 0.0);
        }

        /// <summary>
        /// A member of a value type is written back to wherever the value is held: a variable, an
        /// array or list element, or a member of another value.
        /// </summary>
        [Test]
        public void TestValueTypeMemberWrites()
        {
            ClassRegistrar.TryRegisterClass(typeof(ValueTypeFixture));
            ClassRegistrar.TryRegisterClass(typeof(OuterValueTypeFixture));
            ClassRegistrar.TryRegisterClass(typeof(CompoundAssignmentFixture));

            const string array = "ValueTypeFixture[] a = new ValueTypeFixture[2]; a[0] = new ValueTypeFixture(10); a[1] = new ValueTypeFixture(20); int i = 0; ";
            const string list = "List<ValueTypeFixture> l = new List<ValueTypeFixture>() { new ValueTypeFixture(10), new ValueTypeFixture(20) }; int i = 0; ";

            //Array elements
            Assert.AreEqual(7.0, RunDoubleScript(array + "a[0].x = 7; return a[0].x;"), 0.0);
            Assert.AreEqual(15.0 * 10000.0 + 20 * 100.0 + 1, RunDoubleScript(array + "a[i++].x += 5; return a[0].x * 10000.0 + a[1].x * 100.0 + i;"), 0.0);
            Assert.AreEqual(21.0, RunDoubleScript(array + "a[1].x++; return a[1].x;"), 0.0);
            Assert.AreEqual(11.0 * 100.0 + 11, RunDoubleScript(array + "int v = ++a[0].x; return v * 100.0 + a[0].x;"), 0.0);
            Assert.AreEqual(10.0 * 100.0 + 11, RunDoubleScript(array + "int v = a[0].x++; return v * 100.0 + a[0].x;"), 0.0);
            Assert.AreEqual(3.0 * 100.0 + 10, RunDoubleScript(array + "a[0].Y += 3; return a[0].Y * 100.0 + a[0].x;"), 0.0);

            //List elements
            Assert.AreEqual(7.0, RunDoubleScript(list + "l[0].x = 7; return l[0].x;"), 0.0);
            Assert.AreEqual(15.0 * 10000.0 + 20 * 100.0 + 1, RunDoubleScript(list + "l[i++].x += 5; return l[0].x * 10000.0 + l[1].x * 100.0 + i;"), 0.0);
            Assert.AreEqual(11.0 * 100.0 + 11, RunDoubleScript(list + "int v = ++l[0].x; return v * 100.0 + l[0].x;"), 0.0);
            Assert.AreEqual(4.0, RunDoubleScript(list + "l[1].Y = 4; return l[1].Y;"), 0.0);

            //A value inside another value
            Assert.AreEqual(5.0, RunDoubleScript("OuterValueTypeFixture[] o = new OuterValueTypeFixture[1]; o[0] = new OuterValueTypeFixture(1); o[0].inner.x += 4; return o[0].inner.x;"), 0.0);
            Assert.AreEqual(5.0, RunDoubleScript("OuterValueTypeFixture o = new OuterValueTypeFixture(1); o.inner.x += 4; return o.inner.x;"), 0.0);

            //Variables
            Assert.AreEqual(6.0, RunDoubleScript("ValueTypeFixture p = new ValueTypeFixture(1); p.x += 5; return p.x;"), 0.0);
            Assert.AreEqual(9.0, RunDoubleScript("ValueTypeFixture p = new ValueTypeFixture(1); p.Y = 9; return p.Y;"), 0.0);

            //A copy does not change the original
            Assert.AreEqual(10.0 * 100.0 + 7, RunDoubleScript(array + "ValueTypeFixture c = a[0]; c.x = 7; return a[0].x * 100.0 + c.x;"), 0.0);

            //Assigning a value to a second variable copies it
            Assert.AreEqual(1.0 * 10.0 + 9, RunDoubleScript("ValueTypeFixture p = new ValueTypeFixture(1); ValueTypeFixture q = p; q.x = 9; return p.x * 10.0 + q.x;"), 0.0);
            Assert.AreEqual(1.0 * 10.0 + 6, RunDoubleScript("ValueTypeFixture p = new ValueTypeFixture(1); ValueTypeFixture q = p; q.x += 5; return p.x * 10.0 + q.x;"), 0.0);
            Assert.AreEqual(1.0 * 10.0 + 9, RunDoubleScript("OuterValueTypeFixture p = new OuterValueTypeFixture(1); OuterValueTypeFixture q = p; q.inner.x = 9; return p.inner.x * 10.0 + q.inner.x;"), 0.0);
            Assert.AreEqual(10.0 * 100.0 + 7, RunDoubleScript(list + "ValueTypeFixture c = l[0]; c.x = 7; return l[0].x * 100.0 + c.x;"), 0.0);

            //A value returned by a call is held nowhere, so its members can be read but not written
            Assert.AreEqual(1.0, RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); return f.MakeValue().x;"), 0.0);
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.MakeValue().x = 5; return 0.0;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.MakeValue().x += 5; return 0.0;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("CompoundAssignmentFixture f = new CompoundAssignmentFixture(); f.MakeValue().Y++; return 0.0;"));
        }

        /// <summary>
        /// ++ and -- on a type that overloads them store the object the operator returns.
        /// </summary>
        [Test]
        public void TestOverloadedIncrementStoresResult()
        {
            ClassRegistrar.TryRegisterClass(typeof(ImmutableCounterFixture));
            ClassRegistrar.TryRegisterClass(typeof(IHaveOverloadedOperators));

            const string counter = "ImmutableCounterFixture c = new ImmutableCounterFixture(5); ";

            Assert.AreEqual(6.0, RunDoubleScript(counter + "c++; return c.val;"), 0.0);
            Assert.AreEqual(6.0, RunDoubleScript(counter + "++c; return c.val;"), 0.0);
            Assert.AreEqual(4.0, RunDoubleScript(counter + "c--; return c.val;"), 0.0);
            Assert.AreEqual(4.0, RunDoubleScript(counter + "--c; return c.val;"), 0.0);
            Assert.AreEqual(5.0 * 10.0 + 6, RunDoubleScript(counter + "ImmutableCounterFixture d = c++; return d.val * 10.0 + c.val;"), 0.0);
            Assert.AreEqual(6.0 * 10.0 + 6, RunDoubleScript(counter + "ImmutableCounterFixture d = ++c; return d.val * 10.0 + c.val;"), 0.0);
            Assert.AreEqual(4.0 * 10.0 + 4, RunDoubleScript(counter + "ImmutableCounterFixture d = --c; return d.val * 10.0 + c.val;"), 0.0);
            Assert.AreEqual(7.0, RunDoubleScript("List<ImmutableCounterFixture> l = new List<ImmutableCounterFixture>() { new ImmutableCounterFixture(6) }; l[0]++; return l[0].val;"), 0.0);

            //An operator can return null
            ClassRegistrar.TryRegisterClass(typeof(NullingIncrementFixture));
            Assert.AreEqual(1.0, RunDoubleScript("NullingIncrementFixture c = new NullingIncrementFixture(); c++; if (c == null) { return 1.0; } return 0.0;"), 0.0);
            Assert.AreEqual(1.0, RunDoubleScript("NullingIncrementFixture c = new NullingIncrementFixture(); NullingIncrementFixture d = --c; if (c == null && d == null) { return 1.0; } return 0.0;"), 0.0);

            //An operator that changes its operand in place and returns it works as before
            Assert.AreEqual(6.0, RunDoubleScript("IHaveOverloadedOperators c = new IHaveOverloadedOperators(5); c++; return c.val;"), 0.0);
            Assert.AreEqual(4.0, RunDoubleScript("IHaveOverloadedOperators c = new IHaveOverloadedOperators(5); --c; return c.val;"), 0.0);
        }

        /// <summary>
        /// ++ and -- on the small integer types wrap at the ends of their range, as the same
        /// operators do on int and as compound assignment does.
        /// </summary>
        [Test]
        public void TestSmallIntegerIncrementWraps()
        {
            Assert.AreEqual(0.0, RunDoubleScript("byte b = 255; b++; return b;"), 0.0);
            Assert.AreEqual(255.0, RunDoubleScript("byte b = 0; b--; return b;"), 0.0);
            Assert.AreEqual(0.0, RunDoubleScript("byte b = 255; byte c = ++b; return c;"), 0.0);
            Assert.AreEqual(255.0 * 1000.0 + 0, RunDoubleScript("byte b = 255; byte c = b++; return c * 1000.0 + b;"), 0.0);
            Assert.AreEqual(-128.0, RunDoubleScript("sbyte b = 127; b++; return b;"), 0.0);
            Assert.AreEqual(127.0, RunDoubleScript("sbyte b = -128; b--; return b;"), 0.0);
            Assert.AreEqual(-32768.0, RunDoubleScript("short b = 32767; b++; return b;"), 0.0);
            Assert.AreEqual(32767.0, RunDoubleScript("short b = -32768; --b; return b;"), 0.0);
            Assert.AreEqual(0.0, RunDoubleScript("ushort b = 65535; ++b; return b;"), 0.0);
            Assert.AreEqual(65535.0, RunDoubleScript("ushort b = 0; b--; return b;"), 0.0);

            //Wrapping follows the declared type when the host supplies a narrower value
            foreach (string body in new[] { "return ++x;", "x++; return x;", "int y = x++; return x + y - 255;" })
            {
                Script script = ScriptParser.LexAndParseScript(
                    "double Run(int x) { " + body + " }",
                    new FunctionSignature(
                        identifier: "Run",
                        returnType: typeof(double),
                        arguments: new ArgumentData("x", typeof(int))));

                ScriptRuntimeContext context = script.PrepareScript(new GlobalRuntimeContext());

                Assert.AreEqual(256.0, script.ExecuteFunction<double>("Run", 2_000, context, new object[] { (byte)255 }), 0.0, body);
            }

            {
                Script script = ScriptParser.LexAndParseScript(
                    "double Run(double x) { return ++x; }",
                    new FunctionSignature(
                        identifier: "Run",
                        returnType: typeof(double),
                        arguments: new ArgumentData("x", typeof(double))));

                ScriptRuntimeContext context = script.PrepareScript(new GlobalRuntimeContext());

                Assert.AreEqual(66.0, script.ExecuteFunction<double>("Run", 2_000, context, new object[] { (char)65 }), 0.0);
            }

            //Compound assignment on two bytes already wrapped
            Assert.AreEqual(0.0, RunDoubleScript("byte b = 255; byte c = 1; b += c; return b;"), 0.0);

            //int wraps as before
            Assert.AreEqual(-2147483648.0, RunDoubleScript("int b = 2147483647; b++; return b;"), 0.0);

            //Away from the ends nothing changes
            Assert.AreEqual(6.0, RunDoubleScript("byte b = 5; b++; return b;"), 0.0);
            Assert.AreEqual(4.0, RunDoubleScript("short b = 5; b--; return b;"), 0.0);
        }

        /// <summary>
        /// A switch case label can be a negative number.
        /// </summary>
        [Test]
        public void TestNegativeSwitchCaseLabels()
        {
            const string intSwitch = " switch (x) { case -1: return 10.0; case 1: return 20.0; case -2: case 2: return 30.0; default: return 40.0; } return 0.0;";

            Assert.AreEqual(10.0, RunDoubleScript("int x = -1;" + intSwitch), 0.0);
            Assert.AreEqual(20.0, RunDoubleScript("int x = 1;" + intSwitch), 0.0);
            Assert.AreEqual(30.0, RunDoubleScript("int x = -2;" + intSwitch), 0.0);
            Assert.AreEqual(30.0, RunDoubleScript("int x = 2;" + intSwitch), 0.0);
            Assert.AreEqual(40.0, RunDoubleScript("int x = 0;" + intSwitch), 0.0);

            Assert.AreEqual(10.0, RunDoubleScript("double x = -1.5; switch (x) { case -1.5: return 10.0; case 1.5: return 20.0; } return 0.0;"), 0.0);
            Assert.AreEqual(20.0, RunDoubleScript("double x = 1.5; switch (x) { case -1.5: return 10.0; case 1.5: return 20.0; } return 0.0;"), 0.0);

            //A minus sign needs a number after it, and a label is listed once
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("string x = \"a\"; switch (x) { case -\"a\": return 10.0; } return 0.0;"));
            Assert.Throws<ScriptParsingException>(() => RunDoubleScript("int x = 1; switch (x) { case -1: return 10.0; case -1: return 20.0; } return 0.0;"));
        }

        [Test]
        public void TestComparisonOperators()
        {
            ClassRegistrar.TryRegisterClass(typeof(IHaveOverloadedOperators));

            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();
            string testScript = @"
            List<bool> RunTests()
            {
	            List<bool> tests = new List<bool>();
                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(10);
	                int testInt = 10;
	                tests.Add(testValue.val == 10);
	                tests.Add(testValue == 10);
	                tests.Add(testInt == 10);
	                tests.Add(10 == testValue.val);
	                tests.Add(10 == testInt);
	                tests.Add(testValue == testInt);
	                tests.Add(testValue.val == testInt);
	                tests.Add(testInt == testValue.val);

	                tests.Add(testValue.val != 11);
	                tests.Add(testValue != 11);
	                tests.Add(testInt != 11);
	                tests.Add(11 != testValue.val);
	                tests.Add(11 != testInt);
	                tests.Add(testValue != testInt + 1);
	                tests.Add(testValue + 1 != testInt);
	                tests.Add(testValue.val != testInt + 1);
	                tests.Add(testInt + 1 != testValue.val);

	                tests.Add(testValue.val < 11);
	                tests.Add(testValue < 11);
	                tests.Add(testInt < 11);
	                tests.Add(testValue < testInt + 1);
	                tests.Add(testValue.val < testInt + 1);

	                tests.Add(testValue.val <= 10);
	                tests.Add(testValue <= 10);
	                tests.Add(testInt <= 10);
	                tests.Add(testValue <= testInt);
	                tests.Add(testValue.val <= testInt);

	                tests.Add(testValue.val <= 11);
	                tests.Add(testValue <= 11);
	                tests.Add(testInt <= 11);
	                tests.Add(testValue <= testInt + 1);
	                tests.Add(testValue.val <= testInt + 1);

	                tests.Add(testValue.val > 9);
	                tests.Add(testValue > 9);
	                tests.Add(testInt > 9);
	                tests.Add(testValue > testInt - 1);
	                tests.Add(testValue.val > testInt - 1);

	                tests.Add(testValue.val >= 10);
	                tests.Add(testValue >= 10);
	                tests.Add(testInt >= 10);
	                tests.Add(testValue >= testInt);
	                tests.Add(testValue.val >= testInt);

	                tests.Add(testValue.val >= 9);
	                tests.Add(testValue >= 9);
	                tests.Add(testInt >= 9);
	                tests.Add(testValue >= testInt - 1);
	                tests.Add(testValue.val >= testInt - 1);

                    {
                        int nine = 9;
                        int ten = 10;
                        int eleven = 11;
                        double d = 10.0;

                        tests.Add(d == 10.0);
                        tests.Add(d != 9.0);
                        tests.Add(d == 10);
                        tests.Add(d != 9);
                        tests.Add(d == ten);
                        tests.Add(d != nine);
                        tests.Add(d != eleven);

                        tests.Add(d > 9);
                        tests.Add(d >= 9);
                        tests.Add(d > 9.0);
                        tests.Add(d >= 9.0);
                        tests.Add(d > 9.0f);
                        tests.Add(d >= 9.0f);
                        tests.Add(d > nine);
                        tests.Add(d >= nine);

                        tests.Add(d < 11);
                        tests.Add(d <= 11);
                        tests.Add(d < 11.0);
                        tests.Add(d <= 11.0);
                        tests.Add(d < 11.0f);
                        tests.Add(d <= 11.0f);
                        tests.Add(d < eleven);
                        tests.Add(d <= eleven);

                        tests.Add(d == 10.0);
                        tests.Add(d != 9.0);
                        tests.Add(d == 10);
                        tests.Add(d != 9);
                        tests.Add(d == ten);
                        tests.Add(d != nine);
                        tests.Add(d != eleven);

                        tests.Add(d > 9);
                        tests.Add(d >= 9);
                        tests.Add(d > 9.0);
                        tests.Add(d >= 9.0);
                        tests.Add(d > 9.0f);
                        tests.Add(d >= 9.0f);
                        tests.Add(d > nine);
                        tests.Add(d >= nine);

                        tests.Add(ten < 11.0);
                        tests.Add(ten <= 11.0);
                        tests.Add(ten > 9.9);
                        tests.Add(ten >= 9.9);
                    }
                }

	            return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} TestComparisonOperators tests");
        }

        [Test]
        public void TestUnaryOperators()
        {
            ClassRegistrar.TryRegisterClass(typeof(IHaveOverloadedOperators));

            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();
            string testScript = @"
            List<bool> RunTests()
            {
	            List<bool> tests = new List<bool>();
                {
	                IHaveOverloadedOperators testValue = new IHaveOverloadedOperators(10);
	                int testInt = 10;
	                tests.Add(testInt == 10);
	                tests.Add(testValue.val == 10);
	                tests.Add(testValue == 10);

                    IHaveOverloadedOperators testValueNeg = -testValue;
	                int testIntNeg = -testInt;
	                tests.Add(testIntNeg == -10);
	                tests.Add(testValueNeg.val == -10);
	                tests.Add(testValueNeg == -10);

                    IHaveOverloadedOperators testValueBNeg = ~testValue;
	                int testIntBNeg = ~testInt;
	                tests.Add(testIntBNeg == -11);
	                tests.Add(testValueBNeg.val == -11);
	                tests.Add(testValueBNeg == -11);

                    testInt--;
                    testValue--;
	                tests.Add(testInt == 9);
	                tests.Add(testValue.val == 9);
	                tests.Add(testValue == 9);

                    testInt++;
                    testValue++;
	                tests.Add(testInt == 10);
	                tests.Add(testValue.val == 10);
	                tests.Add(testValue == 10);
                }

	            return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} TestUnaryOperators tests");
        }

        [Test]
        public void TestCasting()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();
            string testScript = @"
            List<bool> RunTests()
            {
	            List<bool> tests = new List<bool>();
                {
	                double testDouble = 10.6;
	                tests.Add((int)testDouble == 10);
	                tests.Add((float)testDouble == 10.6f);
	                tests.Add((short)testDouble == 10);
                    tests.Add((byte)testDouble == 10);
                    tests.Add((ulong)testDouble == 10ul);
                }

	            return tests;
            }";

            Script script;

            try
            {
                script = ScriptParser.LexAndParseScript(testScript,
                    new FunctionSignature(
                        identifier: "RunTests",
                        returnType: typeof(List<bool>)));
            }
            catch (ScriptParsingException parseEx)
            {
                throw new Exception(
                    message: $"Parsing exception on Line {parseEx.line}, Column {parseEx.column}: {parseEx.Message}",
                    innerException: parseEx);
            }

            ScriptRuntimeContext context = script.PrepareScript(globalContext);

            List<bool> tests = script.ExecuteFunction<List<bool>>("RunTests", context);

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} TestUnaryOperators tests");
        }

        [Test]
        public void TestEnumOperators()
        {
            GlobalRuntimeContext globalContext = new GlobalRuntimeContext();

            ClassRegistrar.TryRegisterClass<Audio.AudioChannel>();

            const string TestEnumsScript = @"
            List<bool> TestEnums()
            {
                List<bool> tests = new List<bool>();

                AudioChannel left = AudioChannel.Left;
                AudioChannel right = AudioChannel.Right;

                tests.Add(left == AudioChannel.Left);
                tests.Add(left != AudioChannel.Right);
                tests.Add(right == AudioChannel.Right);
                tests.Add(AudioChannel.Left < AudioChannel.Both);

                AudioChannel incr = left + 1;
                tests.Add(incr == AudioChannel.Right);

                AudioChannel decr = right - 1;
                tests.Add(decr == AudioChannel.Left);

                left += 1;
                tests.Add(left == AudioChannel.Right);

                right -= 1;
                tests.Add(right == AudioChannel.Left);

                left = AudioChannel.Left;
                left++;
                tests.Add(left == AudioChannel.Right);

                right = AudioChannel.Right;
                right--;
                tests.Add(right == AudioChannel.Left);

                AudioChannel casted = (AudioChannel)1;
                tests.Add(casted == AudioChannel.Right);

                AudioChannel casted2 = (AudioChannel)1.7;
                tests.Add(casted == AudioChannel.Right);

                int rightVal = (int)AudioChannel.Right;
                tests.Add(rightVal == 1);

                return tests;
            }";

            Script newScript = ScriptParser.LexAndParseScript(
                script: TestEnumsScript,
                new FunctionSignature("TestEnums", typeof(List<bool>)));

            ScriptRuntimeContext scriptContext = newScript.PrepareScript(globalContext);

            List<bool> tests = newScript.ExecuteFunction<List<bool>>("TestEnums", 2_000, scriptContext, Array.Empty<object>());

            for (int i = 0; i < tests.Count; i++)
            {
                Debug.Assert(tests[i], $"Failed test {i}");
            }

            Debug.Log($"Ran {tests.Count} TestEnums tests");
        }
    }
}
