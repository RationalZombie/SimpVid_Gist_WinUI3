using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimpVid.Core;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace SimpVid_Gist_WinUI3
{
    public sealed partial class MainWindow : Window
    {
        private static readonly (string Label, string Code)[] SubtitleLanguages =
        {
            ("English (en)", "en"),
            ("Simplified Chinese (zh-Hans)", "zh-Hans"),
            ("Traditional Chinese (zh-Hant)", "zh-Hant"),
            ("Japanese (ja)", "ja"),
            ("Korean (ko)", "ko"),
            ("Spanish (es)", "es"),
            ("French (fr)", "fr"),
            ("Russian (ru)", "ru"),
        };

        private static string? GetSubtitleCode(int index) =>
            index >= 0 && index < SubtitleLanguages.Length ? SubtitleLanguages[index].Code : null;

        private readonly TranscriptService transcripts = new();
        private readonly AiService ai = new();
        private readonly SettingsService settings = new();
        private string videoTitle = "";
        private bool summaryGenerated;
        private bool _isWindowSizeInitialized = false;
        // 引入原生的 GetDpiForWindow
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        public MainWindow()
        {
            InitializeComponent();

            foreach (var language in SubtitleLanguages)
                LanguageCodeComboBox.Items.Add(language.Label);
            LanguageCodeComboBox.SelectedIndex = 0;

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(DragAreaGrid);

            // 【新增】在窗口绘制前直接计算缩放并调整大小，彻底告别闪烁
            var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            uint dpi = GetDpiForWindow(hWnd);
            double scale = dpi / 96.0;

            int scaledWidth = (int)(450 * scale);
            int scaledHeight = (int)(750 * scale);
            AppWindow.Resize(new Windows.Graphics.SizeInt32(scaledWidth, scaledHeight));

            AppWindow.Changed += AppWindow_Changed;
            CustomTitleBar.Loaded += CustomTitleBar_Loaded;
            CustomTitleBar.Unloaded += CustomTitleBar_Unloaded;

            SystemPromptTextBox.Text = SettingsService.DefaultPrompt;
            LoadFromAppData();
        }

        private async void ExtractButton_Click(object sender, RoutedEventArgs e)
        {
            string videoInput = UrlTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(videoInput))
            {
                await ShowMessageDialogAsync("Invalid Video Input", "Please enter a valid YouTube Video URL or ID");
                return;
            }

            var targetLangCode = GetSubtitleCode(LanguageCodeComboBox.SelectedIndex);
            if (targetLangCode is null)
            {
                await ShowMessageDialogAsync("Subtitle Language", "Please select a subtitle language.");
                return;
            }

            LanguageCodeComboBox.IsEnabled = false;
            ExtractButton.IsEnabled = false;
            SummarizeButton.IsEnabled = false;
            SummaryTextBox.Text = "";
            summaryGenerated = false;
            videoTitle = "";
            VideoTitleTextBlock.Visibility = Visibility.Collapsed;
            VideoTitleTextBlock.Text = "";
            TranscriptTextBox.Text = "";
            ExtractButton.Content = "Fetching transcript tracks...";
            try
            {
                var progress = new Progress<string>(message => ExtractButton.Content = message);
                var result = await transcripts.ExtractAsync(videoInput, targetLangCode, progress,
                    allowMissingTitle: true);
                if (result.Text is not null)
                {
                    TranscriptTextBox.Text = result.Text;
                    videoTitle = result.Title;
                    if (!string.IsNullOrWhiteSpace(videoTitle))
                    {
                        VideoTitleTextBlock.Text = videoTitle;
                        VideoTitleTextBlock.Visibility = Visibility.Visible;
                    }
                    SummarizeButton.IsEnabled = !string.IsNullOrWhiteSpace(TranscriptTextBox.Text);
                }
                else
                {
                    var available = string.Join(", ", result.AvailableLanguages);
                    TranscriptTextBox.Text = $"No captions found for '{targetLangCode}'. " +
                        $"Available languages: {(available.Length == 0 ? "none" : available)}.";
                }
            }
            catch (Exception ex)
            {
                TranscriptTextBox.Text = $"Error retrieving transcript: {ex.Message}";
            }
            finally
            {
                LanguageCodeComboBox.IsEnabled = true;
                ExtractButton.IsEnabled = true;
                ExtractButton.Content = "Extract Transcript";
            }
        }

        private async void SummarizeButton_Click(object sender, RoutedEventArgs e)
        {
            summaryGenerated = false;
            string apiKey = ApiKeyTextBox.Password.Trim();
            string transcript = TranscriptTextBox.Text.Trim();
            string apiUrl = BaseUrlTextBox.Text.Trim();
            string modelName = ModelTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                SummaryTextBox.Text = "Please enter your AI API key.";
                return;
            }
            if (string.IsNullOrWhiteSpace(transcript))
            {
                SummaryTextBox.Text = "Please fetch a valid video transcript before summarizing.";
                return;
            }
            if (string.IsNullOrWhiteSpace(apiUrl))
            {
                SummaryTextBox.Text = "Please enter the AI Base URL.";
                return;
            }
            if (string.IsNullOrWhiteSpace(modelName))
            {
                SummaryTextBox.Text = "Please enter the Model Name.";
                return;
            }

            SummarizeButton.IsEnabled = false;
            ExtractButton.IsEnabled = false;
            SummarizeButton.Content = "Waiting for server to respond...";
            try
            {
                SummaryTextBox.Text = "";
                await foreach (string chunk in ai.SummarizeAsync(apiKey, transcript, apiUrl, modelName,
                    videoTitle, SystemPromptTextBox.Text))
                {
                    SummaryTextBox.Text += chunk;
                    SummaryTextBox.Select(SummaryTextBox.Text.Length, 0);
                }
                summaryGenerated = !string.IsNullOrWhiteSpace(SummaryTextBox.Text);
            }
            catch (Exception ex)
            {
                SummaryTextBox.Text = $"AI Error: {ex.Message}";
            }
            finally
            {
                SummarizeButton.IsEnabled = true;
                ExtractButton.IsEnabled = true;
                SummarizeButton.Content = "Re-summarize Transcript";
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                settings.Save(new UserSettings(BaseUrlTextBox.Text, ModelTextBox.Text, SystemPromptTextBox.Text));
                await ShowMessageDialogAsync("", $"Saved your base URL, model name and system prompt. Your API key is not stored.\nAt: {settings.FilePath}\nThe next time you open SimpVid Gist, your data will be automatically read.");
            }
            catch (Exception ex)
            {
                await ShowMessageDialogAsync("Save Error", $"Failed to save: {ex.Message}");
            }
        }

        private async void LoadFromAppData()
        {
            try
            {
                var data = settings.Load();
                BaseUrlTextBox.Text = data.BaseUrl;
                ModelTextBox.Text = data.Model;
                SystemPromptTextBox.Text = data.SystemPrompt;
            }
            catch (Exception ex)
            {
                await ShowMessageDialogAsync("Load Error", $"Failed to load save data:\n{ex.Message}");
            }
        }

        private async void Button_Save_Click(object sender, RoutedEventArgs e)
        {
            if (!SummarizeButton.IsEnabled)
            {
                await ShowMessageDialogAsync("Nothing Saved", "Please extract transcript first");
            }
            else
            {
                await WriteInContentAsync();
            }
        }

        private async Task WriteInContentAsync()
        {
            string transcript = TranscriptTextBox.Text.Trim();
            string summary = summaryGenerated ? SummaryTextBox.Text.Trim() : string.Empty;
            var exportedAt = DateTime.Now;
            var export = new ExportService(videoTitle, exportedAt);
            string baseFileName = string.IsNullOrWhiteSpace(videoTitle)
                ? $"SimpVid Gist Export at {exportedAt:yyyy-MM-dd, HH_mm_ss}"
                : string.Concat(export.SuggestedFileName.Select(c =>
                    Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

            var savePicker = new FileSavePicker();
            var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            WinRT.Interop.InitializeWithWindow.Initialize(savePicker, hWnd);

            savePicker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
            savePicker.FileTypeChoices.Add("Text Files", new List<string>() { ".txt" });
            savePicker.SuggestedFileName = baseFileName;

            StorageFile file = await savePicker.PickSaveFileAsync();
            if (file != null)
            {
                try
                {
                    await FileIO.WriteTextAsync(file, export.Format(transcript, summary));
                    await ShowMessageDialogAsync("", $"File Successfully Saved to\n{file.Path}");
                }
                catch (Exception ex)
                {
                    await ShowMessageDialogAsync("Export Error", $"Failed to export file: {ex.Message}");
                }
            }
        }


        private async Task ShowMessageDialogAsync(string title, string content)
        {
            ContentDialog dialog = new ContentDialog
            {
                Title = title,
                Content = content,
                CloseButtonText = "OK",
                XamlRoot = Content.XamlRoot
            };

            await dialog.ShowAsync();
        }

        private void CustomTitleBar_Loaded(object sender, RoutedEventArgs e)
        {
            if (CustomTitleBar.XamlRoot != null)
            {
                CustomTitleBar.XamlRoot.Changed += XamlRoot_Changed;
                UpdateTitleBarLayout();

                // 利用代码中已实现的 DPI 缩放模式 (RasterizationScale) 调整初始窗口大小
                if (!_isWindowSizeInitialized)
                {
                    double scale = CustomTitleBar.XamlRoot.RasterizationScale;
                    int scaledWidth = (int)(450 * scale);
                    int scaledHeight = (int)(750 * scale);

                    // AppWindow.Resize 需要传入物理像素 (SizeInt32)
                    AppWindow.Resize(new Windows.Graphics.SizeInt32(scaledWidth, scaledHeight));
                    _isWindowSizeInitialized = true;
                }
            }
        }
        private void CustomTitleBar_Unloaded(object sender, RoutedEventArgs e)
        {
            if (CustomTitleBar.XamlRoot != null)
            {
                CustomTitleBar.XamlRoot.Changed -= XamlRoot_Changed;
            }
        }

        private void AppWindow_Changed(Microsoft.UI.Windowing.AppWindow sender, Microsoft.UI.Windowing.AppWindowChangedEventArgs args)
        {
            if (args.DidSizeChange)
            {
                UpdateTitleBarLayout();
            }
        }

        private void XamlRoot_Changed(Microsoft.UI.Xaml.XamlRoot sender, Microsoft.UI.Xaml.XamlRootChangedEventArgs args)
        {
            UpdateTitleBarLayout();
        }

        private void UpdateTitleBarLayout()
        {
            if (CustomTitleBar?.XamlRoot == null || AppWindow == null) return;

            double scale = CustomTitleBar.XamlRoot.RasterizationScale;
            double rightInsetDip = AppWindow.TitleBar.RightInset / scale;
            double leftInsetDip = AppWindow.TitleBar.LeftInset / scale;

            CustomTitleBar.Margin = new Thickness(leftInsetDip, 0, rightInsetDip, 0);
        }
    }
}