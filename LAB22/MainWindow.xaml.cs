#nullable disable
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lab22_WpfEditor
{
    public partial class MainWindow : Window
    {
        private int documentNumber = 1;
        private bool isUpdatingPanel = false;
        private bool isLoadingDocument = false;
        private bool ukrainianLanguage = true;

        public MainWindow()
        {
            InitializeComponent();

            cmbFontFamily.ItemsSource = Fonts.SystemFontFamilies.OrderBy(f => f.Source);

            cmbFontSize.ItemsSource = new List<double>()
            {
                8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72
            };

            CreateNewDocument();
        }

        private class DocumentInfo
        {
            public string FileName { get; set; } = "";
            public bool IsChanged { get; set; } = false;
            public string Title { get; set; } = "";
        }

        private RichTextBox GetEditor()
        {
            TabItem tab = tabs.SelectedItem as TabItem;

            if (tab == null)
                return null;

            return tab.Content as RichTextBox;
        }

        private DocumentInfo GetInfo()
        {
            RichTextBox editor = GetEditor();

            if (editor == null)
                return null;

            return editor.Tag as DocumentInfo;
        }

        private TabItem GetTabByEditor(RichTextBox editor)
        {
            foreach (TabItem tab in tabs.Items)
            {
                if (tab.Content == editor)
                    return tab;
            }

            return null;
        }

        private void CreateNewDocument()
        {
            RichTextBox editor = new RichTextBox();
            editor.Margin = new Thickness(5);
            editor.AcceptsTab = true;
            editor.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            editor.FontFamily = new FontFamily("Segoe UI");
            editor.FontSize = 14;

            DocumentInfo info = new DocumentInfo();
            info.Title = ukrainianLanguage ? $"Документ {documentNumber}" : $"Document {documentNumber}";
            editor.Tag = info;

            editor.TextChanged += Editor_TextChanged;
            editor.SelectionChanged += Editor_SelectionChanged;

            TabItem tab = new TabItem();
            tab.Header = info.Title;
            tab.Content = editor;

            tabs.Items.Add(tab);
            tabs.SelectedItem = tab;

            documentNumber++;
        }

        private void Editor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (isLoadingDocument)
                return;

            RichTextBox editor = sender as RichTextBox;

            if (editor == null)
                return;

            DocumentInfo info = editor.Tag as DocumentInfo;

            if (info == null)
                return;

            info.IsChanged = true;
            UpdateTabHeader(editor);
        }

        private void Editor_SelectionChanged(object sender, RoutedEventArgs e)
        {
            UpdateFormatPanel();
        }

        private void UpdateTabHeader(RichTextBox editor)
        {
            TabItem tab = GetTabByEditor(editor);
            DocumentInfo info = editor.Tag as DocumentInfo;

            if (tab == null || info == null)
                return;

            tab.Header = info.IsChanged ? info.Title + "*" : info.Title;
        }

        private void UpdateFormatPanel()
        {
            RichTextBox editor = GetEditor();

            if (editor == null)
                return;

            isUpdatingPanel = true;

            object value;

            value = editor.Selection.GetPropertyValue(Inline.FontWeightProperty);
            btnBold.IsChecked = value != DependencyProperty.UnsetValue && value.Equals(FontWeights.Bold);

            value = editor.Selection.GetPropertyValue(Inline.FontStyleProperty);
            btnItalic.IsChecked = value != DependencyProperty.UnsetValue && value.Equals(FontStyles.Italic);

            value = editor.Selection.GetPropertyValue(Inline.TextDecorationsProperty);
            btnUnderline.IsChecked = value != DependencyProperty.UnsetValue && value.Equals(TextDecorations.Underline);

            value = editor.Selection.GetPropertyValue(Inline.FontFamilyProperty);
            if (value != DependencyProperty.UnsetValue)
                cmbFontFamily.SelectedItem = value;

            value = editor.Selection.GetPropertyValue(Inline.FontSizeProperty);
            if (value != DependencyProperty.UnsetValue)
                cmbFontSize.Text = value.ToString();

            isUpdatingPanel = false;
        }

        private void btnNew_Click(object sender, RoutedEventArgs e)
        {
            CreateNewDocument();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            CloseCurrentDocument();
        }

        private void CloseCurrentDocument()
        {
            TabItem tab = tabs.SelectedItem as TabItem;

            if (tab == null)
                return;

            RichTextBox editor = tab.Content as RichTextBox;

            if (editor == null)
                return;

            if (!AskToSave(editor))
                return;

            tabs.Items.Remove(tab);

            if (tabs.Items.Count == 0)
                CreateNewDocument();
        }

        private bool AskToSave(RichTextBox editor)
        {
            DocumentInfo info = editor.Tag as DocumentInfo;

            if (info == null || !info.IsChanged)
                return true;

            string message = ukrainianLanguage
                ? "Документ було змінено. Зберегти зміни?"
                : "The document has been changed. Save changes?";

            MessageBoxResult result = MessageBox.Show(
                message,
                "Save",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Cancel)
                return false;

            if (result == MessageBoxResult.Yes)
                return SaveDocument(editor);

            return true;
        }

        private void Open_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "RTF файли (*.rtf)|*.rtf|Текстові файли (*.txt)|*.txt|Усі файли (*.*)|*.*";

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                RichTextBox editor = new RichTextBox();
                editor.Margin = new Thickness(5);
                editor.AcceptsTab = true;
                editor.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
                editor.FontFamily = new FontFamily("Segoe UI");
                editor.FontSize = 14;

                DocumentInfo info = new DocumentInfo();
                info.FileName = dialog.FileName;
                info.Title = Path.GetFileName(dialog.FileName);
                editor.Tag = info;

                TextRange range = new TextRange(editor.Document.ContentStart, editor.Document.ContentEnd);

                isLoadingDocument = true;

                using (FileStream stream = new FileStream(dialog.FileName, FileMode.Open))
                {
                    if (Path.GetExtension(dialog.FileName).ToLower() == ".rtf")
                        range.Load(stream, DataFormats.Rtf);
                    else
                        range.Load(stream, DataFormats.Text);
                }

                isLoadingDocument = false;

                info.IsChanged = false;

                editor.TextChanged += Editor_TextChanged;
                editor.SelectionChanged += Editor_SelectionChanged;

                TabItem tab = new TabItem();
                tab.Header = info.Title;
                tab.Content = editor;

                tabs.Items.Add(tab);
                tabs.SelectedItem = tab;
            }
            catch
            {
                isLoadingDocument = false;

                MessageBox.Show(
                    ukrainianLanguage ? "Не вдалося відкрити файл." : "Could not open the file.");
            }
        }

        private void Save_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            RichTextBox editor = GetEditor();

            if (editor == null)
            {
                MessageBox.Show(
                    ukrainianLanguage ? "Немає активного документа." : "There is no active document.");
                return;
            }

            SaveDocument(editor);
        }

        private bool SaveDocument(RichTextBox editor)
        {
            DocumentInfo info = editor.Tag as DocumentInfo;

            if (info == null)
                return false;

            if (string.IsNullOrWhiteSpace(info.FileName))
            {
                SaveFileDialog dialog = new SaveFileDialog();
                dialog.Filter = "RTF файл (*.rtf)|*.rtf";
                dialog.DefaultExt = "rtf";

                if (dialog.ShowDialog() != true)
                    return false;

                info.FileName = dialog.FileName;
                info.Title = Path.GetFileName(dialog.FileName);
            }

            try
            {
                TextRange range = new TextRange(editor.Document.ContentStart, editor.Document.ContentEnd);

                using (FileStream stream = new FileStream(info.FileName, FileMode.Create))
                {
                    range.Save(stream, DataFormats.Rtf);
                }

                info.IsChanged = false;
                UpdateTabHeader(editor);

                return true;
            }
            catch
            {
                MessageBox.Show(
                    ukrainianLanguage ? "Не вдалося зберегти файл." : "Could not save the file.");
                return false;
            }
        }

        private void btnBold_Click(object sender, RoutedEventArgs e)
        {
            if (isUpdatingPanel)
                return;

            RichTextBox editor = GetEditor();

            if (editor != null)
                EditingCommands.ToggleBold.Execute(null, editor);
        }

        private void btnItalic_Click(object sender, RoutedEventArgs e)
        {
            if (isUpdatingPanel)
                return;

            RichTextBox editor = GetEditor();

            if (editor != null)
                EditingCommands.ToggleItalic.Execute(null, editor);
        }

        private void btnUnderline_Click(object sender, RoutedEventArgs e)
        {
            if (isUpdatingPanel)
                return;

            RichTextBox editor = GetEditor();

            if (editor != null)
                EditingCommands.ToggleUnderline.Execute(null, editor);
        }

        private void cmbFontFamily_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isUpdatingPanel)
                return;

            RichTextBox editor = GetEditor();

            if (editor != null && cmbFontFamily.SelectedItem != null)
            {
                editor.Selection.ApplyPropertyValue(
                    Inline.FontFamilyProperty,
                    cmbFontFamily.SelectedItem);
            }
        }

        private void cmbFontSize_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFontSize();
        }

        private void cmbFontSize_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                ApplyFontSize();
        }

        private void cmbFontSize_LostFocus(object sender, RoutedEventArgs e)
        {
            ApplyFontSize();
        }

        private void ApplyFontSize()
        {
            if (isUpdatingPanel)
                return;

            RichTextBox editor = GetEditor();

            if (editor == null)
                return;

            double size;

            if (!double.TryParse(cmbFontSize.Text.Replace('.', ','), out size))
            {
                return;
            }

            if (size < 6 || size > 100)
            {
                MessageBox.Show(
                    ukrainianLanguage
                        ? "Розмір шрифту має бути від 6 до 100."
                        : "Font size must be from 6 to 100.");
                return;
            }

            editor.Selection.ApplyPropertyValue(Inline.FontSizeProperty, size);
        }

        private void btnLeft_Click(object sender, RoutedEventArgs e)
        {
            SetAlignment(TextAlignment.Left);
        }

        private void btnCenter_Click(object sender, RoutedEventArgs e)
        {
            SetAlignment(TextAlignment.Center);
        }

        private void btnRight_Click(object sender, RoutedEventArgs e)
        {
            SetAlignment(TextAlignment.Right);
        }

        private void SetAlignment(TextAlignment alignment)
        {
            RichTextBox editor = GetEditor();

            if (editor != null)
            {
                editor.Selection.ApplyPropertyValue(
                    Paragraph.TextAlignmentProperty,
                    alignment);
            }
        }

        private void btnImage_Click(object sender, RoutedEventArgs e)
        {
            RichTextBox editor = GetEditor();

            if (editor == null)
            {
                MessageBox.Show(
                    ukrainianLanguage ? "Спочатку створіть документ." : "Create a document first.");
                return;
            }

            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Зображення (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                BitmapImage image = new BitmapImage(new Uri(dialog.FileName));
                Clipboard.SetImage(image);
                editor.Paste();
            }
            catch
            {
                MessageBox.Show(
                    ukrainianLanguage ? "Не вдалося додати зображення." : "Could not add the image.");
            }
        }

        private void cmbLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            ComboBoxItem item = cmbLanguage.SelectedItem as ComboBoxItem;

            if (item == null)
                return;

            ukrainianLanguage = item.Content.ToString() == "Українська";
            UpdateLanguage();
        }

        private void UpdateLanguage()
        {
            if (ukrainianLanguage)
            {
                Title = "WPF редактор";

                btnNew.Content = "Новий";
                btnOpen.Content = "Відкрити";
                btnSave.Content = "Зберегти";
                btnClose.Content = "Закрити";

                lblFont.Text = "Шрифт:";
                lblSize.Text = "Розмір:";

                btnLeft.Content = "Ліворуч";
                btnCenter.Content = "Центр";
                btnRight.Content = "Праворуч";
                btnImage.Content = "Зображення";
            }
            else
            {
                Title = "WPF editor";

                btnNew.Content = "New";
                btnOpen.Content = "Open";
                btnSave.Content = "Save";
                btnClose.Content = "Close";

                lblFont.Text = "Font:";
                lblSize.Text = "Size:";

                btnLeft.Content = "Left";
                btnCenter.Content = "Center";
                btnRight.Content = "Right";
                btnImage.Content = "Image";
            }
        }

        private void tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateFormatPanel();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            foreach (TabItem tab in tabs.Items)
            {
                RichTextBox editor = tab.Content as RichTextBox;

                if (editor != null)
                {
                    tabs.SelectedItem = tab;

                    if (!AskToSave(editor))
                    {
                        e.Cancel = true;
                        return;
                    }
                }
            }

            base.OnClosing(e);
        }
    }
}