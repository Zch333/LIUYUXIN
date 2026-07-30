using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 创建单个学生账号的输入参数 DTO。
/// 用于管理端或科研端手动录入单个被试账号。
/// </summary>
/// <remarks>
/// 与批量导入的 XyStudentAccountImportRowInput 结构相似，
/// 区别在于此处是单个录入，用于手动添加少量被试的场景。
/// </remarks>
public class CreateXyStudentAccountInput
{
    /// <summary>登录账号名，必填，最长 32 字符</summary>
    [Required, MaxLength(32)]
    public string Account { get; set; }

    /// <summary>学生真实姓名，必填，最长 32 字符</summary>
    [Required, MaxLength(32)]
    public string RealName { get; set; }

    /// <summary>初始密码，可选。为空时系统自动生成随机密码</summary>
    [MaxLength(32)]
    public string Password { get; set; }

    /// <summary>所属研究项目 Id，必填</summary>
    [Required, Range(1, long.MaxValue, ErrorMessage = "研究项目不能为空")]
    public long ProjectId { get; set; }

    /// <summary>所属学校 Id，必填</summary>
    [Required, Range(1, long.MaxValue, ErrorMessage = "学校不能为空")]
    public long SchoolId { get; set; }

    /// <summary>所属班级 Id，必填</summary>
    [Required, Range(1, long.MaxValue, ErrorMessage = "班级不能为空")]
    public long ClassId { get; set; }

    /// <summary>被试编号，可选。为空时系统自动生成</summary>
    [MaxLength(64)]
    public string ParticipantNo { get; set; }

    /// <summary>年级名称，如"高一"</summary>
    [MaxLength(32)]
    public string GradeName { get; set; }

    /// <summary>性别：男/女/其他</summary>
    [MaxLength(16)]
    public string Gender { get; set; }

    /// <summary>年龄段标签，如"12-14岁"</summary>
    [MaxLength(32)]
    public string AgeRange { get; set; }

    /// <summary>是否为未成年人，默认 true。未成年需家长授权</summary>
    public bool IsMinor { get; set; } = true;
}
