using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GearGo.Integrations.Notifications;

/// <summary>
/// Adapter gửi thông báo Email theo chuỗi ưu tiên: n8n Webhook → SMTP → LocalDev in-memory.
/// </summary>
public class EmailNotificationAdapter : IEmailNotificationAdapter
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailNotificationAdapter> _logger;
    private readonly IHttpClientFactory? _httpClientFactory;

    public ConcurrentBag<(string Email, string TieuDe, string NoiDung, string? EventKey, DateTime ThoiGianGui)> DaGui { get; } = new();

    public EmailNotificationAdapter(
        IConfiguration config,
        ILogger<EmailNotificationAdapter> logger,
        IHttpClientFactory? httpClientFactory = null)
    {
        _config = config;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<KetQuaGuiThongBao> GuiEmailAsync(
        string emailNguoiNhan,
        string tieuDe,
        string noiDung,
        string? eventKey = null,
        CancellationToken ct = default)
    {
        var htmlBody = EmailTemplateRenderer.Render(tieuDe, noiDung, eventKey);
        DaGui.Add((emailNguoiNhan, tieuDe, htmlBody, eventKey, DateTime.UtcNow));

        // 1. n8n Webhook (ưu tiên cao nhất)
        var n8nUrl = _config["N8n:EmailWebhookUrl"];
        if (!string.IsNullOrWhiteSpace(n8nUrl))
        {
            var n8nApiKey = _config["N8n:ApiKey"];
            return await GuiQuaN8nAsync(n8nUrl, n8nApiKey, emailNguoiNhan, tieuDe, htmlBody, eventKey, ct);
        }

        // 2. SMTP trực tiếp
        var smtpServer = _config["EmailSettings:SmtpServer"];
        if (!string.IsNullOrWhiteSpace(smtpServer))
        {
            return await GuiQuaSmtpAsync(smtpServer, emailNguoiNhan, tieuDe, htmlBody, ct);
        }

        // 3. LocalDev: ghi log
        _logger.LogInformation(
            "[EmailAdapter - LocalDev] Đã gửi thông báo đến {Email} | Tiêu đề: {TieuDe} | EventKey: {EventKey}",
            emailNguoiNhan, tieuDe, eventKey);

        return new KetQuaGuiThongBao(true, "ThanhCong", $"DEV-{Guid.NewGuid():N}", null);
    }

    private async Task<KetQuaGuiThongBao> GuiQuaN8nAsync(
        string webhookUrl, string? apiKey,
        string toEmail, string subject, string htmlBody, string? eventKey,
        CancellationToken ct)
    {
        try
        {
            using var client = _httpClientFactory?.CreateClient() ?? new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(15);

            using var req = new HttpRequestMessage(HttpMethod.Post, webhookUrl);
            if (!string.IsNullOrWhiteSpace(apiKey))
                req.Headers.Add("X-N8N-API-KEY", apiKey);

            var payload = new { to = toEmail, subject, htmlBody, eventKey };
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await client.SendAsync(req, ct);
            if (resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync(ct);
                string? msgId = null;
                try
                {
                    var doc = JsonDocument.Parse(body);
                    msgId = doc.RootElement.TryGetProperty("messageId", out var mid) ? mid.GetString() : null;
                }
                catch { /* JSON parse không quan trọng ở đây */ }

                msgId ??= $"N8N-{Guid.NewGuid():N}";
                _logger.LogInformation("[n8n Email] Gửi thành công đến {Email} | MessageId: {MsgId}", toEmail, msgId);
                return new KetQuaGuiThongBao(true, "ThanhCong", msgId, null);
            }

            var errBody = await resp.Content.ReadAsStringAsync(ct);
            _logger.LogWarning("[n8n Email] HTTP {Status} khi gửi đến {Email}: {Body}", (int)resp.StatusCode, toEmail, errBody);
            return new KetQuaGuiThongBao(false, "ThatBai", null, $"n8n HTTP {(int)resp.StatusCode}: {errBody}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[n8n Email] Lỗi ngoại lệ khi gửi email đến {Email}", toEmail);
            return new KetQuaGuiThongBao(false, "ThatBai", null, ex.Message);
        }
    }

    private async Task<KetQuaGuiThongBao> GuiQuaSmtpAsync(
        string smtpServer,
        string toEmail, string subject, string htmlBody,
        CancellationToken ct)
    {
        var portStr = _config["EmailSettings:Port"];
        var senderEmail = _config["EmailSettings:SenderEmail"] ?? "no-reply@geargo.vn";
        var senderPassword = _config["EmailSettings:SenderPassword"];
        var enableSsl = _config.GetValue<bool>("EmailSettings:EnableSsl", true);
        var senderName = _config["EmailSettings:SenderName"] ?? "GearGo Outdoor Equipment";
        var port = int.TryParse(portStr, out var p) ? p : 587;

        try
        {
            using var client = new SmtpClient(smtpServer, port)
            {
                EnableSsl = enableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = !string.IsNullOrWhiteSpace(senderPassword)
                    ? new NetworkCredential(senderEmail, senderPassword)
                    : CredentialCache.DefaultNetworkCredentials
            };

            using var mail = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            mail.To.Add(toEmail);

            await client.SendMailAsync(mail, ct);
            _logger.LogInformation("[EmailAdapter] Gửi email thành công qua SMTP đến {Email}", toEmail);
            return new KetQuaGuiThongBao(true, "ThanhCong", $"SMTP-{Guid.NewGuid():N}", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[EmailAdapter] Lỗi SMTP khi gửi đến {Email}: {Message}", toEmail, ex.Message);
            return new KetQuaGuiThongBao(false, "ThatBai", null, ex.Message);
        }
    }
}
