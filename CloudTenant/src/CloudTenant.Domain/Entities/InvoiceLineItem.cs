namespace CloudTenant.Domain.Entities;

public class InvoiceLineItem : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    public string? UsageType { get; set; }

    // Navigation
    public virtual Invoice? Invoice { get; set; }
}
