using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed partial class MainForm
{
    private TabPage BuildPaymentsTab()
    {
        var tab = new TabPage("Оплаты")
        {
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = new Padding(8)
        };

        var top = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = Color.White,
            Padding = new Padding(8)
        };
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(2, 4, 2, 2)
        };

        _paymentsSearchBox = Ui.CreateTextBox(220);
        _paymentsSearchBox.PlaceholderText = "ФИО или кличка";
        _paymentsStateCombo = Ui.CreateCombo(140);
        _paymentsStateCombo.Items.AddRange(new object[] { "Все", "Оплачено", "Не оплачено" });
        _paymentsStateCombo.SelectedIndex = 0;

        var findButton = Ui.CreateButton("Найти", (_, _) => LoadPayments(), 85);
        var markButton = Ui.CreatePrimaryButton("Отметить оплату", MarkSelectedPaymentClick, 150);
        var refreshButton = Ui.CreateButton("Обновить", (_, _) => RefreshOperationalData(), 100);

        flow.Controls.Add(Ui.CreateLabel("Поиск:", 52));
        flow.Controls.Add(_paymentsSearchBox);
        flow.Controls.Add(findButton);
        flow.Controls.Add(Ui.CreateLabel("Оплата:", 58));
        flow.Controls.Add(_paymentsStateCombo);
        flow.Controls.Add(markButton);
        flow.Controls.Add(refreshButton);
        top.Controls.Add(flow);

        _paymentsGrid = Ui.CreateGrid();
        _paymentsGrid.Columns.Add(Ui.HiddenIdColumn());
        _paymentsGrid.Columns.Add(Ui.TextColumn("Кличка животного", "Кличка животного", 135, true));
        _paymentsGrid.Columns.Add(Ui.TextColumn("Владелец", "Владелец", 170, true));
        _paymentsGrid.Columns.Add(Ui.TextColumn("Номер", "Номер", 100, true));
        _paymentsGrid.Columns.Add(DateColumn("Факт заезда", "Факт заезда", 125));
        _paymentsGrid.Columns.Add(DateColumn("Факт выезда", "Факт выезда", 125));
        var totalColumn = Ui.TextColumn("Итоговая сумма", "Итоговая сумма", 120, true);
        totalColumn.DefaultCellStyle.Format = "N2";
        _paymentsGrid.Columns.Add(totalColumn);
        _paymentsGrid.Columns.Add(Ui.TextColumn("Статус", "Статус", 100, true));
        _paymentsGrid.Columns.Add(Ui.TextColumn("Оплата", "Оплата", 110, true));
        var paidDateColumn = Ui.TextColumn("Дата оплаты", "Дата оплаты", 105, true);
        paidDateColumn.DefaultCellStyle.Format = "dd.MM.yyyy";
        _paymentsGrid.Columns.Add(paidDateColumn);

        _paymentsSearchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadPayments();
            }
        };
        _paymentsStateCombo.SelectedIndexChanged += (_, _) => LoadPayments();

        tab.Controls.Add(_paymentsGrid);
        tab.Controls.Add(top);
        return tab;
    }

    private void LoadPayments()
    {
        if (_paymentsGrid == null) return;
        try
        {
            var table = PlacementRepository.GetPayments(_paymentsSearchBox?.Text,
                Convert.ToString(_paymentsStateCombo?.SelectedItem));
            _paymentsGrid.DataSource = table;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить оплаты.\n\n" + ex.Message);
        }
    }

    private void MarkSelectedPaymentClick(object sender, EventArgs e)
    {
        var row = SelectedRow(_paymentsGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите размещение в списке оплат.");
            return;
        }

        MarkPaidForRow(row);
    }
}
