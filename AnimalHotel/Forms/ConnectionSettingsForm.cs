using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed class ConnectionSettingsForm : Form
{
    private readonly TextBox _serverBox;
    private readonly TextBox _databaseBox;
    private readonly TextBox _loginBox;
    private readonly TextBox _passwordBox;
    private readonly CheckBox _trustCertificateBox;

    public ConnectionSettingsForm()
    {
        Ui.ConfigureForm(this);
        Text = "Настройки подключения к SQL Server";
        ClientSize = new Size(560, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = 8
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _serverBox = Ui.CreateTextBox(350);
        _databaseBox = Ui.CreateTextBox(350);
        _loginBox = Ui.CreateTextBox(350);
        _passwordBox = Ui.CreateTextBox(350);
        _passwordBox.UseSystemPasswordChar = true;
        _trustCertificateBox = new CheckBox
        {
            Text = "Доверять сертификату сервера",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(3, 5, 3, 3)
        };

        AddRow(layout, 0, "Сервер:", _serverBox);
        AddRow(layout, 1, "База данных:", _databaseBox);
        AddRow(layout, 2, "Логин SQL:", _loginBox);
        AddRow(layout, 3, "Пароль:", _passwordBox);
        layout.Controls.Add(new Label(), 0, 4);
        layout.Controls.Add(_trustCertificateBox, 1, 4);

        var hint = new Label
        {
            Text = "Используется аутентификация SQL Server. База данных и таблицы создаются автоматически при первом запуске.",
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(90, 98, 108),
            Padding = new Padding(3, 8, 3, 3)
        };
        layout.Controls.Add(hint, 0, 5);
        layout.SetColumnSpan(hint, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0, 10, 0, 0)
        };

        var saveButton = Ui.CreatePrimaryButton("Сохранить", SaveClick, 120);
        var cancelButton = Ui.CreateButton("Отмена", (_, _) => DialogResult = DialogResult.Cancel, 100);
        var testButton = Ui.CreateButton("Проверить подключение", TestClick, 175);

        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(testButton);

        layout.Controls.Add(buttons, 0, 6);
        layout.SetColumnSpan(buttons, 2);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Controls.Add(layout);
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        Load += (_, _) => LoadCurrentSettings();
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.Controls.Add(Ui.CreateLabel(label, 145), 0, row);
        control.Dock = DockStyle.Fill;
        layout.Controls.Add(control, 1, row);
    }

    private void LoadCurrentSettings()
    {
        try
        {
            var builder = ConfigService.GetBuilder();
            _serverBox.Text = builder.DataSource;
            _databaseBox.Text = builder.InitialCatalog;
            _loginBox.Text = builder.UserID;
            _passwordBox.Text = builder.Password;
            _trustCertificateBox.Checked = builder.TrustServerCertificate;
        }
        catch
        {
            _serverBox.Text = "localhost";
            _databaseBox.Text = "AnimalHotel";
            _loginBox.Text = "sa";
        }
    }

    private void TestClick(object sender, EventArgs e)
    {
        try
        {
            var result = Db.TestConnection(_serverBox.Text.Trim(), _databaseBox.Text.Trim(),
                _loginBox.Text.Trim(), _passwordBox.Text, _trustCertificateBox.Checked);
            if (result.Success)
                Ui.ShowInfo(this, result.Message);
            else
                Ui.ShowError(this, result.Message);
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void SaveClick(object sender, EventArgs e)
    {
        try
        {
            ConfigService.Save(_serverBox.Text, _databaseBox.Text, _loginBox.Text,
                _passwordBox.Text, _trustCertificateBox.Checked);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
