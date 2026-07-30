namespace Admin.NET.Application;

public sealed class XyLinkedAccountOutput
{
    public XyAccountProvisionOutput Account { get; set; }
    public XyAccountReadinessOutput Readiness { get; set; }
}
