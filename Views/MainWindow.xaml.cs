using EmailSenderApp.Models;
using EmailSenderApp.Services;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace EmailSenderApp.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly FileService _fileService = new();
        private readonly GoogleSheetsService _sheetsService = new();
        private readonly LoggingService _logger;

        private readonly List<string> _attachmentFilePaths = new();
        private readonly ObservableCollection<string> _emails = new();
        private CancellationTokenSource _cts = new();

        private bool _isPaused;
        private readonly object _pauseLock = new();

        public MainWindow()
        {
            InitializeComponent();

            _logger = new LoggingService(msg => Dispatcher.Invoke(() =>
            {
                LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}\n");
                LogTextBox.ScrollToEnd();
            }));

            UpdateAttachButtonState();
        }

        private async void SendEmailsButton_Click(object sender, RoutedEventArgs e)
        {
            SendEmailsButton.IsEnabled = false;
            PauseButton.IsEnabled = true;
            StopButton.IsEnabled = true;
            ResumeButton.IsEnabled = false;

            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            try
            {
                var account = new EmailAccountModel
                {
                    SmtpServer = SmtpServerTextBox.Text,
                    SmtpPort = Convert.ToInt32(SmtpPortTextBox.Text),
                    Login = SmtpLoginTextBox.Text,
                    Password = SmtpPasswordTextBox.Text
                };

                var emailService = new EmailService(account);
                var emailList = _emails.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                if (emailList.Count == 0)
                {
                    _logger.Log("Нет email-адресов для отправки.");
                    return;
                }

                SendProgressBar.Maximum = emailList.Count;
                SendProgressBar.Value = 0;
                ProgressTextBlock.Text = $"0 / {emailList.Count}";

                int sentCount = 0;

                foreach (var recipient in emailList)
                {
                    token.ThrowIfCancellationRequested();

                    lock (_pauseLock)
                    {
                        while (_isPaused) Monitor.Wait(_pauseLock);
                    }

                    try
                    {
                        await emailService.SendEmailAsync(
                            recipient,
                            SubjectTextBox.Text,
                            MessageTextBox.Text,
                            _attachmentFilePaths,
                            token
                        );

                        sentCount++;
                        RecipientTextBlock.Text = recipient;
                        _logger.Log($"Отправлено: {recipient}");
                    }
                    catch (Exception ex)
                    {
                        _logger.Log($"Ошибка при отправке {recipient}: {ex.Message}");
                    }

                    SendProgressBar.Value = sentCount;
                    ProgressTextBlock.Text = $"{sentCount} / {emailList.Count}";

                    if (sentCount < emailList.Count)
                        await Task.Delay(TimeSpan.FromMinutes(2), token);
                }

                _logger.Log("Рассылка завершена.");
            }
            catch (OperationCanceledException)
            {
                _logger.Log("Рассылка остановлена пользователем.");
            }
            catch (Exception ex)
            {
                _logger.Log($"Ошибка при рассылке: {ex.Message}");
            }
            finally
            {
                SendEmailsButton.IsEnabled = true;
                PauseButton.IsEnabled = false;
                ResumeButton.IsEnabled = false;
                StopButton.IsEnabled = false;
            }
        }

        private void AttachFilesButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Supported files (*.pdf;*.txt;*.doc;*.docx)|" +
                         "*.pdf;*.txt;*.doc;*.docx|All files (*.*)|*.*",
                Multiselect = true,
                Title = "Select up to 3 files"
            };

            if (dialog.ShowDialog() == true)
            {
                foreach (var file in dialog.FileNames)
                {
                    if (_attachmentFilePaths.Count >= 3) break;
                    if (!_attachmentFilePaths.Contains(file))
                        _attachmentFilePaths.Add(file);
                }
                RenderAttachments();
            }
        }

        private void RenderAttachments()
        {
            AttachmentsPanel.Children.Clear();

            foreach (var path in _attachmentFilePaths.ToList())
            {
                var panel = new System.Windows.Controls.Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = System.Windows.Media.Brushes.White,
                    BorderBrush = (System.Windows.Media.Brush)FindResource("BorderBrushColor"),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 0, 8, 8),
                    Padding = new Thickness(8, 4, 6, 4)
                };

                var inner = new System.Windows.Controls.StackPanel
                {
                    Orientation = System.Windows.Controls.Orientation.Horizontal
                };

                var nameBlock = new System.Windows.Controls.TextBlock
                {
                    Text = System.IO.Path.GetFileName(path),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };

                var removeBtn = new System.Windows.Controls.Button
                {
                    Content = "✕",
                    Width = 22,
                    Height = 22,
                    Padding = new Thickness(0),
                    Style = (System.Windows.Style)FindResource("AnimatedButton")
                };

                removeBtn.Click += (s, e) =>
                {
                    _attachmentFilePaths.Remove(path);
                    RenderAttachments();
                };

                inner.Children.Add(nameBlock);
                inner.Children.Add(removeBtn);
                panel.Child = inner;
                AttachmentsPanel.Children.Add(panel);
            }

            UpdateAttachButtonState();
        }

        private void SelectFileButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Excel or CSV files (*.xlsx;*.csv)|*.xlsx;*.csv|All files (*.*)|*.*",
                Multiselect = false,
                Title = "Select Email List File"
            };

            if (dialog.ShowDialog() != true) return;

            string filePath = dialog.FileName;
            SelectedFileTextBlock.Text = Path.GetFileName(filePath);

            try
            {
                List<string> emails = filePath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                    ? _fileService.LoadEmailsFromCsv(filePath)
                    : _fileService.LoadEmailsFromExcel(filePath);

                _emails.Clear();
                foreach (var email in emails)
                    _emails.Add(email);

                _logger.Log($"Загружено {_emails.Count} email адресов из {Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                _logger.Log($"Ошибка при обработке файла: {ex.Message}");
            }
        }

        private async void LoadGoogleSheetButton_Click(object sender, RoutedEventArgs e)
        {
            string sheetUrl = GoogleSheetUrlTextBox.Text.Trim();
            if (string.IsNullOrEmpty(sheetUrl))
            {
                _logger.Log("Введите URL Google таблицы.");
                return;
            }

            try
            {
                var emails = await _sheetsService.LoadEmailsAsync(sheetUrl);

                _emails.Clear();
                foreach (var email in emails)
                    _emails.Add(email);

                _logger.Log($"Из Google таблицы загружено {_emails.Count} email адресов.");
            }
            catch (Exception ex)
            {
                _logger.Log($"Ошибка при загрузке Google Sheets: {ex.Message}");
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            _isPaused = true;
            PauseButton.IsEnabled = false;
            ResumeButton.IsEnabled = true;
            _logger.Log("Рассылка поставлена на паузу.");
        }

        private void ResumeButton_Click(object sender, RoutedEventArgs e)
        {
            lock (_pauseLock)
            {
                _isPaused = false;
                Monitor.PulseAll(_pauseLock);
            }
            PauseButton.IsEnabled = true;
            ResumeButton.IsEnabled = false;
            _logger.Log("Рассылка возобновлена.");
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
            ProgressTextBlock.Text = "0 / 0";
            RecipientTextBlock.Text = string.Empty;
            SendProgressBar.Value = 0;
            _logger.Log("Рассылка остановлена.");
        }

        private void UpdateAttachButtonState()
        {
            if (AttachFilesButton != null)
            {
                AttachFilesButton.IsEnabled = _attachmentFilePaths.Count < 3;
                AttachFilesButton.Content = _attachmentFilePaths.Count < 3 
                    ? "Attach Files" : "Max 3 files";
            }
        }
    }
}
