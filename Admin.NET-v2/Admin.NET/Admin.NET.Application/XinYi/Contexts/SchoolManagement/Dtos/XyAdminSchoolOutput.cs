namespace Admin.NET.Application;

/// <summary>
/// 管理端学校列表输出 DTO。
/// 在管理后台的学校管理页展示学校概览信息。
/// </summary>
public class XyAdminSchoolOutput
{
    public long Id { get; set; }
    /// <summary>学校名称</summary>
    public string Name { get; set; }
    /// <summary>学校编码</summary>
    public string Code { get; set; }
    /// <summary>联系人姓名</summary>
    public string ContactName { get; set; }
    /// <summary>联系电话</summary>
    public string ContactPhone { get; set; }
    /// <summary>备注</summary>
    public string Remark { get; set; }
    /// <summary>该学校下配置的班级数量（动态统计，非持久化字段）</summary>
    public int ClassCount { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
}
