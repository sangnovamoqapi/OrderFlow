namespace OrderFlow.Api.Options
{
    public sealed class OrderFlowOptions
    {
        public const string SectionName = "OrderFlow";
        public string ApiKeySecret { get; set; } = string.Empty;
    }
}