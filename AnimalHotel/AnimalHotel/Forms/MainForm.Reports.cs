using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed partial class MainForm
{
    private TabPage BuildReportsTab()
    {
        var tab = new TabPage("Отчёты")
        {
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = new Padding(8)
        };

        var top = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            BackColor = Color.White,
            Padding = new Padding(8)
        };
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(2, 4, 2, 2)
        };

        _reportTypeCombo = Ui.CreateCombo(240);
        _reportTypeCombo.Items.AddRange(new object[]
        {
            "Занятые номера",
            "Размещения за период",
            "Сумма оплат за период"
        });
        _reportTypeCombo.SelectedIndex = 0;

        _reportFromPicker = new DateTimePicker
        {
            Width = 125,
            Format = DateTimePickerFormat.Short,
            Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
        };
        _reportToPicker = new DateTimePicker
        {
            Width = 125,
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today
        };

        var buildButton = Ui.CreatePrimaryButton("Сформировать", (_, _) => BuildReport(), 135);
        _reportExportButton = Ui.CreateButton("Экспорт в PDF", ExportReportClick, 135);
        _reportExportButton.Enabled = false;

        flow.Controls.Add(Ui.CreateLabel("Отчёт:", 50));
        flow.Controls.Add(_reportTypeCombo);
        flow.Controls.Add(Ui.CreateLabel("С:", 22));
        flow.Controls.Add(_reportFromPicker);
        flow.Controls.Add(Ui.CreateLabel("По:", 28));
        flow.Controls.Add(_reportToPicker);
        flow.Controls.Add(buildButton);
        flow.Controls.Add(_reportExportButton);
        top.Controls.Add(flow);

        _reportGrid = Ui.CreateGrid();
        _reportGrid.AutoGenerateColumns = true;
        _reportGrid.ReadOnly = true;
        _reportGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _reportSummaryLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(70, 78, 88)
        };

        _reportTypeCombo.SelectedIndexChanged += (_, _) =>
        {
            UpdateReportDateControls();
            BuildReport();
        };

        tab.Controls.Add(_reportGrid);
        tab.Controls.Add(_reportSummaryLabel);
        tab.Controls.Add(top);
        UpdateReportDateControls();
        return tab;
    }

    private void UpdateReportDateControls()
    {
        if (_reportTypeCombo == null || _reportFromPicker == null || _reportToPicker == null) return;
        var periodEnabled = _reportTypeCombo.SelectedIndex != 0;
        _reportFromPicker.Enabled = periodEnabled;
        _reportToPicker.Enabled = periodEnabled;
    }

    private void BuildReport()
    {
        if (_reportGrid == null) return;

        try
        {
            var reportIndex = _reportTypeCombo.SelectedIndex;
            var from = _reportFromPicker.Value.Date;
            var to = _reportToPicker.Value.Date;

            if (reportIndex != 0 && from > to)
            {
                Ui.ShowError(this, "Начало периода не может быть позже окончания.");
                return;
            }

            _reportGrid.DataSource = null;
            _reportGrid.Columns.Clear();

            if (reportIndex == 0)
            {
                _reportData = ReportRepository.GetOccupiedRooms();
                _reportTitle = "Занятые номера";
                _reportSubtitle = $"Текущее состояние на {DateTime.Now:dd.MM.yyyy HH:mm}";
                _reportTotal = null;
                _reportSummaryLabel.Text = $"Занятых номеров: {_reportData.Rows.Count}";
            }
            else if (reportIndex == 1)
            {
                _reportData = ReportRepository.GetPlacements(from, to);
                _reportTitle = "Размещения за период";
                _reportSubtitle = $"Период: с {from:dd.MM.yyyy} по {to:dd.MM.yyyy}. Отменённые размещения не включены.";
                _reportTotal = null;
                _reportSummaryLabel.Text = $"Размещений: {_reportData.Rows.Count}";
            }
            else
            {
                _reportData = ReportRepository.GetPayments(from, to);
                _reportTitle = "Сумма оплат за период";
                _reportSubtitle = $"Период оплат: с {from:dd.MM.yyyy} по {to:dd.MM.yyyy}. Отменённые размещения не включены.";
                decimal total = 0m;
                foreach (DataRow row in _reportData.Rows)
                {
                    if (row["Сумма"] != DBNull.Value)
                        total += Convert.ToDecimal(row["Сумма"]);
                }
                _reportTotal = total;
                _reportSummaryLabel.Text = $"Платежей: {_reportData.Rows.Count}. Итого: {total:N2} руб.";
            }

            _reportGrid.DataSource = _reportData;
            Ui.FormatReportGrid(_reportGrid);
            _reportGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _reportExportButton.Enabled = true;
        }
        catch (Exception ex)
        {
            _reportData = null;
            _reportExportButton.Enabled = false;
            _reportSummaryLabel.Text = string.Empty;
            Ui.ShowError(this, "Не удалось сформировать отчёт.\n\n" + ex.Message);
        }
    }

    private void ExportReportClick(object sender, EventArgs e)
    {
        if (_reportData == null)
        {
            Ui.ShowInfo(this, "Сначала сформируйте отчёт.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "PDF-файлы (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            AddExtension = true,
            FileName = $"{SanitizeFileName(_reportTitle)}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            ReportPdfExporter.Export(_reportData, _reportTitle, _reportSubtitle, dialog.FileName, _reportTotal);
            AuditService.Log("Экспорт отчёта", "Отчёты", $"Отчёт «{_reportTitle}» экспортирован в PDF: {dialog.FileName}");
            Ui.ShowInfo(this, "Отчёт сохранён в PDF:\n" + dialog.FileName);
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось сохранить PDF.\n\n" + ex.Message);
        }
    }

    private static string SanitizeFileName(string value)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
            value = value.Replace(invalid, '_');
        return string.IsNullOrWhiteSpace(value) ? "Отчёт" : value;
    }
}
