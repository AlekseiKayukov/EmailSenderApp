using EmailSenderApp.Helpers;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace EmailSenderApp.Services
{
    public class GoogleSheetsService
    {
        public async Task<List<string>> LoadEmailsAsync(string sheetUrl)
        {
            var match = Regex.Match(sheetUrl, @"/spreadsheets/d/([a-zA-Z0-9-_]+).*gid=(\d+)");
            if (!match.Success)
                throw new ArgumentException("Некорректный URL Google таблицы");

            string spreadsheetId = match.Groups[1].Value;
            string gid = match.Groups[2].Value;
            string csvUrl = $"https://docs.google.com/spreadsheets/d/{spreadsheetId}/export?format=csv&gid={gid}";

            using var http = new HttpClient();
            string csvContent = await http.GetStringAsync(csvUrl);

            var lines = csvContent.Split('\n');
            if (lines.Length == 0) return new List<string>();

            var headers = lines[0].Split(',', ';', '\t');
            int emailIndex = Array.FindIndex(headers, h =>
                h.Trim().Equals("Email", StringComparison.OrdinalIgnoreCase) ||
                h.Trim().Equals("Почта", StringComparison.OrdinalIgnoreCase));

            if (emailIndex == -1) return new List<string>();

            return lines.Skip(1)
                        .Select(line => line.Split(',', ';', '\t'))
                        .Where(cols => cols.Length > emailIndex)
                        .Select(cols => cols[emailIndex].Trim())
                        .Where(email => RegexHelper.IsValidEmail(email))
                        .ToList();
        }
    }
}
