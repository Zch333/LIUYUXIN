using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>将普通系统用户管理中的候选学生账号关联为心忆被试。</summary>
public sealed class LinkXyStudentAccountInput
{
    [Required]
    public long UserId { get; set; }

    [Required]
    public long ProjectId { get; set; }

    [Required]
    public long SchoolId { get; set; }

    [Required]
    public long ClassId { get; set; }

    [MaxLength(64)]
    public string ParticipantNo { get; set; }

    [Required, MaxLength(32)]
    public string GradeName { get; set; }

    [Required, MaxLength(16)]
    public string Gender { get; set; }

    [Required, MaxLength(32)]
    public string AgeRange { get; set; }

    public bool IsMinor { get; set; }
}
