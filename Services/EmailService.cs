using System.Net;
using System.Net.Mail;
namespace ISPBilling.Services;

public class EmailService
{
    private string user;
    private string appPassword;

    public EmailService(IConfiguration config)
    {
        user = config["Email:User"] ?? "";
        appPassword = (config["Email:AppPassword"] ?? "").Replace(" ", "");
    }

    public void Send(string to, string subject, string body)
    {
        if (user == "" || appPassword == "")
        {
            Console.WriteLine("EMAIL NOT CONFIGURED. Would send to " + to + ": " + body);
            return;
        }
        try
        {
            using MailMessage msg = new MailMessage();
            msg.From = new MailAddress(user, "NetFlow");
            msg.To.Add(new MailAddress(to));
            msg.ReplyToList.Add(new MailAddress(user));
            msg.Subject = subject;
            msg.Body = body;
            msg.IsBodyHtml = false;

            using SmtpClient client = new SmtpClient("smtp.gmail.com", 587);
            client.EnableSsl = true;
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(user, appPassword);
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.Send(msg);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Email failed: " + ex.GetBaseException().Message);
        }
    }
}
