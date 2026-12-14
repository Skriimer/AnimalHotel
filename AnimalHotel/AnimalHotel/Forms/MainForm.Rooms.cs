using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed partial class MainForm
{
    private TabPage BuildRoomsTab()
    {
        var tab = new TabPage("Номера")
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

        _roomsSearchBox = Ui.CreateTextBox(200);
        _roomsSearchBox.PlaceholderText = "Название номера";
        _roomsStatusCombo = Ui.CreateCombo(130);
        _roomsStatusCombo.Items.AddRange(new object[] { "Все", "Свободен", "Занят" });
        _roomsStatusCombo.SelectedIndex = 0;

        var findButton = Ui.CreateButton("Найти", (_, _) => LoadRooms(), 85);
        var addButton = Ui.CreatePrimaryButton("Добавить номер", AddRoomClick, 145);
        var refreshButton = Ui.CreateButton("Обновить", (_, _) => RefreshOperationalData(), 100);

        flow.Controls.Add(Ui.CreateLabel("Поиск:", 52));
        flow.Controls.Add(_roomsSearchBox);
        flow.Controls.Add(findButton);
        flow.Controls.Add(Ui.CreateLabel("Статус:", 55));
        flow.Controls.Add(_roomsStatusCombo);
        flow.Controls.Add(addButton);
        if (_user.IsAdmin)
        {
            var deleteButton = Ui.CreateButton("Удалить", DeleteRoomClick, 100);
            flow.Controls.Add(deleteButton);
        }
        flow.Controls.Add(refreshButton);
        top.Controls.Add(flow);

        _roomsGrid = Ui.CreateGrid();
        _roomsGrid.EditMode = DataGridViewEditMode.EditOnEnter;
        _roomsGrid.Columns.Add(Ui.HiddenIdColumn());
        _roomsGrid.Columns.Add(Ui.TextColumn("Номер", "Номер", 260));
        var priceColumn = Ui.TextColumn("Цена за сутки", "Цена за сутки", 160);
        priceColumn.DefaultCellStyle.Format = "N2";
        priceColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        _roomsGrid.Columns.Add(priceColumn);
        _roomsGrid.Columns.Add(Ui.TextColumn("Статус", "Статус", 130, true));

        _roomsGrid.CellBeginEdit += RoomsGridCellBeginEdit;
        _roomsGrid.CellEndEdit += RoomsGridCellEndEdit;
        _roomsGrid.DataError += GridDataError;
        _roomsGrid.KeyDown += RoomsGridKeyDown;

        _roomsSearchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadRooms();
            }
        };
        _roomsStatusCombo.SelectedIndexChanged += (_, _) => LoadRooms();

        tab.Controls.Add(_roomsGrid);
        tab.Controls.Add(top);
        return tab;
    }

    private void LoadRooms()
    {
        if (_roomsGrid == null) return;
        try
        {
            var table = RoomRepository.GetAll(_roomsSearchBox?.Text, Convert.ToString(_roomsStatusCombo?.SelectedItem));
            _roomsGrid.DataSource = table;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить номера.\n\n" + ex.Message);
        }
    }

    private void AddRoomClick(object sender, EventArgs e)
    {
        using var form = new RoomEditForm();
        if (form.ShowDialog(this) != DialogResult.OK) return;
        LoadRooms();
        LoadPlacementRoomFilter();
    }

    private void DeleteRoomClick(object sender, EventArgs e)
    {
        if (!_user.IsAdmin)
        {
            Ui.ShowError(this, "Удаление записей доступно только администратору.");
            return;
        }

        var row = SelectedRow(_roomsGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите номер для удаления.");
            return;
        }

        var id = Ui.IntValue(row, "Id");
        var name = Ui.StringValue(row, "Номер");

        if (!Ui.Confirm(this,
                $"Удалить номер «{name}»?\n\nНомер будет скрыт из списков, но сохранится в истории и отчётах.",
                "Удаление номера"))
            return;

        try
        {
            RoomRepository.Delete(id);
            LoadRooms();
            LoadPlacementRoomFilter();
            LoadPlacements();
            LoadPayments();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void RoomsGridCellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
    {
        if (e.RowIndex < 0) return;
        if (_roomsGrid.Rows[e.RowIndex].DataBoundItem is DataRowView row)
            _roomSnapshot = (object[])row.Row.ItemArray.Clone();
        _suppressRoomEdit = false;
    }

    private void RoomsGridCellEndEdit(object sender, DataGridViewCellEventArgs e)
    {
        if (_suppressRoomEdit || _roomSnapshot == null || e.RowIndex < 0) return;
        if (_roomsGrid.Rows[e.RowIndex].DataBoundItem is not DataRowView row) return;

        if (_roomSnapshot.SequenceEqual(row.Row.ItemArray))
        {
            _roomSnapshot = null;
            return;
        }

        try
        {
            var id = Ui.IntValue(row, "Id");
            var name = Ui.StringValue(row, "Номер");
            var price = Ui.DecimalValue(row, "Цена за сутки");
            RoomRepository.Update(id, name, price);
            _roomSnapshot = null;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
            _suppressRoomEdit = true;
            try
            {
                row.Row.ItemArray = (object[])_roomSnapshot.Clone();
            }
            finally
            {
                _suppressRoomEdit = false;
                _roomSnapshot = null;
            }
        }
    }

    private void RoomsGridKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Delete || _roomsGrid.IsCurrentCellInEditMode) return;
        e.Handled = true;
        e.SuppressKeyPress = true;
        DeleteRoomClick(sender, EventArgs.Empty);
    }
}
