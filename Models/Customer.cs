using System.Security.Cryptography;
namespace ISPBilling.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; private set; }
    public string Phone { get; private set; }
    public string Email { get; private set; }
    public string Address { get; private set; }
    public string City { get; private set; }
    public string Role { get; private set; }   // "Customer" or "Admin"
    public bool Approved { get; set; }   // an admin must allow a customer in
    public long UsedMb { get; set; }     // data used so far (not measured yet)
    public string PasswordHash { get; private set; }
    public string PlanId { get; private set; }
    private Customer() { }   // used when loading from the database
      // never the real password

    public Customer(string name, string phone, string email, string address, string city, string password, string role = "Customer")
    {
        Name = name; Phone = phone; Email = email.ToLower(); Address = address; City = city; Role = role;
        SetPassword(password);
    }

    // Saves "salt.hash". A random salt makes every hash different.
    public void SetPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        PasswordHash = Convert.ToBase64String(salt) + "." + Convert.ToBase64String(Hash(password, salt));
    }

    public bool CheckPassword(string password)
    {
        string[] parts = PasswordHash.Split('.');
        byte[] hash = Hash(password, Convert.FromBase64String(parts[0]));
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(parts[1]));
    }

    private static byte[] Hash(string password, byte[] salt)
    {
        return Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
    }
}
