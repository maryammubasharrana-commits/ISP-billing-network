using Dapper;
using ISPBilling.Models;
namespace ISPBilling.Services;

public class BillingService : Db
{
    public BillingService(IConfiguration config) : base(config) { }

    public void Generate() { using var db = Open(); db.Execute("EXEC GenerateBills"); }

    public List<Bill> Bills(int? customerId = null)
    {
        using var db = Open();
        return db.Query<Bill>(@"SELECT b.*, c.Name CustomerName, p.Name PlanName FROM Bills b
            JOIN Customers c ON c.Id=b.CustomerId JOIN Packages p ON p.Id=b.PlanId
            WHERE @customerId IS NULL OR b.CustomerId=@customerId ORDER BY b.Id DESC", new { customerId }).ToList();
    }

    public void MarkPaid(int id) { using var db = Open(); db.Execute("UPDATE Bills SET Status='Paid', PaidAt=SYSDATETIME() WHERE Id=@id AND Status='Unpaid'", new { id }); }

    public bool Assign(int customerId, string planId) { using var db = Open(); return db.QuerySingle<int>("EXEC AssignPlan @customerId, @planId", new { customerId, planId }) == 1; }

    public void Cancel(int customerId) { using var db = Open(); db.Execute("EXEC CancelPlan @customerId", new { customerId }); }

    public List<PackageStock> Packages()
    {
        using var db = Open();
        return db.Query<PackageStock>(@"SELECT p.*, (SELECT COUNT(*) FROM Customers c WHERE c.PlanId=p.Id) Users
            FROM Packages p ORDER BY p.Price").ToList();
    }

    public void AddStock(string planId, int quantity, int unitCost)
    {
        using var db = Open();
        db.Execute(@"SET XACT_ABORT ON; BEGIN TRAN;
            INSERT StockPurchases(PackageId,Quantity,UnitCost) VALUES(@planId,@quantity,@unitCost);
            UPDATE Packages SET Stock=Stock+@quantity WHERE Id=@planId; COMMIT;", new { planId, quantity, unitCost });
    }
}
