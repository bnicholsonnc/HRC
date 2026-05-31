using HRC.Models;
using System.Collections.Generic;
using System.IO;
using System.Windows;

namespace HRC;

public partial class ImportPreviewWindow : Window
{
    private readonly List<Contact> _contacts;

    public ImportPreviewWindow(List<Contact> contacts, string[] filePaths)
    {
        InitializeComponent();
        _contacts = contacts;
        PreviewGrid.ItemsSource = contacts;

        var fileNames = string.Join(", ", filePaths.Select(Path.GetFileName));
        TbTitle.Text = $"Preview — {fileNames}";
        TbSubtitle.Text = $"Review the contacts below before importing. Duplicates will be added as separate entries.";
        TbCount.Text = $"{contacts.Count} contact{(contacts.Count == 1 ? "" : "s")} found";
        BtnImport.Content = $"Import {contacts.Count}";
    }

    private void BtnImport_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
