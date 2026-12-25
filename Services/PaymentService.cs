using Dapper;
using ISPBilling.Models;
namespace ISPBilling.Services;

public class PaymentService : Db
{
    public PaymentService(IConfiguration config) : base(config) { }

    public void Add(PaymentRequest p)
    {
        using var db = Open();
        p.Id = db.QuerySingle<int>(@"INSERT PaymentRequests(CustomerKey,CustomerName,PlanId,PlanName,Amount,TransactionId,PayerNumber,Status,Code,CodeSentAt,Attempts,CreatedAt)
            OUTPUT inserted.Id VALUES(@CustomerKey,@CustomerName,@PlanId,@PlanName,@Amount,@TransactionId,@PayerNumber,@Status,@Code,@CodeSentAt,@Attempts,@CreatedAt)", p);
    }

    public void Save(PaymentRequest p)
    {
        using var db = Open();
        db.Execute("UPDATE PaymentRequests SET Status=@Status, Code=@Code, CodeSentAt=@CodeSentAt, Attempts=@Attempts WHERE Id=@Id", p);
    }

    public bool Approve(int id)
    {
        using var db = Open();
        return db.QuerySingle<int>("EXEC ApprovePayment @id", new { id }) == 1;
    }

    public void RemoveUnverified(string key)
    {
        using var db = Open();
        db.Execute("DELETE PaymentRequests WHERE CustomerKey=@key AND Status='Awaiting code'", new { key });
    }

    public PaymentRequest LatestWith(string key, string status)
    {
        using var db = Open();
        return db.QueryFirstOrDefault<PaymentRequest>("SELECT TOP 1 * FROM PaymentRequests WHERE CustomerKey=@key AND Status=@status ORDER BY Id DESC", new { key, status });
    }

    public PaymentRequest LatestFor(string key)
    {
        using var db = Open();
        return db.QueryFirstOrDefault<PaymentRequest>("SELECT TOP 1 * FROM PaymentRequests WHERE CustomerKey=@key ORDER BY Id DESC", new { key });
    }

    public bool TransactionUsed(string tid)
    {
        using var db = Open();
        return db.ExecuteScalar<int>("SELECT COUNT(*) FROM PaymentRequests WHERE TransactionId=@tid AND Status<>'Awaiting code'", new { tid }) > 0;
    }

    public List<PaymentRequest> All()
    {
        using var db = Open();
        return db.Query<PaymentRequest>("SELECT * FROM PaymentRequests ORDER BY Id").ToList();
    }
}
