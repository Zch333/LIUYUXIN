using System.Collections.Frozen;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训合规审批状态机（Functional Core，纯函数）。
// 修复审阅报告 P1-3：审批状态转换必须收敛为唯一合法迁移表，禁止
// Completed->Approved / Rejected->Approved / Processing->Rejected 等
// 反向写状态导致的重复执行、孤儿文件与重复审计。
//
// 应用层契约：所有状态转换必须以"旧状态条件 CAS 更新"落库：
//   UPDATE ... SET Status=@to WHERE Id=@id AND Status=@from
// 受影响行数 != 1 即说明状态已被并发审批/执行改变，必须 Fail Fast，
// 严禁先读后写（Read-Modify-Write）竞态下重复审批。
// ============================================================================

/// <summary>
/// 导出任务与数据申请的合规审批状态机。
/// 仅包含无副作用的转换判定与目标状态解析，数据库 CAS 由应用层执行。
/// </summary>
public static class XyReviewStateMachine
{
    /// <summary>
    /// 导出任务合法转换表（审阅报告 P1-3 建议集中管理）。
    /// Pending→Approved/Rejected：合规审批动作；
    /// Approved→Processing：Worker 原子领取（含过期租约重领）；
    /// Processing→Completed：生成完成；
    /// Processing→Approved：生成失败且未达重试上限，重新排队；
    /// Processing→Closed：生成失败达到重试上限（死信/永久失败）。
    /// 注：Completed 的过期归档仅清理物理文件（FileUrl 置空），状态不变。
    /// </summary>
    private static readonly FrozenSet<(XyReviewStatusEnum From, XyReviewStatusEnum To)> ExportJobTransitions = new (XyReviewStatusEnum, XyReviewStatusEnum)[]
    {
        (XyReviewStatusEnum.Pending, XyReviewStatusEnum.Approved),
        (XyReviewStatusEnum.Pending, XyReviewStatusEnum.Rejected),
        (XyReviewStatusEnum.Approved, XyReviewStatusEnum.Processing),
        (XyReviewStatusEnum.Processing, XyReviewStatusEnum.Completed),
        (XyReviewStatusEnum.Processing, XyReviewStatusEnum.Approved),
        (XyReviewStatusEnum.Processing, XyReviewStatusEnum.Closed),
    }.ToFrozenSet();

    /// <summary>
    /// 数据申请合法转换表。
    /// Pending→Processing/Rejected：合规审批动作（通过即进入执行）；
    /// Processing→Completed：删除/退出动作或个人数据导出成功完成；
    /// Processing→Closed：个人数据导出达到重试上限，流程以失败终态关闭。
    /// </summary>
    private static readonly FrozenSet<(XyReviewStatusEnum From, XyReviewStatusEnum To)> DataRequestTransitions = new (XyReviewStatusEnum, XyReviewStatusEnum)[]
    {
        (XyReviewStatusEnum.Pending, XyReviewStatusEnum.Processing),
        (XyReviewStatusEnum.Pending, XyReviewStatusEnum.Rejected),
        (XyReviewStatusEnum.Processing, XyReviewStatusEnum.Completed),
        (XyReviewStatusEnum.Processing, XyReviewStatusEnum.Closed),
    }.ToFrozenSet();

    /// <summary>判定导出任务状态转换是否合法。</summary>
    public static bool CanTransitExportJob(XyReviewStatusEnum from, XyReviewStatusEnum to)
        => ExportJobTransitions.Contains((from, to));

    /// <summary>判定数据申请状态转换是否合法。</summary>
    public static bool CanTransitDataRequest(XyReviewStatusEnum from, XyReviewStatusEnum to)
        => DataRequestTransitions.Contains((from, to));

    /// <summary>导出审批动作目标状态：通过→Approved（排队待 Worker 领取），拒绝→Rejected。</summary>
    public static XyReviewStatusEnum ResolveExportApprovalTarget(bool approved)
        => approved ? XyReviewStatusEnum.Approved : XyReviewStatusEnum.Rejected;

    /// <summary>数据申请审批动作目标状态：通过→Processing（进入执行），拒绝→Rejected。</summary>
    public static XyReviewStatusEnum ResolveDataRequestApprovalTarget(bool approved)
        => approved ? XyReviewStatusEnum.Processing : XyReviewStatusEnum.Rejected;

    /// <summary>
    /// 仅 Pending 允许审批。用于服务层在 CAS 前给出友好提示；
    /// 并发场景下的最终防线仍是数据库条件更新，禁止仅依赖本判定。
    /// </summary>
    public static bool IsApprovable(XyReviewStatusEnum current)
        => current == XyReviewStatusEnum.Pending;
}
