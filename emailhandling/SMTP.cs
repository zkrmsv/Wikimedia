using System;
using System.Net.Mail;
using System.Net;
using System.Web.Configuration;

namespace EmailHandling
{
    public static class SMTP
    {
        private static SmtpClient client = null;
        private static MailMessage mail = null;
        public static string OwnerName;
        public static string OwnerEmail;

        static SMTP()
        {
            OwnerName = WebConfigurationManager.AppSettings["SMTPOwnerName"] ?? "Admin";
            OwnerEmail = WebConfigurationManager.AppSettings["SMTPOwnerEmail"] ?? "admin@test.com";

            try
            {
                client = new SmtpClient(WebConfigurationManager.AppSettings["SMTPHost"],
                                        int.Parse(WebConfigurationManager.AppSettings["SMTPPort"]))
                {
                    Credentials = new NetworkCredential(WebConfigurationManager.AppSettings["SMTPOwnerEmail"],
                                                        WebConfigurationManager.AppSettings["SMTPOwnerPassword"]),
                    EnableSsl = bool.Parse(WebConfigurationManager.AppSettings["SMTPEnableSSL"]),
                    Timeout = int.Parse(WebConfigurationManager.AppSettings["SMTPTimeOut"])
                };

                mail = new MailMessage
                {
                    From = new MailAddress(OwnerEmail, OwnerName, System.Text.Encoding.UTF8),
                    SubjectEncoding = System.Text.Encoding.UTF8,
                    BodyEncoding = System.Text.Encoding.UTF8,
                    IsBodyHtml = true,
                    Priority = MailPriority.Normal
                };
            }
            catch (Exception)
            {
                // SMTP non configuré, les courriels seront ignorés
            }
        }

        public static void SendEmail(string toName, string toEmail, string subject, string body)
        {
            if (client == null || mail == null) return;

            mail.To.Clear();
            mail.To.Add(new MailAddress(toEmail, toName, System.Text.Encoding.UTF8));
            mail.Subject = subject;
            mail.Body = body;
            try
            {
                client.Send(mail);
            }
            catch (Exception)
            {
                // Ignorer les erreurs d'envoi en dev
            }
        }
    }
}