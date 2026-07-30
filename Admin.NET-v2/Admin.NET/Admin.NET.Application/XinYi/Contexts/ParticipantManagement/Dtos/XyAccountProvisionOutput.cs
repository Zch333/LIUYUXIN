namespace Admin.NET.Application;

/// <summary>
/// 账号开通结果输出 DTO。
/// 返回每个成功创建的账号的基本信息、初始密码和状态。
/// 导入者需要将初始密码线下分发给学生。
/// </summary>
public class XyAccountProvisionOutput
{
    /// <summary>在导入列表中的行号</summary>
    public int RowNo { get; set; }
    /// <summary>登录账号名</summary>
    public string Account { get; set; }
    /// <summary>学生真实姓名</summary>
    public string RealName { get; set; }
    /// <summary>创建的 SysUser 表 Id</summary>
    public long UserId { get; set; }
    /// <summary>创建的 XyParticipant 表 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>生成的被试编号</summary>
    public string ParticipantNo { get; set; }
    /// <summary>
    /// 初始密码（明文）。
    /// 🔒 注意：此密码仅在此刻返回一次，系统不会以其他方式存储明文密码。
    /// 导入者应线下分发给学生，并提醒学生首次登录后修改密码。
    /// </summary>
    public string InitialPassword { get; set; }
    /// <summary>状态说明，如"开通成功"</summary>
    public string Status { get; set; }
}
