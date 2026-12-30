using System.Reflection;
using Avalonia.Headless;
using Avalonia.Threading;
using Xunit.Sdk;
using Xunit.v3;

namespace EsUtil.Feature.TextRecognition.AvaloniaUI.Tests;

/// <summary>xUnit v3のテスト本体をAvaloniaヘッドレスのUIスレッドへ送るテストフレームワーク。</summary>
public sealed class AvaloniaTestFramework : XunitTestFramework
{
    /// <summary>Avaloniaヘッドレス用のテストフレームワークを初期化する。</summary>
    public AvaloniaTestFramework()
        : base("Avalonia Headless xUnit v3")
    {
    }

    /// <summary>Avaloniaヘッドレス用のテストエグゼキュータを作成する。</summary>
    /// <param name="assembly">テストアセンブリ。</param>
    /// <returns>テストエグゼキュータ。</returns>
    protected override ITestFrameworkExecutor CreateExecutor(Assembly assembly)
    {
        var testAssembly = new XunitTestAssembly(
            assembly,
            null,
            assembly.GetName().Name,
            assembly.Location,
            AppContext.TargetFrameworkName,
            assembly.GetName().Name,
            assembly.GetName().Version);
        return new AvaloniaTestFrameworkExecutor(testAssembly);
    }
}

#pragma warning disable IDE0290
internal sealed class AvaloniaTestFrameworkExecutor : XunitTestFrameworkExecutor
{
    private readonly IXunitTestAssembly _testAssembly;

    public AvaloniaTestFrameworkExecutor(IXunitTestAssembly testAssembly)
        : base(testAssembly)
    {
        _testAssembly = testAssembly;
    }

    public override async ValueTask RunTestCases(
        IReadOnlyCollection<IXunitTestCase> testCases,
        IMessageSink executionMessageSink,
        ITestFrameworkExecutionOptions executionOptions,
        CancellationToken cancellationToken)
    {
        var runner = new AvaloniaTestAssemblyRunner();
        await runner.Run(_testAssembly, testCases, executionMessageSink, executionOptions, cancellationToken);
    }
}
#pragma warning restore IDE0290

internal sealed class AvaloniaTestAssemblyRunner : XunitTestAssemblyRunner
{
    protected override async ValueTask<bool> OnTestAssemblyStarting(XunitTestAssemblyRunnerContext context)
    {
        await AvaloniaTestSession.InitializeAsync(context.TestAssembly.Assembly, context.CancellationTokenSource.Token);
        return await base.OnTestAssemblyStarting(context);
    }

    protected override async ValueTask<bool> OnTestAssemblyFinished(XunitTestAssemblyRunnerContext context, RunSummary summary)
    {
        await AvaloniaTestSession.DisposeAsync();
        return await base.OnTestAssemblyFinished(context, summary);
    }

    protected override async ValueTask<RunSummary> RunTestCollection(
        XunitTestAssemblyRunnerContext context,
        IXunitTestCollection collection,
        IReadOnlyCollection<IXunitTestCase> cases)
    {
        var fixtureMappings = new FixtureMappingManager(
            collection.CollectionDefinition?.FullName ?? "AvaloniaHeadless",
            context.AssemblyFixtureMappings);
        var runner = new AvaloniaTestCollectionRunner();
        return await runner.Run(
            collection,
            cases,
            context.ExplicitOption,
            context.MessageBus,
            context.Aggregator,
            context.CancellationTokenSource,
            context.ParallelMode,
            context.Scheduler,
            fixtureMappings);
    }
}

internal sealed class AvaloniaTestCollectionRunner : XunitTestCollectionRunner
{
    protected override async ValueTask<RunSummary> RunTestClass(
        XunitTestCollectionRunnerContext context,
        IXunitTestClass? testClass,
        IReadOnlyCollection<IXunitTestCase> cases)
    {
        if (testClass is null)
        {
            return await base.RunTestClass(context, testClass, cases);
        }

        var runner = new AvaloniaTestClassRunner();
        return await runner.Run(
            testClass,
            cases,
            context.ExplicitOption,
            context.MessageBus,
            context.Aggregator,
            context.CancellationTokenSource,
            context.ParallelMode,
            context.Scheduler,
            context.CollectionFixtureMappings);
    }
}

internal sealed class AvaloniaTestClassRunner : XunitTestClassRunner
{
    protected override async ValueTask<RunSummary> RunTestMethods(
        XunitTestClassRunnerContext context,
        Exception? exception)
    {
        if (exception is not null)
        {
            return await base.RunTestMethods(context, exception);
        }

        var summary = new RunSummary();
        foreach (var methodGroup in context.TestCases
                     .GroupBy(testCase => testCase.TestMethod))
        {
            var runner = new AvaloniaTestMethodRunner();
            summary.Aggregate(await runner.Run(
                methodGroup.Key,
                [.. methodGroup],
                context.ExplicitOption,
                context.MessageBus,
                context.Aggregator,
                context.CancellationTokenSource,
                context.ParallelMode,
                context.Scheduler,
                context.ConstructorArguments ?? [],
                context.ClassFixtureMappings));
        }

        return summary;
    }
}

internal sealed class AvaloniaTestMethodRunner : XunitTestMethodRunner
{
    protected override async ValueTask<RunSummary> RunTestCase(
        XunitTestMethodRunnerContext context,
        IXunitTestCase testCase)
    {
        var tests = await testCase.CreateTests();
        var runner = new AvaloniaTestCaseRunner();
        return await runner.Run(
            testCase,
            tests,
            context.MessageBus,
            context.Aggregator,
            context.CancellationTokenSource,
            context.ParallelMode,
            context.Scheduler,
            testCase.TestMethodName,
            testCase.SkipReason,
            context.ExplicitOption,
            context.ConstructorArguments,
            context.MethodFixtureMappings);
    }
}

internal sealed class AvaloniaTestCaseRunner : XunitTestCaseRunner
{
    protected override async ValueTask<RunSummary> RunTest(
        XunitTestCaseRunnerContext context,
        IXunitTest test)
    {
        var runner = new AvaloniaTestRunner();
        return await runner.Run(
            test,
            context.MessageBus,
            context.ConstructorArguments,
            context.ExplicitOption,
            context.Aggregator,
            context.CancellationTokenSource,
            context.ParallelMode,
            context.Scheduler,
            context.BeforeAfterTestAttributes,
            context.CaseFixtureMappings);
    }
}

internal sealed class AvaloniaTestRunner : XunitTestRunner
{
    protected override async ValueTask<TimeSpan> InvokeTest(XunitTestRunnerContext context, object? testClassInstance)
    {
        var session = AvaloniaTestSession.Session;
        if (session is null)
        {
            return await base.InvokeTest(context, testClassInstance);
        }

        return await session.Dispatch(
            async () =>
            {
                AvaloniaSynchronizationContext.InstallIfNeeded();
                return await base.InvokeTest(context, testClassInstance);
            },
            context.CancellationTokenSource.Token);
    }
}

internal static class AvaloniaTestSession
{
    private static HeadlessUnitTestSession? s_session;

    public static HeadlessUnitTestSession? Session => s_session;

    public static async ValueTask InitializeAsync(Assembly assembly, CancellationToken cancellationToken)
    {
        s_session = HeadlessUnitTestSession.GetOrStartForAssembly(assembly);
        await s_session.Dispatch(
            () => AvaloniaSynchronizationContext.InstallIfNeeded(),
            cancellationToken);
    }

    public static async ValueTask DisposeAsync()
    {
        if (s_session is not null)
        {
            await s_session.DisposeAsync();
            s_session = null;
        }
    }
}
