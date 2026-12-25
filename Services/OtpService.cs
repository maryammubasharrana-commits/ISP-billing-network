using ISPBilling.Models;
namespace ISPBilling.Services;

public class OtpService
{
    private List<OtpRequest> requests = new List<OtpRequest>();
    private EmailService emailService;

    public OtpService(EmailService emailService)
    {
        this.emailService = emailService;
    }

    public void Start(string email, string purpose, Customer pendingCustomer)
    {
        Remove(email);
        OtpRequest r = new OtpRequest(email, purpose, pendingCustomer);
        requests.Add(r);
        SendCode(r);
    }

    public OtpRequest Get(string email)
    {
        foreach (OtpRequest r in requests)
        {
            if (r.Email == email) return r;
        }
        return null;
    }

    // New code only after the 60 second wait. The old code stops working.
    public bool Resend(string email)
    {
        OtpRequest r = Get(email);
        if (r == null || r.SecondsUntilResend() > 0) return false;
        r.NewCode();
        SendCode(r);
        return true;
    }

    public void Remove(string email)
    {
        OtpRequest r = Get(email);
        if (r != null) requests.Remove(r);
    }

    private void SendCode(OtpRequest r)
    {
        emailService.Send(r.Email,
            "Your NetFlow verification code",
            "Hello,\n\nYour NetFlow verification code is " + r.Code +
            ".\nIt is valid for 5 minutes.\n\nIf you did not request this, please ignore this email.\n\nNetFlow Team");
    }
}
