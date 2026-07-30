namespace Admin.NET.Application;

/// <summary>
/// 学生端"我的"个人信息输出 DTO。
/// 聚合当前登录账户的系统信息（UserId、Account、RealName）和与之关联的心忆轻训被试档案。
/// 📘 语法：DTO 使用 public class（非 record），以便向后兼容和属性可变性。
/// </summary>
public class XyClientMeOutput
{
    /// <summary>系统用户 Id</summary>
    public long UserId { get; set; }
    /// <summary>系统登录账号（通常是学号/工号）</summary>
    public string Account { get; set; }
    /// <summary>真实姓名</summary>
    public string RealName { get; set; }
    /// <summary>心忆轻训被试档案（包含年级、班级、研究分组等信息）</summary>
    public XyParticipantOutput Participant { get; set; }
}