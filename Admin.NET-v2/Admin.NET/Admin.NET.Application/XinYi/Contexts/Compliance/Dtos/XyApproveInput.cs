using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

public class XyApproveInput : XyIdInput
{
    public bool Approved { get; set; } = true;

    [MaxLength(512)]
    public string Remark { get; set; }
}