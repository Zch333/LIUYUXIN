namespace Admin.NET.Application;

public sealed class XyAccountFormInitOutput
{
    public List<XyAccountOptionOutput> Projects { get; set; } = [];
    public List<XyAccountOptionOutput> Schools { get; set; } = [];
    public List<XyAccountOptionOutput> Classes { get; set; } = [];
    public XyAccountReadinessOutput SystemReadiness { get; set; }
}
