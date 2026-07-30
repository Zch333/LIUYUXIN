using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

public class XyDataRequestInput
{
    [Required]
    public XyDataRequestTypeEnum RequestType { get; set; }

    [Required, MaxLength(512)]
    public string Reason { get; set; }
}

public class XyDataLockInput
{
    [Required]
    public long ProjectId { get; set; }

    [Required, MaxLength(512)]
    public string LockReason { get; set; }
}