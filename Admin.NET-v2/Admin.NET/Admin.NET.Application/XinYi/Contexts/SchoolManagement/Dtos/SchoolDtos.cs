
using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 更新学校的输入参数 DTO。
/// 继承自 AddXySchoolInput，额外包含主键 Id 用于定位待更新记录。
/// </summary>
/// <remarks>
/// 📘 继承 DTO：
/// 更新接口的入参通常复用新增接口的字段，并额外增加 Id 属性。
/// 这种方式避免了重复定义相同的字段集合，符合 DRY（Don't Repeat Yourself）原则。
/// </remarks>
public class UpdateXySchoolInput : AddXySchoolInput
{
    /// <summary>
    /// 待更新学校的唯一主键 Id，必填。
    /// </summary>
    [Required]
    public long Id { get; set; }
}

/// <summary>
/// 更新班级的输入参数 DTO。
/// 继承自 AddXyClassInput，额外包含主键 Id 用于定位待更新记录。
/// </summary>
public class UpdateXyClassInput : AddXyClassInput
{
    /// <summary>
    /// 待更新班级的唯一主键 Id，必填。
    /// </summary>
    [Required]
    public long Id { get; set; }
}
