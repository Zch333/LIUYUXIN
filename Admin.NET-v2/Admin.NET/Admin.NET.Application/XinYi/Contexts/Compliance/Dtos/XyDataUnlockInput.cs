using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

public class XyDataUnlockInput : XyIdInput
{
    [Required, MaxLength(512)]
    public string Remark { get; set; }
}