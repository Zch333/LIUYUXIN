namespace Admin.NET.Application;

// ============================================================================
// 学生端数据访问策略（Functional Core）—— ADR-01
// 纯函数：无 DB / HTTP / 过滤器副作用。
// 外壳约定：C 端查询一律 ClearFilter，再用本策略校验业务键。
// ============================================================================

/// <summary>
/// 数据访问决策结果（DenyCode 稳定可测）。
/// </summary>
public sealed record XyClientAccessDecision(
    bool Allowed,
    string DenyCode,
    string DenyMessage);

/// <summary>
/// 学生端数据访问纯函数策略（ADR-01）。
/// <list type="bullet">
/// <item>C 端查询必须 ClearFilter（Self/CreateUserId 会误伤种子与配置）。</item>
/// <item>身份键 = UserId；行为数据键 = ParticipantId。</item>
/// </list>
/// </summary>
public static class XyClientDataAccess
{
    /// <summary>C 端 SqlSugar 查询一律 ClearFilter 后再加业务 Where。</summary>
    public const bool ClientQueriesMustClearFilter = true;

    public const string DenyNoParticipant = "CLIENT_NO_PARTICIPANT";
    public const string DenyNotOwner = "CLIENT_NOT_OWNER";
    public const string DenyInvalidIds = "CLIENT_INVALID_IDS";

    /// <summary>当前登录用户是否「拥有」该被试档案（UserId 绑定）。</summary>
    public static XyClientAccessDecision DecideParticipantOwnership(long currentUserId, long participantUserId)
    {
        if (currentUserId <= 0 || participantUserId <= 0)
            return Denied(DenyInvalidIds, "账号或被试身份无效");

        if (currentUserId != participantUserId)
            return Denied(DenyNotOwner, "不能访问其他被试的档案");

        return Allowed();
    }

    /// <summary>行为数据（Session/答卷等）是否属于当前被试。</summary>
    public static XyClientAccessDecision DecideOwnBehavioralData(
        long currentUserId,
        long currentParticipantId,
        long dataParticipantId,
        long dataOwnerUserId = 0)
    {
        if (currentUserId <= 0 || currentParticipantId <= 0 || dataParticipantId <= 0)
            return Denied(DenyInvalidIds, "数据归属参数无效");

        if (dataParticipantId != currentParticipantId)
            return Denied(DenyNotOwner, "不能访问其他被试的训练或测评数据");

        if (dataOwnerUserId > 0 && dataOwnerUserId != currentUserId)
            return Denied(DenyNotOwner, "不能访问其他账号的训练或测评数据");

        return Allowed();
    }

    /// <summary>
    /// 从候选被试列表中选出当前用户的唯一档案（0 条 / 多条均失败）。
    /// 调用方应已按 UserId 过滤；本方法再做集合级不变量校验。
    /// </summary>
    public static XyClientAccessDecision DecideSelectParticipant(
        long currentUserId,
        IReadOnlyList<(long ParticipantId, long UserId)> candidates)
    {
        if (currentUserId <= 0)
            return Denied(DenyInvalidIds, "账号身份无效");

        var owned = (candidates ?? [])
            .Where(u => u.UserId == currentUserId && u.ParticipantId > 0)
            .ToList();

        if (owned.Count == 0)
            return Denied(DenyNoParticipant, "当前账号未关联心忆轻训被试档案，请联系管理员分配账号");

        if (owned.Count > 1)
            return Denied(DenyInvalidIds, "当前账号关联了多个被试档案，请联系管理员处理");

        return Allowed();
    }

    /// <summary>
    /// 蓝军：模拟「学生 A 持有学生 B 的 session.ParticipantId」是否被拒。
    /// </summary>
    public static bool WouldRejectCrossParticipantSession(
        long attackerUserId,
        long attackerParticipantId,
        long victimSessionParticipantId) =>
        !DecideOwnBehavioralData(attackerUserId, attackerParticipantId, victimSessionParticipantId).Allowed;

    private static XyClientAccessDecision Allowed() =>
        new(true, string.Empty, string.Empty);

    private static XyClientAccessDecision Denied(string code, string message) =>
        new(false, code, message);
}
