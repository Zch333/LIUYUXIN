using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 合规审批状态机单元测试。
/// 锁定审阅报告 P1-3 修复：审批转换必须收敛为唯一合法迁移表，
/// Completed→Approved / Rejected→Approved / Processing→Rejected 等反向写状态必须被拒绝。
/// </summary>
public class XyReviewStateMachineTests
{
    [Theory]
    [InlineData(XyReviewStatusEnum.Pending, XyReviewStatusEnum.Approved, true)]
    [InlineData(XyReviewStatusEnum.Pending, XyReviewStatusEnum.Rejected, true)]
    [InlineData(XyReviewStatusEnum.Approved, XyReviewStatusEnum.Processing, true)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Completed, true)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Approved, true)] // 失败重排队
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Closed, true)] // 死信
    // 审阅报告 P1-3 列出的非法回退/重复执行路径，必须全部非法
    [InlineData(XyReviewStatusEnum.Completed, XyReviewStatusEnum.Approved, false)]
    [InlineData(XyReviewStatusEnum.Rejected, XyReviewStatusEnum.Approved, false)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Rejected, false)]
    [InlineData(XyReviewStatusEnum.Completed, XyReviewStatusEnum.Rejected, false)]
    [InlineData(XyReviewStatusEnum.Closed, XyReviewStatusEnum.Approved, false)]
    [InlineData(XyReviewStatusEnum.Approved, XyReviewStatusEnum.Completed, false)] // 跳过 Processing
    [InlineData(XyReviewStatusEnum.Pending, XyReviewStatusEnum.Completed, false)]
    [InlineData(XyReviewStatusEnum.Completed, XyReviewStatusEnum.Processing, false)]
    public void CanTransitExportJob_MatchesLegalTable(XyReviewStatusEnum from, XyReviewStatusEnum to, bool expected)
    {
        Assert.Equal(expected, XyReviewStateMachine.CanTransitExportJob(from, to));
    }

    [Theory]
    [InlineData(XyReviewStatusEnum.Pending, XyReviewStatusEnum.Processing, true)] // 审批通过即进入执行
    [InlineData(XyReviewStatusEnum.Pending, XyReviewStatusEnum.Rejected, true)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Completed, true)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Closed, true)] // 导出死信关闭来源申请
    // 非法：重复审批/回退/重复执行副作用
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Processing, false)]
    [InlineData(XyReviewStatusEnum.Completed, XyReviewStatusEnum.Processing, false)] // 删除动作不得再执行一次
    [InlineData(XyReviewStatusEnum.Rejected, XyReviewStatusEnum.Processing, false)]
    [InlineData(XyReviewStatusEnum.Completed, XyReviewStatusEnum.Rejected, false)]
    [InlineData(XyReviewStatusEnum.Pending, XyReviewStatusEnum.Completed, false)]
    public void CanTransitDataRequest_MatchesLegalTable(XyReviewStatusEnum from, XyReviewStatusEnum to, bool expected)
    {
        Assert.Equal(expected, XyReviewStateMachine.CanTransitDataRequest(from, to));
    }

    [Theory]
    [InlineData(true, XyReviewStatusEnum.Approved)]
    [InlineData(false, XyReviewStatusEnum.Rejected)]
    public void ResolveExportApprovalTarget_MapsDecision(bool approved, XyReviewStatusEnum expected)
    {
        Assert.Equal(expected, XyReviewStateMachine.ResolveExportApprovalTarget(approved));
    }

    [Theory]
    [InlineData(true, XyReviewStatusEnum.Processing)]
    [InlineData(false, XyReviewStatusEnum.Rejected)]
    public void ResolveDataRequestApprovalTarget_MapsDecision(bool approved, XyReviewStatusEnum expected)
    {
        Assert.Equal(expected, XyReviewStateMachine.ResolveDataRequestApprovalTarget(approved));
    }

    [Theory]
    [InlineData(XyReviewStatusEnum.Pending, true)]
    [InlineData(XyReviewStatusEnum.Approved, false)]
    [InlineData(XyReviewStatusEnum.Rejected, false)]
    [InlineData(XyReviewStatusEnum.Processing, false)]
    [InlineData(XyReviewStatusEnum.Completed, false)]
    [InlineData(XyReviewStatusEnum.Closed, false)]
    public void IsApprovable_OnlyPending(XyReviewStatusEnum current, bool expected)
    {
        Assert.Equal(expected, XyReviewStateMachine.IsApprovable(current));
    }
}
