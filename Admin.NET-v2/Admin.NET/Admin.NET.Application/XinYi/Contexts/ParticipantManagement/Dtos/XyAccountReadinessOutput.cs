namespace Admin.NET.Application;

public sealed class XyAccountReadinessOutput
{
    public long? ParticipantId { get; set; }
    public bool IsReady { get; set; }
    public List<XyAccountReadinessItemOutput> BlockingItems { get; set; } = [];
    public List<XyAccountReadinessItemOutput> WorkflowItems { get; set; } = [];
}
