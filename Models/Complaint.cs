namespace ISPBilling.Models;

public class Complaint
{
    public int Id { get; set; }
    public string CustomerKey { get; set; }
    public string CustomerName { get; set; }
    public string Text { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
