using Dapper;
using ISPBilling.Models;
namespace ISPBilling.Services;

public class CustomerService : Db
{
    public CustomerService(IConfiguration config) : base(config) { }

    public void Add(Customer c)
    {
        using var db = Open();
        c.Id = db.QuerySingle<int>(@"INSERT Customers(Name,Phone,Email,Address,City,Role,PasswordHash,Approved)
            OUTPUT inserted.Id VALUES(@Name,@Phone,@Email,@Address,@City,@Role,@PasswordHash,@Approved)", c);
    }

    public void Save(Customer c)
    {
        using var db = Open();
        db.Execute("UPDATE Customers SET PasswordHash=@PasswordHash, Approved=@Approved WHERE Id=@Id", c);
    }

    public Customer FindByEmail(string email)
    {
        using var db = Open();
        return db.QueryFirstOrDefault<Customer>("SELECT * FROM Customers WHERE Email=@email", new { email });
    }

    public List<Customer> All()
    {
        using var db = Open();
        return db.Query<Customer>("SELECT * FROM Customers ORDER BY Id").ToList();
    }

    public bool PhoneExists(string phone)
    {
        using var db = Open();
        return db.ExecuteScalar<int>("SELECT COUNT(*) FROM Customers WHERE Phone=@phone", new { phone }) > 0;
    }
}
