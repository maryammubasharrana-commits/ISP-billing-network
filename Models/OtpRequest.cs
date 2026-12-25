using System.Security.Cryptography;
namespace ISPBilling.Models;

// One pending verification: the code, its expiry and the wrong tries.
public class OtpRequest
{
    public string Email { get; private set; }
    public string Purpose { get; private set; }          // "SignUp" or "Reset"
    public Customer PendingCustomer { get; private set; } // saved only after the code is correct
    public string Code { get; private set; }
    public DateTime SentAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public int Attempts { get; private set; }

    public OtpRequest(string email, string purpose, Customer pendingCustomer)
    {
        Email = email; Purpose = purpose; PendingCustomer = pendingCustomer;
        NewCode();
    }

    public void NewCode()
    {
        Code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        SentAt = DateTime.Now;
        ExpiresAt = SentAt.AddMinutes(5);
        Attempts = 0;
    }

    public int SecondsLeft()
    {
        int s = (int)(ExpiresAt - DateTime.Now).TotalSeconds;
        return s < 0 ? 0 : s;
    }

    public int SecondsUntilResend()
    {
        int s = 60 - (int)(DateTime.Now - SentAt).TotalSeconds;
        return s < 0 ? 0 : s;
    }

    // Returns "ok", "expired", "locked" or "wrong".
    public string Check(string code)
    {
        if (SecondsLeft() == 0) return "expired";
        if (Attempts >= 5) return "locked";
        if (code == Code) return "ok";
        Attempts++;
        return "wrong";
    }
}
