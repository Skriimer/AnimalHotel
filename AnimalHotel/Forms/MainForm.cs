using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed partial class MainForm : Form
{
    private readonly CurrentUser _user;
    private TabControl _tabs;
    private MenuStrip _menuStrip;
    private StatusStrip _statusStrip;
    private ToolStripStatusLabel _statusUserLabel;
    private ToolStripStatusLabel _statusDbLabel;

    private TabPage _clientsTab;
    private TabPage _roomsTab;
    private TabPage _placementsTab;
    private TabPage _paymentsTab;
    private TabPage _reportsTab;
    private TabPage _usersTab;
    private TabPage _logTab;

    private DataGridView _clientsGrid;
    private DataGridView _roomsGrid;
    private DataGridView _placementsGrid;
    private DataGridView _paymentsGrid;
    private DataGridView _reportGrid;
    private DataGridView _usersGrid;
    private DataGridView _logGrid;

    private TextBox _clientsSearchBox;
    private TextBox _roomsSearchBox;
    private TextBox _placementsSearchBox;
    private TextBox _paymentsSearchBox;

    private ComboBox _clientsStatusCombo;
    private ComboBox _roomsStatusCombo;
    private ComboBox _placementsStatusCombo;
    private ComboBox _placementsRoomCombo;
    private ComboBox _paymentsStateCombo;

    private ComboBox _reportTypeCombo;
    private DateTimePicker _reportFromPicker;
    private DateTimePicker _reportToPicker;
    private Label _reportSummaryLabel;
    private Button _reportExportButton;
    private DataTable _reportData;
    private string _reportTitle;
    private string _reportSubtitle;
    private decimal? _reportTotal;

    private bool _suppressClientEdit;
    private bool _suppressRoomEdit;
    private object[] _clientSnapshot;
    private object[] _roomSnapshot;

    public MainForm(CurrentUser user)
    {
        _user = user ?? throw new ArgumentNullException(nameof(user));
        Session.CurrentUser = _user;

        Ui.ConfigureForm(this);
        Text = $"Хостел для животных — {_user.Login} ({_user.RoleName})";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 700);
        KeyPreview = true;

        BuildMenu();
        BuildStatusBar();
        BuildTabs();

        Load += (_, _) => RefreshAll();
    }

    private void BuildMenu()
    {
        _menuStrip = new MenuStrip
        {
            BackColor = Color.White,
            Padding = new Padding(6, 2, 0, 2)
        };

        var appMenu = new ToolStripMenuItem("Приложение");
        appMenu.DropDownItems.Add(new ToolStripMenuItem("Сменить пароль", null, (_, _) =>
        {
            using var form = new ChangePasswordForm(_user, false);
            form.ShowDialog(this);
        }));
        appMenu.DropDownItems.Add(new ToolStripMenuItem("Настройки подключения", null, (_, _) =>
        {
            using var form = new ConnectionSettingsForm();
            if (form.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                Db.Initialize();
                RefreshAll();
                Ui.ShowInfo(this, "Настройки подключения сохранены.");
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, "Настройки сохранены, но подключиться не удалось.\n\n" + ex.Message);
            }
        }));
        appMenu.DropDownItems.Add(new ToolStripSeparator());
        appMenu.DropDownItems.Add(new ToolStripMenuItem("Выход", null, (_, _) => Close()));

        var helpMenu = new ToolStripMenuItem("Справка");
        helpMenu.DropDownItems.Add(new ToolStripMenuItem("О программе", null, (_, _) =>
            MessageBox.Show(this,
                "Управление хостелом для животных\n\nWindows Forms + ADO.NET + SQL Server\n" +
                "Отчёты: QuestPDF\n\nРоли: администратор и сотрудник.",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information)));

        _menuStrip.Items.Add(appMenu);
        _menuStrip.Items.Add(helpMenu);
        MainMenuStrip = _menuStrip;
    }

    private void BuildStatusBar()
    {
        _statusStrip = new StatusStrip
        {
            SizingGrip = false,
            BackColor = Color.White
        };
        _statusUserLabel = new ToolStripStatusLabel
        {
            Text = $"Пользователь: {_user.Login} ({_user.RoleName})",
            Spring = false
        };
        var spacer = new ToolStripStatusLabel { Spring = true };
        _statusDbLabel = new ToolStripStatusLabel { Spring = false, ForeColor = Color.FromArgb(100, 106, 116) };

        try
        {
            var builder = ConfigService.GetBuilder();
            _statusDbLabel.Text = $"SQL Server: {builder.DataSource} / {builder.InitialCatalog}";
        }
        catch
        {
            _statusDbLabel.Text = "SQL Server: параметры не заданы";
        }

        _statusStrip.Items.Add(_statusUserLabel);
        _statusStrip.Items.Add(spacer);
        _statusStrip.Items.Add(_statusDbLabel);
    }

    private void BuildTabs()
    {
        _tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
            Padding = new Point(16, 6)
        };

        _clientsTab = BuildClientsTab();
        _roomsTab = BuildRoomsTab();
        _placementsTab = BuildPlacementsTab();
        _paymentsTab = BuildPaymentsTab();
        _reportsTab = BuildReportsTab();

        _tabs.TabPages.Add(_clientsTab);
        _tabs.TabPages.Add(_roomsTab);
        _tabs.TabPages.Add(_placementsTab);
        _tabs.TabPages.Add(_paymentsTab);
        _tabs.TabPages.Add(_reportsTab);

        if (_user.IsAdmin)
        {
            _usersTab = BuildUsersTab();
            _logTab = BuildLogTab();
            _tabs.TabPages.Add(_usersTab);
            _tabs.TabPages.Add(_logTab);
        }

        _tabs.SelectedIndexChanged += (_, _) =>
        {
            if (_logTab != null && _tabs.SelectedTab == _logTab)
                LoadLog();
            if (_usersTab != null && _tabs.SelectedTab == _usersTab)
                LoadUsers();
            if (_tabs.SelectedTab == _reportsTab && _reportData == null)
                BuildReport();
        };

        Controls.Add(_tabs);
        Controls.Add(_statusStrip);
        Controls.Add(_menuStrip);
    }

    private void RefreshAll()
    {
        try
        {
            LoadClients();
            LoadRooms();
            LoadPlacementRoomFilter();
            LoadPlacements();
            LoadPayments();

            if (_user.IsAdmin)
            {
                LoadUsers();
                LoadLog();
            }
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить данные.\n\n" + ex.Message);
        }
    }

    private void RefreshOperationalData()
    {
        try
        {
            LoadClients();
            LoadRooms();
            LoadPlacementRoomFilter();
            LoadPlacements();
            LoadPayments();
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось обновить данные.\n\n" + ex.Message);
        }
    }
}
