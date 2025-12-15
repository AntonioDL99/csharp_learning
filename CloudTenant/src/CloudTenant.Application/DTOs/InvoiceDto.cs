namespace CloudTenant.Application.DTOs;

public record InvoiceDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public string InvoiceNumber { get; init; } = string.Empty;
    public DateTime BillingPeriodStart { get; init; }
    public DateTime BillingPeriodEnd { get; init; }
    public decimal Subtotal { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal Total { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime DueDate { get; init; }
    public DateTime? PaidAt { get; init; }
    public List<InvoiceLineItemDto> LineItems { get; init; } = new();
}

public record InvoiceLineItemDto
{
    public string Description { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal Total { get; init; }
}

public record ProcessPaymentRequest
{
    public Guid InvoiceId { get; init; }
    public string PaymentMethod { get; init; } = string.Empty;
    public string PaymentReference { get; init; } = string.Empty;
    public string IdempotencyKey { get; init; } = string.Empty;
}
