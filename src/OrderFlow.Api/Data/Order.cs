namespace OrderFlow.Api.Data
{
    public sealed class Order
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public sealed record OrderDto(Guid Id, Guid TenantId, string Reference, string CreatedBy);
}
