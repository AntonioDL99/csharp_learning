namespace CloudTenant.Domain.Entities;

public class Invoice : BaseEntity
{
    public Guid TenantId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime BillingPeriodStart { get; set; }
    public DateTime BillingPeriodEnd { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime DueDate { get; set; }

    // BUG #6: Incorrect proration calculation uses float
    public float ProrationFactor { get; set; }

    // Idempotency key for payment processing
    public string? IdempotencyKey { get; set; }

    // Navigation
    public virtual Tenant? Tenant { get; set; }
    public virtual ICollection<InvoiceLineItem> LineItems { get; set; } = new List<InvoiceLineItem>();
}

public enum InvoiceStatus
{
    Draft,
    Pending,
    Paid,
    Overdue,
    Cancelled,
    Refunded
}
