namespace EmailSenderApp.Models
{
    public class EmailMessageModel
    {
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public List<string> Recipients { get; set; } = new();
        public List<string> Attachments { get; set; } = new();
        public bool IsHtml { get; set; } = false;
    }
}
