namespace SportClub.Backend.Models;

public class PaymentTransactionRecord
{
    public int PaymentTransactionId { get; set; }
    public int PaymentHistoryId { get; set; }
    public PaymentTransactionDirection Direction { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentTransactionStatus Status { get; set; }
    public DateTime TransactionTime { get; set; }
    public DateTime CreatedAt { get; set; }

    public PaymentHistoryRecord PaymentHistory { get; set; } = null!;
}
