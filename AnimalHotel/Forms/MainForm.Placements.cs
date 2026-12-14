using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed partial class MainForm
{
    private bool _loadingPlacementRoomFilter;

    private TabPage BuildPlacementsTab()
    {
        var tab = new TabPage("Размещения")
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

        _placementsSearchBox = Ui.CreateTextBox(200);
        _placementsSearchBox.PlaceholderText = "ФИО или кличка";
        _placementsRoomCombo = Ui.CreateCombo(185);
        _placementsStatusCombo = Ui.CreateCombo(135);
        _placementsStatusCombo.Items.AddRange(new object[] { "Все", "Оформлен", "Заселён", "Завершено", "Отменено" });
        _placementsStatusCombo.SelectedIndex = 0;

        var findButton = Ui.CreateButton("Найти", (_, _) => LoadPlacements(), 80);
        var addButton = Ui.CreatePrimaryButton("Новое размещение", AddPlacementClick, 155);
        var checkInButton = Ui.CreateButton("Заселить", CheckInClick, 95);
        var checkOutButton = Ui.CreateButton("Выезд", CheckOutClick, 85);
        var cancelButton = Ui.CreateButton("Отмена заезда", CancelPlacementClick, 125);
        var payButton = Ui.CreateButton("Отметить оплату", MarkPaidClick, 135);
        var refreshButton = Ui.CreateButton("Обновить", (_, _) => RefreshOperationalData(), 95);

        flow.Controls.Add(Ui.CreateLabel("Поиск:", 52));
        flow.Controls.Add(_placementsSearchBox);
        flow.Controls.Add(findButton);
        flow.Controls.Add(Ui.CreateLabel("Номер:", 52));
        flow.Controls.Add(_placementsRoomCombo);
        flow.Controls.Add(Ui.CreateLabel("Статус:", 55));
        flow.Controls.Add(_placementsStatusCombo);
        flow.Controls.Add(addButton);
        flow.Controls.Add(checkInButton);
        flow.Controls.Add(checkOutButton);
        flow.Controls.Add(cancelButton);
        flow.Controls.Add(payButton);
        flow.Controls.Add(refreshButton);
        top.Controls.Add(flow);

        _placementsGrid = Ui.CreateGrid();
        _placementsGrid.Columns.Add(Ui.HiddenIdColumn());
        var clientIdColumn = Ui.TextColumn("ClientId", "ClientId", 10, true);
        clientIdColumn.Visible = false;
        _placementsGrid.Columns.Add(clientIdColumn);
        var roomIdColumn = Ui.TextColumn("RoomId", "RoomId", 10, true);
        roomIdColumn.Visible = false;
        _placementsGrid.Columns.Add(roomIdColumn);
        _placementsGrid.Columns.Add(Ui.TextColumn("Кличка животного", "Кличка животного", 125, true));
        _placementsGrid.Columns.Add(Ui.TextColumn("Владелец", "Владелец", 145, true));
        _placementsGrid.Columns.Add(Ui.TextColumn("Номер", "Номер", 90, true));
        _placementsGrid.Columns.Add(DateColumn("План заезда", "План заезда", 90));
        _placementsGrid.Columns.Add(DateColumn("План выезда", "План выезда", 90));
        _placementsGrid.Columns.Add(DateColumn("Факт заезда", "Факт заезда", 120));
        _placementsGrid.Columns.Add(DateColumn("Факт выезда", "Факт выезда", 120));
        var priceColumn = Ui.TextColumn("Цена за сутки", "Цена за сутки", 95, true);
        priceColumn.DefaultCellStyle.Format = "N2";
        _placementsGrid.Columns.Add(priceColumn);
        var totalColumn = Ui.TextColumn("Итоговая сумма", "Итоговая сумма", 105, true);
        totalColumn.DefaultCellStyle.Format = "N2";
        _placementsGrid.Columns.Add(totalColumn);
        _placementsGrid.Columns.Add(Ui.TextColumn("Статус", "Статус", 90, true));
        _placementsGrid.Columns.Add(Ui.TextColumn("Оплата", "Оплата", 105, true));
        _placementsGrid.Columns.Add(DateColumn("Дата оплаты", "Дата оплаты", 100));
        var isPaidColumn = Ui.TextColumn("IsPaid", "IsPaid", 10, true);
        isPaidColumn.Visible = false;
        _placementsGrid.Columns.Add(isPaidColumn);

        _placementsSearchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadPlacements();
            }
        };
        _placementsStatusCombo.SelectedIndexChanged += (_, _) => LoadPlacements();
        _placementsRoomCombo.SelectedIndexChanged += (_, _) =>
        {
            if (!_loadingPlacementRoomFilter) LoadPlacements();
        };

        tab.Controls.Add(_placementsGrid);
        tab.Controls.Add(top);
        return tab;
    }

    private static DataGridViewTextBoxColumn DateColumn(string name, string header, int width)
    {
        var column = Ui.TextColumn(name, header, width, true);
        column.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
        return column;
    }

    private void LoadPlacementRoomFilter()
    {
        if (_placementsRoomCombo == null) return;
        _loadingPlacementRoomFilter = true;
        try
        {
            var previousId = (_placementsRoomCombo.SelectedItem as LookupItem)?.Id ?? 0;
            var items = new List<LookupItem> { new() { Id = 0, Text = "Все номера" } };
            var rooms = RoomRepository.GetForCombo();
            foreach (DataRow row in rooms.Rows)
            {
                items.Add(new LookupItem
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Text = Convert.ToString(row["Name"]),
                    Price = Convert.ToDecimal(row["PricePerDay"])
                });
            }

            _placementsRoomCombo.DataSource = null;
            _placementsRoomCombo.DataSource = items;
            _placementsRoomCombo.DisplayMember = nameof(LookupItem.Text);
            _placementsRoomCombo.ValueMember = nameof(LookupItem.Id);

            var index = items.FindIndex(x => x.Id == previousId);
            _placementsRoomCombo.SelectedIndex = index >= 0 ? index : 0;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить список номеров.\n\n" + ex.Message);
        }
        finally
        {
            _loadingPlacementRoomFilter = false;
        }
    }

    private void LoadPlacements()
    {
        if (_placementsGrid == null) return;
        try
        {
            var roomId = (_placementsRoomCombo?.SelectedItem as LookupItem)?.Id ?? 0;
            var table = PlacementRepository.GetAll(_placementsSearchBox?.Text, roomId,
                Convert.ToString(_placementsStatusCombo?.SelectedItem));
            _placementsGrid.DataSource = table;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить размещения.\n\n" + ex.Message);
        }
    }

    private void AddPlacementClick(object sender, EventArgs e)
    {
        using var form = new PlacementCreateForm();
        if (form.ShowDialog(this) != DialogResult.OK) return;
        RefreshOperationalData();
    }

    private void CheckInClick(object sender, EventArgs e)
    {
        var row = SelectedRow(_placementsGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите размещение.");
            return;
        }

        var status = Ui.StringValue(row, "Статус");
        if (status != PlacementRepository.StatusPending)
        {
            Ui.ShowError(this, "Заселить можно только размещение в статусе «Оформлен».");
            return;
        }

        var animal = Ui.StringValue(row, "Кличка животного");
        var owner = Ui.StringValue(row, "Владелец");
        var room = Ui.StringValue(row, "Номер");
        if (!Ui.Confirm(this, $"Заселить {animal} ({owner}) в номер «{room}»?", "Заселение"))
            return;

        try
        {
            PlacementRepository.CheckIn(Ui.IntValue(row, "Id"));
            Ui.ShowInfo(this, "Животное успешно заселено.");
            RefreshOperationalData();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void CheckOutClick(object sender, EventArgs e)
    {
        var row = SelectedRow(_placementsGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите размещение.");
            return;
        }

        if (Ui.StringValue(row, "Статус") != PlacementRepository.StatusCheckedIn)
        {
            Ui.ShowError(this, "Выезд доступен только для размещения в статусе «Заселён».");
            return;
        }

        if (!Ui.BoolValue(row, "IsPaid"))
        {
            Ui.ShowError(this, "Выезд запрещён: сначала отметьте оплату размещения.");
            return;
        }

        try
        {
            var preview = PlacementRepository.GetCheckoutPreview(Ui.IntValue(row, "Id"));
            var message =
                $"Оформить выезд?\n\n" +
                $"Животное: {preview.AnimalName}\n" +
                $"Владелец: {preview.OwnerName}\n" +
                $"Номер: {preview.RoomName}\n\n" +
                $"Фактический заезд: {preview.ActualCheckIn:dd.MM.yyyy HH:mm}\n" +
                $"Фактический выезд: {preview.ActualCheckOut:dd.MM.yyyy HH:mm}\n" +
                $"Суток: {preview.Days}\n" +
                $"Цена за сутки: {preview.PricePerDay:N2} руб.\n\n" +
                $"ИТОГО К ОПЛАТЕ: {preview.TotalAmount:N2} руб.\n\n" +
                "После подтверждения сумма будет зафиксирована в размещении.";

            if (!Ui.Confirm(this, message, "Выезд и расчёт стоимости"))
                return;

            var result = PlacementRepository.Checkout(Ui.IntValue(row, "Id"));
            Ui.ShowInfo(this,
                $"Выезд оформлен.\n\nИтоговая сумма: {result.TotalAmount:N2} руб. " +
                $"({result.Days} сут. × {result.PricePerDay:N2} руб.)");
            RefreshOperationalData();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void CancelPlacementClick(object sender, EventArgs e)
    {
        var row = SelectedRow(_placementsGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите размещение.");
            return;
        }

        if (Ui.StringValue(row, "Статус") != PlacementRepository.StatusPending)
        {
            Ui.ShowError(this, "Отменить можно только заезд в статусе «Оформлен».");
            return;
        }

        var animal = Ui.StringValue(row, "Кличка животного");
        var owner = Ui.StringValue(row, "Владелец");
        if (!Ui.Confirm(this, $"Отменить заезд {animal} ({owner})?", "Отмена заезда"))
            return;

        try
        {
            PlacementRepository.Cancel(Ui.IntValue(row, "Id"));
            Ui.ShowInfo(this, "Заезд отменён.");
            RefreshOperationalData();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void MarkPaidClick(object sender, EventArgs e)
    {
        var row = SelectedRow(_placementsGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите размещение.");
            return;
        }

        MarkPaidForRow(row);
    }

    private void MarkPaidForRow(DataRowView row)
    {
        if (Ui.StringValue(row, "Статус") != PlacementRepository.StatusCheckedIn)
        {
            Ui.ShowError(this, "Оплату можно отметить для размещения в статусе «Заселён».");
            return;
        }
        if (Ui.BoolValue(row, "IsPaid"))
        {
            Ui.ShowInfo(this, "Оплата уже отмечена.");
            return;
        }

        var animal = Ui.StringValue(row, "Кличка животного");
        var owner = Ui.StringValue(row, "Владелец");
        if (!Ui.Confirm(this,
                $"Отметить оплату для {animal} ({owner})?\n\n" +
                "Итоговая сумма будет рассчитана и зафиксирована при выезде.",
                "Отметка оплаты"))
            return;

        try
        {
            PlacementRepository.MarkPaid(Ui.IntValue(row, "Id"));
            Ui.ShowInfo(this, "Оплата отмечена.");
            RefreshOperationalData();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
