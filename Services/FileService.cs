using ClosedXML.Excel;
using EmailSenderApp.Helpers;
using System.IO;
using System.Text.RegularExpressions;

namespace EmailSenderApp.Services
{
    public class FileService
    {
        public List<string> LoadEmailsFromCsv(string filePath)
        {
            var result = new List<string>();
            var lines = File.ReadAllLines(filePath);

            if (lines.Length == 0) return result;

            var headers = lines[0].Split(';', ',', '\t');
            int emailIndex = Array.FindIndex(headers, h =>
                h.Trim().Equals("Email", StringComparison.OrdinalIgnoreCase) ||
                h.Trim().Equals("Почта", StringComparison.OrdinalIgnoreCase));

            if (emailIndex == -1) return result;

            foreach (var line in lines.Skip(1))
            {
                var cols = line.Split(';', ',', '\t');
                if (cols.Length > emailIndex)
                {
                    var email = cols[emailIndex].Trim();
                    if (RegexHelper.IsValidEmail(email))
                        result.Add(email);
                }
            }
            return result;
        }

        public List<string> LoadEmailsFromExcel(string filePath)
        {
            var result = new List<string>();
            using var workbook = new XLWorkbook(filePath);
            var ws = workbook.Worksheets.First();
            var headerRow = ws.FirstRowUsed();

            int emailIndex = -1;
            foreach (var cell in headerRow.Cells())
            {
                string header = cell.GetString().Trim();
                if (header.Equals("Email", StringComparison.OrdinalIgnoreCase) ||
                    header.Equals("Почта", StringComparison.OrdinalIgnoreCase))
                {
                    emailIndex = cell.Address.ColumnNumber;
                    break;
                }
            }

            if (emailIndex == -1) return result;

            foreach (var row in ws.RowsUsed().Skip(1))
            {
                var email = row.Cell(emailIndex).GetString().Trim();
                if (RegexHelper.IsValidEmail(email))
                    result.Add(email);
            }
            return result;
        }
    }
}
