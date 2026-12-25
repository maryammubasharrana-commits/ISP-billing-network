using Microsoft.Data.SqlClient;
namespace ISPBilling.Services;

public abstract class Db
{
    private readonly string cs;
    protected Db(IConfiguration config) { cs = config.GetConnectionString("NetFlow"); }
    protected SqlConnection Open() { return new SqlConnection(cs); }
}
