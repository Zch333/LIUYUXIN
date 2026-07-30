namespace Admin.NET.Application;

/// <summary>
/// 管理端量表列表输出 DTO。
/// 供管理员查看心理筛查量表的概要信息。
/// </summary>
public class XyAdminScaleOutput
{
    public long Id { get; set; }
    /// <summary>量表名称，如"广泛性焦虑量表（GAD-7）"</summary>
    public string Name { get; set; }
    /// <summary>量表编码，如"GAD-7""CES-D"，用于系统内部标识</summary>
    public string Code { get; set; }
    /// <summary>量表版本号，如"v1.0""v2.1"，版本迭代时递增</summary>
    public string Version { get; set; }
    /// <summary>是否启用，禁用后的量表不出现在测评任务中</summary>
    public bool IsEnabled { get; set; }
    /// <summary>该量表包含的题目总数（动态统计，非持久化字段）</summary>
    public int QuestionCount { get; set; }
    public DateTime CreateTime { get; set; }
}