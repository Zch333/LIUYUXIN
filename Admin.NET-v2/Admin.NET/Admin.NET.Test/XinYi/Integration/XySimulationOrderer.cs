using Xunit.Sdk;
using Xunit.v3;

namespace Admin.NET.Test.XinYi.Integration;

/// <summary>
/// 仿真用例执行顺序声明：数值越小越先执行，未标注的用例排在最后。
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class XySimulationOrderAttribute(int order) : Attribute
{
    public int Order { get; } = order;
}

/// <summary>
/// 让共享同一试点库的仿真用例按显式顺序执行。
/// xUnit 默认按环境相关的唯一 Id 排序，不同机器上顺序不同；深度用例会留下进行中的数据申请与撤回同意的被试，
/// 若先于主流程执行会让主流程的数据申请 / 锁库 / 导出步骤级联失败。
/// </summary>
public sealed class XySimulationOrderer : ITestCaseOrderer
{
    public IReadOnlyCollection<TTestCase> OrderTestCases<TTestCase>(IReadOnlyCollection<TTestCase> testCases)
        where TTestCase : notnull, ITestCase =>
        [.. testCases.OrderBy(t => ResolveOrder(t)).ThenBy(t => t.TestCaseDisplayName, StringComparer.Ordinal)];

    private static int ResolveOrder(ITestCase testCase)
    {
        var method = (testCase as IXunitTestCase)?.TestMethod.Method;
        var attr = method?.GetCustomAttributes(typeof(XySimulationOrderAttribute), false)
            .OfType<XySimulationOrderAttribute>()
            .FirstOrDefault();
        return attr?.Order ?? int.MaxValue;
    }
}
