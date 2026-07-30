namespace Admin.NET.Application;

public class XyComplianceDataLockOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string LockVersion { get; set; }
    public string HashSha256 { get; set; }
    public string LockReason { get; set; }
    public bool IsLocked { get; set; }
    public DateTime CreateTime { get; set; }
}