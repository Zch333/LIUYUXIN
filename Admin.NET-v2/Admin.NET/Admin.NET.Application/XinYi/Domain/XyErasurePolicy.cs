namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训个人数据擦除逐表策略（Functional Core，纯函数）。
// 修复审阅报告 P1-2："删除申请"必须明确定义为"撤回直接身份绑定并保留
// 去标识化科研记录"，而不是暗示完整物理删除。
//
// 规范依据 docs/plan/13-data-rights.md：数据删除采用冻结/匿名化而非物理删除
// （追加型表 Trial/审计不可物理删除）；退出停训不删历史锁库数据。
//
// 三种业务操作的语义边界：
//   WithdrawConsent  → RequestType=Withdraw：撤回同意 + 退出研究 + 停用训练计划；
//   DeactivateAccount→ Withdraw 动作的账号侧效果（SysUser 禁用）；
//   ErasePersonalData→ RequestType=Delete：按下表逐表策略擦除/匿名保留/最小化保留。
// ============================================================================

/// <summary>逐表擦除策略分类。</summary>
public enum XyErasureStrategy
{
    /// <summary>直接标识符擦除：置空/替换为匿名码，列级不可逆。</summary>
    Erase = 0,

    /// <summary>科研结果匿名保留：仅经 ParticipantId 关联，身份解绑后不构成可识别性。</summary>
    RetainAnonymized = 1,

    /// <summary>法定/审计最小化保留：签署链、审计、下载日志按留存义务保留。</summary>
    RetainMinimal = 2
}

/// <summary>
/// 个人数据擦除的逐表策略目录。
/// 作为"删除=去标识化"语义的单一事实来源，供应用层执行与单元测试断言覆盖。
/// </summary>
public static class XyErasurePolicy
{
    /// <summary>
    /// 逐表策略表。
    /// 直接标识符所在表 Erase；科研结果数据 RetainAnonymized；法定/审计记录 RetainMinimal。
    /// 量表 Feedback 为系统生成非诊断化文案，不含被试自由文本，随科研结果匿名保留。
    /// </summary>
    public static IReadOnlyDictionary<string, XyErasureStrategy> TableStrategies { get; } =
        new Dictionary<string, XyErasureStrategy>(StringComparer.Ordinal)
        {
            // 直接标识符擦除
            ["xy_participant"] = XyErasureStrategy.Erase,       // UserId/ParticipantNo/ demographics/SchoolId/ClassId 清除
            ["sys_user"] = XyErasureStrategy.Erase,             // 账号姓名/手机/邮箱/证件匿名化 + 禁用
            ["xy_guardian_consent"] = XyErasureStrategy.Erase,  // 监护人姓名/授权文件引用清除，状态撤回
            ["xy_training_plan"] = XyErasureStrategy.Erase,     // 训练计划停用（运行期配置清除）

            // 科研结果匿名保留（身份解绑后仅余匿名 ParticipantId 串联）
            ["xy_training_session"] = XyErasureStrategy.RetainAnonymized,
            ["xy_training_trial"] = XyErasureStrategy.RetainAnonymized,
            ["xy_scale_response"] = XyErasureStrategy.RetainAnonymized,
            ["xy_scale_answer"] = XyErasureStrategy.RetainAnonymized,
            ["xy_risk_alert"] = XyErasureStrategy.RetainAnonymized,
            ["xy_point_ledger"] = XyErasureStrategy.RetainAnonymized,

            // 法定/审计最小化保留
            ["xy_consent_record"] = XyErasureStrategy.RetainMinimal,       // 知情同意签署链（法定证据）
            ["xy_audit_event"] = XyErasureStrategy.RetainMinimal,          // 追加型审计
            ["xy_export_download_log"] = XyErasureStrategy.RetainMinimal,  // 下载审计
            ["xy_data_request"] = XyErasureStrategy.RetainMinimal,         // 主权请求处理记录
        };

    /// <summary>
    /// 删除申请完成时的诚实审计措辞：明确"去标识化"而非"物理删除"，
    /// 不暗示已清除全部数据关系链（科研记录按伦理/留存规则匿名保留）。
    /// </summary>
    public static string BuildDeletionAuditSummary(long requestId, string? remark)
        => $"个人数据删除申请已完成去标识化：撤回直接身份绑定，按逐表策略保留去标识化科研记录与最小化法定/审计记录：RequestId={requestId}, Remark={remark}";
}
