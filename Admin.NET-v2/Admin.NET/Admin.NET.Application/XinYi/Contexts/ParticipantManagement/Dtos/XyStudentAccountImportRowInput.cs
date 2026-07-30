using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 学生账号批量导入的单行输入 DTO。
/// 对应 Excel 导入中的一行记录，包含创建学生账号所需的全部信息。
/// </summary>
/// <remarks>
/// 📦 批量导入流程：
/// 1. 管理员准备 Excel 文件，每行对应一个学生
/// 2. 前端解析后构建 List&lt;XyStudentAccountImportRowInput&gt;
/// 3. 后端逐行处理：先校验，再创建 SysUser 和 XyParticipant
/// 4. 返回导入结果（成功/失败明细）
/// </remarks>
public class XyStudentAccountImportRowInput
{
    /// <summary>在导入文件中的行号，用于错误定位</summary>
    public int RowNo { get; set; }

    /// <summary>登录账号名，必填，最长 32 字符</summary>
    [Required, MaxLength(32)]
    public string Account { get; set; }

    /// <summary>学生真实姓名，必填，最长 32 字符</summary>
    [Required, MaxLength(32)]
    public string RealName { get; set; }

    /// <summary>初始密码，可选。为空则系统自动生成随机密码</summary>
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

    /// <summary>被试编号，可选。为空则系统按规则自动生成</summary>
    [MaxLength(64)]
    public string ParticipantNo { get; set; }

    /// <summary>年级名称，如"高一""初一"</summary>
    [MaxLength(32)]
    public string GradeName { get; set; }

    /// <summary>性别，如"男""女"</summary>
    [MaxLength(16)]
    public string Gender { get; set; }

    /// <summary>年龄段标签，如"12-14岁"</summary>
    [MaxLength(32)]
    public string AgeRange { get; set; }

    /// <summary>是否未成年人（默认 true）。未成年需家长授权</summary>
    public bool IsMinor { get; set; } = true;
}
