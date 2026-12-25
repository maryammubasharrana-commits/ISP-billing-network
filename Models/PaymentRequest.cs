namespace ISPBilling.Models;

// A payment the customer says they have made. It stays "Pending" until an admin checks the Transaction ID.
public class PaymentRequest
{
    public int Id { get; set; }
    public string CustomerKey { get; set; }     // the customer's email (or name if the email is not in the session)
    public string CustomerName { get; set; }
    public string PlanId { get; set; }
    public string PlanName { get; set; }
    public int Amount { get; set; }
    public string TransactionId { get; set; }
    public string PayerNumber { get; set; }     // the JazzCash number the customer paid from
    public string Status { get; set; }          // "Awaiting code", "Paid", "Approved" or "Rejected"
    public string Code { get; set; }            // emailed code
    public DateTime CodeSentAt { get; set; }
    public int Attempts { get; set; }
    public DateTime CreatedAt { get; set; }
}
