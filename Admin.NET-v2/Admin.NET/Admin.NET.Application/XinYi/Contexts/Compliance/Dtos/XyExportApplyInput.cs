using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

public class XyExportApplyInput
{
    [Required]
    public long ProjectId { get; set; }

    [Required, MaxLength(64)]
    public string DatasetType { get; set; }

    [Required, MaxLength(512)]
    public string ApplyReason { get; set; }
}