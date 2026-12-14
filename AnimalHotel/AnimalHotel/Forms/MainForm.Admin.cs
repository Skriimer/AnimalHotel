using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed partial class MainForm
{
    private TabPage BuildUsersTab()
    {
        var tab = new TabPage("Пользователи")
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

        var addButton = Ui.CreatePrimaryButton("Добавить", AddUserClick, 110);
        var editButton = Ui.CreateButton("Изменить", EditUserClick, 105);
        var deleteButton = Ui.CreateButton("Удалить", DeleteUserClick, 100);
        var refreshButton = Ui.CreateButton("Обновить", (_, _) => LoadUsers(), 100);

        flow.Controls.Add(addButton);
        flow.Controls.Add(editButton);
        flow.Controls.Add(deleteButton);
        flow.Controls.Add(refreshButton);
        top.Controls.Add(flow);

        _usersGrid = Ui.CreateGrid();
        _usersGrid.Columns.Add(Ui.HiddenIdColumn());
        _usersGrid.Columns.Add(Ui.TextColumn("Login", "Логин", 240, true));
        _usersGrid.Columns.Add(Ui.TextColumn("RoleName", "Роль", 200, true));
        _usersGrid.Columns.Add(Ui.TextColumn("MustChangePasswordText", "Смена пароля при входе", 220, true));
        _usersGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) EditUserClick(_usersGrid, EventArgs.Empty);
        };

        tab.Controls.Add(_usersGrid);
        tab.Controls.Add(top);
        return tab;
    }

    private void LoadUsers()
    {
        if (_usersGrid == null) return;
        try
        {
            _usersGrid.DataSource = UserRepository.GetAll();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить пользователей.\n\n" + ex.Message);
        }
    }

    private void AddUserClick(object sender, EventArgs e)
    {
        using var form = new UserEditForm();
        if (form.ShowDialog(this) != DialogResult.OK) return;
        LoadUsers();
        LoadLog();
    }

    private void EditUserClick(object sender, EventArgs e)
    {
        var row = SelectedRow(_usersGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите пользователя.");
            return;
        }

        using var form = new UserEditForm(
            Ui.IntValue(row, "Id"),
            Ui.StringValue(row, "Login"),
            Ui.StringValue(row, "Role"),
            Ui.BoolValue(row, "MustChangePassword"));

        if (form.ShowDialog(this) != DialogResult.OK) return;
        LoadUsers();
        LoadLog();
    }

    private void DeleteUserClick(object sender, EventArgs e)
    {
        var row = SelectedRow(_usersGrid);
        if (row == null)
        {
            Ui.ShowInfo(this, "Выберите пользователя.");
            return;
        }

        var id = Ui.IntValue(row, "Id");
        var login = Ui.StringValue(row, "Login");
        if (!Ui.Confirm(this, $"Удалить пользователя «{login}»?", "Удаление пользователя"))
            return;

        try
        {
            UserRepository.Delete(id);
            LoadUsers();
            LoadLog();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private TabPage BuildLogTab()
    {
        var tab = new TabPage("Журнал")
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
        var refreshButton = Ui.CreateButton("Обновить", (_, _) => LoadLog(), 110);
        var hint = new Label
        {
            Text = "Показаны последние 2000 записей журнала действий.",
            AutoSize = true,
            ForeColor = Color.FromArgb(95, 102, 112),
            Padding = new Padding(10, 9, 0, 0)
        };
        flow.Controls.Add(refreshButton);
        flow.Controls.Add(hint);
        top.Controls.Add(flow);

        _logGrid = Ui.CreateGrid();
        _logGrid.Columns.Add(Ui.HiddenIdColumn());
        var timeColumn = Ui.TextColumn("Дата и время", "Дата и время", 150, true);
        timeColumn.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm:ss";
        _logGrid.Columns.Add(timeColumn);
        _logGrid.Columns.Add(Ui.TextColumn("Пользователь", "Пользователь", 140, true));
        _logGrid.Columns.Add(Ui.TextColumn("Действие", "Действие", 160, true));
        _logGrid.Columns.Add(Ui.TextColumn("Сущность", "Сущность", 150, true));
        _logGrid.Columns.Add(Ui.TextColumn("Описание", "Описание", 550, true));

        tab.Controls.Add(_logGrid);
        tab.Controls.Add(top);
        return tab;
    }

    private void LoadLog()
    {
        if (_logGrid == null) return;
        try
        {
            _logGrid.DataSource = UserRepository.GetLog();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить журнал.\n\n" + ex.Message);
        }
    }
}
