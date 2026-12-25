using Dapper;
using ISPBilling.Models;
namespace ISPBilling.Services;

public class ComplaintService : Db
{
    public ComplaintService(IConfiguration config) : base(config) { }

    public void Add(Complaint c)
    {
        using var db = Open();
        db.Execute("INSERT Complaints(CustomerKey,CustomerName,Text,Status,CreatedAt) VALUES(@CustomerKey,@CustomerName,@Text,@Status,@CreatedAt)", c);
    }
    public List<Complaint> All() { using var db = Open(); return db.Query<Complaint>("SELECT * FROM Complaints ORDER BY Id").ToList(); }
    public List<Complaint> For(string key) { return All().Where(c => c.CustomerKey == key).ToList(); }
    public void Resolve(int id) { using var db = Open(); db.Execute("UPDATE Complaints SET Status='Resolved' WHERE Id=@id", new { id }); }
}
