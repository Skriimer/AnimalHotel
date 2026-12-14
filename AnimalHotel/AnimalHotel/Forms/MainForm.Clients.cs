using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed partial class MainForm
{
    private TabPage BuildClientsTab()
    {
        var tab = new TabPage("Клиенты и животные")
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

        _clientsSearchBox = Ui.CreateTextBox(220);
        _clientsSearchBox.PlaceholderText = "ФИО, телефон или кличка";
        _clientsStatusCombo = Ui.CreateCombo(130);
        _clientsStatusCombo.Items.AddRange(new object[] { "Все", "В хостеле", "Дома" });
        _clientsStatusCombo.SelectedIndex = 0;

        var findButton = Ui.CreateButton("Найти", (_, _) => LoadClients(), 85);
        var addButton = Ui.CreatePrimaryButton("Добавить", AddClientClick, 115);
        var refreshButton = Ui.CreateButton("Обновить", (_, _) => RefreshOperationalData(), 100);

        flow.Controls.Add(Ui.CreateLabel("Поиск:", 52));
        flow.Controls.Add(_clientsSearchBox);
        flow.Controls.Add(findButton);
        flow.Controls.Add(Ui.CreateLabel("Статус:", 55));
        flow.Controls.Add(_clientsStatusCombo);
        flow.Controls.Add(addButton);
        if (_user.IsAdmin)
        {
            var deleteButton = Ui.CreateButton("Удалить", DeleteClientClick, 100);
            flow.Controls.Add(deleteButton);
        }
        flow.Controls.Add(refreshButton);
        top.Controls.Add(flow);

        _clientsGrid = Ui.CreateGrid();
        _clientsGrid.EditMode = DataGridViewEditMode.EditOnEnter;
        _clientsGrid.Columns.Add(Ui.HiddenIdColumn());
        _clientsGrid.Columns.Add(Ui.TextColumn("ФИО владельца", "ФИО владельца", 170));
        _clientsGrid.Columns.Add(Ui.TextColumn("Телефон", "Телефон", 120));
        _clientsGrid.Columns.Add(Ui.TextColumn("Email", "Email", 150));
        _clientsGrid.Columns.Add(Ui.TextColumn("Адрес", "Адрес", 160));
        _clientsGrid.Columns.Add(Ui.TextColumn("Кличка животного", "Кличка животного", 130));
        _clientsGrid.Columns.Add(Ui.TextColumn("Вид", "Вид", 95));
        _clientsGrid.Columns.Add(Ui.TextColumn("Порода", "Порода", 105));
        _clientsGrid.Columns.Add(Ui.TextColumn("Возраст / дата рождения", "Возраст / дата рождения", 125));
        _clientsGrid.Columns.Add(Ui.TextColumn("Особые отметки", "Особые отметки", 160));
        _clientsGrid.Columns.Add(Ui.TextColumn("Статус", "Статус", 90, true));
        var deletedColumn = Ui.TextColumn("IsDeleted", "IsDeleted", 10, true);
        deletedColumn.Visible = false;
        _clientsGrid.Columns.Add(deletedColumn);

        _clientsGrid.CellBeginEdit += ClientsGridCellBeginEdit;
        _clientsGrid.CellEndEdit += ClientsGridCellEndEdit;
        _clientsGrid.DataError += GridDataError;
        _clientsGrid.KeyDown += ClientsGridKeyDown;

        _clientsSearchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadClients();
            }
        };
        _clientsStatusCombo.SelectedIndexChanged += (_, _) => LoadClients();

        tab.Controls.Add(_clientsGrid);
        tab.Controls.Add(top);
        return tab;
    }

    private void LoadClients()
    {
        if (_clientsGrid == null) return;
        try
        {
            var table = ClientRepository.GetAll(_clientsSearchBox?.Text, Convert.ToString(_clientsStatusCombo?.SelectedItem));
            _clientsGrid.DataSource = table;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить клиентов.\n\n" + ex.Message);
        }
    }

    private void AddClientClick(object sender, EventArgs e)
    {
        using var form = new ClientEditForm();
        if (form.ShowDialog(this) != DialogResult.OK) return;
        LoadClients();
        LoadPlacements();
        LoadPayments();
    }

    private void DeleteClientClick(object sender, EventArgs e)
    {
        if (!_user.IsAdmin)
        {
            Ui.ShowError(this, "Удаление записей доступно только администратору.");
            return;
        }

        var row = SelectedRow(_clientsGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите запись для удаления.");
            return;
        }

        var id = Ui.IntValue(row, "Id");
        var fullName = Ui.StringValue(row, "ФИО владельца");
        var animalName = Ui.StringValue(row, "Кличка животного");

        if (!Ui.Confirm(this,
                $"Удалить запись?\n\nВладелец: {fullName}\nЖивотное: {animalName}\n\n" +
                "Запись будет скрыта из списков, но сохранится в истории и отчётах.",
                "Удаление клиента"))
            return;

        try
        {
            ClientRepository.Delete(id);
            LoadClients();
            LoadPlacements();
            LoadPayments();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void ClientsGridCellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
    {
        if (e.RowIndex < 0) return;
        if (_clientsGrid.Rows[e.RowIndex].DataBoundItem is DataRowView row)
            _clientSnapshot = (object[])row.Row.ItemArray.Clone();
        _suppressClientEdit = false;
    }

    private void ClientsGridCellEndEdit(object sender, DataGridViewCellEventArgs e)
    {
        if (_suppressClientEdit || _clientSnapshot == null || e.RowIndex < 0) return;
        if (_clientsGrid.Rows[e.RowIndex].DataBoundItem is not DataRowView row) return;

        if (_clientSnapshot.SequenceEqual(row.Row.ItemArray))
        {
            _clientSnapshot = null;
            return;
        }

        try
        {
            var id = Ui.IntValue(row, "Id");
            ClientRepository.Update(
                id,
                Ui.StringValue(row, "ФИО владельца"),
                Ui.StringValue(row, "Телефон"),
                Ui.StringValue(row, "Email"),
                Ui.StringValue(row, "Адрес"),
                Ui.StringValue(row, "Кличка животного"),
                Ui.StringValue(row, "Вид"),
                Ui.StringValue(row, "Порода"),
                Ui.StringValue(row, "Возраст / дата рождения"),
                Ui.StringValue(row, "Особые отметки"));

            _clientSnapshot = null;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
            _suppressClientEdit = true;
            try
            {
                row.Row.ItemArray = (object[])_clientSnapshot.Clone();
            }
            finally
            {
                _suppressClientEdit = false;
                _clientSnapshot = null;
            }
        }
    }

    private void ClientsGridKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Delete || _clientsGrid.IsCurrentCellInEditMode) return;
        e.Handled = true;
        e.SuppressKeyPress = true;
        DeleteClientClick(sender, EventArgs.Empty);
    }

    private static DataRowView SelectedRow(DataGridView grid)
    {
        if (grid == null || grid.CurrentRow == null) return null;
        return grid.CurrentRow.DataBoundItem as DataRowView;
    }

    private void GridDataError(object sender, DataGridViewDataErrorEventArgs e)
    {
        e.ThrowException = false;
        if (sender is DataGridView grid && grid.CurrentRow?.DataBoundItem is DataRowView row)
        {
            // Оставляем в строке прежнее значение, чтобы не записывать некорректные данные.
            if (_clientSnapshot != null)
                row.Row.ItemArray = (object[])_clientSnapshot.Clone();
            else if (_roomSnapshot != null)
                row.Row.ItemArray = (object[])_roomSnapshot.Clone();
        }
        Ui.ShowError(this, "Некорректное значение в ячейке. Изменение отменено.");
    }
}
