namespace ISPBilling.Models;

public class Bill
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; }
    public string PlanName { get; set; }
    public int Amount { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PackageStock
{
    public string Id { get; set; }
    public string Name { get; set; }
    public int Price { get; set; }
    public int Stock { get; set; }
    public int Users { get; set; }
}
