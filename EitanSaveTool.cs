using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfTextBox = System.Windows.Controls.TextBox;
using WpfGrid = System.Windows.Controls.Grid;
using WpfLabel = System.Windows.Controls.Label;
using WpfButton = System.Windows.Controls.Button;

namespace EitanSaveTool
{
    // ─── RIBBON PANEL ───────────────────────────────────────────────────────
    public class App : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication app)
        {
            app.CreateRibbonTab("EitanSaveTool");
            RibbonPanel panel = app.CreateRibbonPanel("EitanSaveTool", "EitanSaveTool");

            PushButtonData buttonData = new PushButtonData(
                "EitanSaveAs",
                "Save Design",
                typeof(App).Assembly.Location,
                "EitanSaveTool.SaveDesignCommand"
            );

            buttonData.ToolTip = "Saves the Revit file to the project folder in Dropbox.";
            panel.AddItem(buttonData);
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication app) => Result.Succeeded;
    }

    // ─── COMANDO PRINCIPAL ──────────────────────────────────────────────────
    [Transaction(TransactionMode.Manual)]
    public class SaveDesignCommand : IExternalCommand
    {
        private static string DropboxBase => GetDropboxProjectsPath();

        private static string GetDropboxProjectsPath()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            string[] candidates = new[]
            {
                Path.Combine(userProfile, "Q Dropbox", "3D Projects"),
                Path.Combine(userProfile, "Dropbox (Q)", "3D Projects"),
                Path.Combine(userProfile, "Dropbox", "3D Projects"),
            };

            foreach (string c in candidates)
                if (Directory.Exists(c)) return c;

            return candidates[0];
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            // 1. Extraer nombre del proyecto del título del archivo Revit
            string docTitle = commandData.Application.ActiveUIDocument.Document.Title;
            string projectName = ExtractProjectName(docTitle);

            // 2. Buscar carpetas en Dropbox que coincidan con el nombre del proyecto
            List<string> matchingFolders = FindProjectFolders(projectName);

            if (matchingFolders.Count == 0)
            {
                TaskDialog.Show("EitanSaveTool",
                    $"No project folder found in Dropbox for:\n\"{projectName}\"\n\nMake sure the project folder exists in:\n{DropboxBase}");
                return Result.Failed;
            }

            string projectFolder;
            if (matchingFolders.Count == 1)
            {
                projectFolder = matchingFolders[0];
            }
            else
            {
                // Múltiples carpetas — pedir al usuario que elija
                var picker = new FolderPickerDialog(matchingFolders);
                bool? pickerResult = picker.ShowDialog();
                if (pickerResult != true) return Result.Cancelled;
                projectFolder = picker.SelectedFolder;
            }

            // 3. Leer Design ID desde Qbiq
            string designId = GetDesignIdFromQbiqAddin(commandData.Application);

            // 4. Si no hay Design ID, pedirlo al usuario
            if (string.IsNullOrWhiteSpace(designId))
            {
                var dialog = new DesignIdDialog("", projectName);
                bool? dlgResult = dialog.ShowDialog();
                if (dlgResult != true) return Result.Cancelled;
                designId = dialog.DesignId;
            }

            // 5. Guardar — formato: ProjectName_DesignID.rvt
            string fileName = $"{projectName}_{designId}.rvt";
            string fullPath = Path.Combine(projectFolder, fileName);

            try
            {
                SaveAsOptions options = new SaveAsOptions { OverwriteExistingFile = true };
                commandData.Application.ActiveUIDocument.Document.SaveAs(fullPath, options);
                TaskDialog.Show("EitanSaveTool", $"✅ File saved:\n{fullPath}");
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Error", $"Could not save the file:\n{ex.Message}");
                return Result.Failed;
            }

            return Result.Succeeded;
        }

        // "Capitalica - Pilot NFP_42913"    → "Capitalica - Pilot"
        // "Amex Test Fit L39_77762429190001" → "Amex Test Fit L39"
        private string ExtractProjectName(string docTitle)
        {
            int idx = docTitle.IndexOf(" NFP_", StringComparison.OrdinalIgnoreCase);
            if (idx > 0) return docTitle.Substring(0, idx).Trim();

            idx = docTitle.IndexOf("_NFP_", StringComparison.OrdinalIgnoreCase);
            if (idx > 0) return docTitle.Substring(0, idx).Trim();

            // Termina en _XXXXXXXXXX (Design ID de Qbiq, 10+ dígitos)
            int lastUnderscore = docTitle.LastIndexOf('_');
            if (lastUnderscore > 0)
            {
                string suffix = docTitle.Substring(lastUnderscore + 1);
                if (suffix.Length >= 10 && long.TryParse(suffix, out _))
                    return docTitle.Substring(0, lastUnderscore).Trim();
            }

            return docTitle.Trim();
        }

        private List<string> FindProjectFolders(string projectName)
        {
            var matches = new List<string>();
            if (!Directory.Exists(DropboxBase)) return matches;

            foreach (string folder in Directory.GetDirectories(DropboxBase))
            {
                string folderName = Path.GetFileName(folder);
                if (folderName.Equals(projectName, StringComparison.OrdinalIgnoreCase) ||
                    folderName.StartsWith(projectName + "_", StringComparison.OrdinalIgnoreCase))
                    matches.Add(folder);
            }
            return matches;
        }

        private string GetDesignIdFromQbiqAddin(UIApplication app)
        {
            try
            {
                foreach (RibbonPanel panel in app.GetRibbonPanels("Qbiq"))
                {
                    foreach (RibbonItem item in panel.GetItems())
                    {
                        if (item is Autodesk.Revit.UI.TextBox tb && tb.Name.ToLower().Contains("design"))
                            return tb.Value?.ToString() ?? "";
                    }
                }
            }
            catch { }
            return "";
        }
    }

    // ─── DIÁLOGO: ELEGIR CARPETA ────────────────────────────────────────────
    public class FolderPickerDialog : Window
    {
        public string SelectedFolder { get; private set; }

        public FolderPickerDialog(List<string> folders)
        {
            Title = "EitanSaveTool — Select project";
            Width = 480;
            Height = 200;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;

            var stack = new StackPanel { Margin = new Thickness(20) };

            stack.Children.Add(new WpfLabel
            {
                Content = "Multiple folders found. Which one do you want to save to?",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var listBox = new ListBox { Margin = new Thickness(0, 0, 0, 10) };
            foreach (string folder in folders)
                listBox.Items.Add(Path.GetFileName(folder));
            listBox.SelectedIndex = 0;

            void Confirm()
            {
                if (listBox.SelectedIndex < 0) return;
                SelectedFolder = folders[listBox.SelectedIndex];
                DialogResult = true;
                Close();
            }

            listBox.MouseDoubleClick += (s, e) => Confirm();
            listBox.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) Confirm(); };

            stack.Children.Add(listBox);

            var btn = new WpfButton
            {
                Content = "💾 Save here",
                Padding = new Thickness(10, 5, 10, 5),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            btn.Click += (s, e) => Confirm();
            stack.Children.Add(btn);

            Content = stack;
        }
    }

    // ─── DIÁLOGO: SOLO DESIGN ID ────────────────────────────────────────────
    public class DesignIdDialog : Window
    {
        public string DesignId { get; private set; } = string.Empty;

        private WpfTextBox _designIdBox;

        public DesignIdDialog(string prefilledDesignId, string projectName)
        {
            Title = "EitanSaveTool";
            Width = 420;
            Height = 175;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;

            var grid = new WpfGrid { Margin = new Thickness(20) };
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });
            grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(100) });
            grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition());

            var lblDesign = new WpfLabel { Content = "Design ID:", VerticalAlignment = VerticalAlignment.Center };
            WpfGrid.SetRow(lblDesign, 0); WpfGrid.SetColumn(lblDesign, 0);

            _designIdBox = new WpfTextBox
            {
                Text = prefilledDesignId,
                Margin = new Thickness(0, 5, 0, 5),
                Padding = new Thickness(4)
            };
            WpfGrid.SetRow(_designIdBox, 0); WpfGrid.SetColumn(_designIdBox, 1);

            var lblPreview = new WpfLabel
            {
                Content = !string.IsNullOrEmpty(prefilledDesignId) ? $"→ {projectName}_{prefilledDesignId}.rvt" : "",
                Foreground = System.Windows.Media.Brushes.Gray,
                FontSize = 11
            };
            WpfGrid.SetRow(lblPreview, 1); WpfGrid.SetColumnSpan(lblPreview, 2);

            _designIdBox.TextChanged += (s, e) =>
            {
                string d = _designIdBox.Text.Trim();
                lblPreview.Content = !string.IsNullOrEmpty(d) ? $"→ {projectName}_{d}.rvt" : "";
            };

            var btnSave = new WpfButton
            {
                Content = "💾 Save As",
                Margin = new Thickness(0, 10, 0, 0),
                Padding = new Thickness(10, 5, 10, 5),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            WpfGrid.SetRow(btnSave, 2); WpfGrid.SetColumnSpan(btnSave, 2);
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_designIdBox.Text))
                {
                    MessageBox.Show("Please enter the Design ID.", "EitanSaveTool");
                    return;
                }
                DesignId = _designIdBox.Text.Trim();
                DialogResult = true;
                Close();
            };

            grid.Children.Add(lblDesign);
            grid.Children.Add(_designIdBox);
            grid.Children.Add(lblPreview);
            grid.Children.Add(btnSave);

            Content = grid;
        }
    }
}
