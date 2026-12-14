using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed class UserEditForm : Form
{
    private readonly int? _userId;
    private readonly TextBox _loginBox;
    private readonly ComboBox _roleCombo;
    private readonly TextBox _passwordBox;
    private readonly TextBox _repeatBox;
    private readonly CheckBox _mustChangeBox;

    public UserEditForm(int? userId = null, string login = null, string role = null,
        bool mustChangePassword = false)
    {
        _userId = userId;

        Ui.ConfigureForm(this);
        Text = userId.HasValue ? "Изменение пользователя" : "Новый пользователь";
        ClientSize = new Size(500, 385);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 18, 24, 16),
            ColumnCount = 2,
            RowCount = 7
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

        _loginBox = Ui.CreateTextBox(260);
        _roleCombo = Ui.CreateCombo(220);
        _roleCombo.Items.AddRange(new object[] { "Администратор", "Сотрудник" });
        _roleCombo.SelectedIndex = 1;
        _passwordBox = Ui.CreateTextBox(260);
        _passwordBox.UseSystemPasswordChar = true;
        _repeatBox = Ui.CreateTextBox(260);
        _repeatBox.UseSystemPasswordChar = true;
        _mustChangeBox = new CheckBox
        {
            Text = "Потребовать смену пароля при следующем входе",
            AutoSize = true,
            Margin = new Padding(3, 6, 3, 3)
        };

        layout.Controls.Add(Ui.CreateLabel("Логин *", 160), 0, 0);
        _loginBox.Dock = DockStyle.Fill;
        layout.Controls.Add(_loginBox, 1, 0);
        layout.Controls.Add(Ui.CreateLabel("Роль *", 160), 0, 1);
        _roleCombo.Dock = DockStyle.Fill;
        layout.Controls.Add(_roleCombo, 1, 1);
        layout.Controls.Add(Ui.CreateLabel(userId.HasValue ? "Новый пароль" : "Пароль *", 160), 0, 2);
        _passwordBox.Dock = DockStyle.Fill;
        layout.Controls.Add(_passwordBox, 1, 2);
        layout.Controls.Add(Ui.CreateLabel("Повторите пароль", 160), 0, 3);
        _repeatBox.Dock = DockStyle.Fill;
        layout.Controls.Add(_repeatBox, 1, 3);
        layout.Controls.Add(new Label(), 0, 4);
        layout.Controls.Add(_mustChangeBox, 1, 4);

        var hint = new Label
        {
            Text = userId.HasValue
                ? "Если оставить поля пароля пустыми, пароль не изменится."
                : "Пароль должен содержать не менее 4 символов.",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(95, 102, 112),
            Padding = new Padding(2, 6, 2, 2)
        };
        layout.Controls.Add(hint, 0, 5);
        layout.SetColumnSpan(hint, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        var saveButton = Ui.CreatePrimaryButton("Сохранить", SaveClick, 120);
        var cancelButton = Ui.CreateButton("Отмена", (_, _) => DialogResult = DialogResult.Cancel, 100);
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        layout.Controls.Add(buttons, 0, 6);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        if (userId.HasValue)
        {
            _loginBox.Text = login ?? string.Empty;
            _roleCombo.SelectedIndex = role == "Admin" ? 0 : 1;
            _mustChangeBox.Checked = mustChangePassword;
        }

        Shown += (_, _) => _loginBox.Focus();
    }

    private void SaveClick(object sender, EventArgs e)
    {
        var login = _loginBox.Text.Trim();
        var role = _roleCombo.SelectedIndex == 0 ? "Admin" : "Employee";
        var password = _passwordBox.Text;
        var repeat = _repeatBox.Text;

        if (!string.IsNullOrEmpty(password) && password != repeat)
        {
            Ui.ShowError(this, "Пароли не совпадают.");
            _repeatBox.SelectAll();
            _repeatBox.Focus();
            return;
        }

        try
        {
            if (_userId.HasValue)
            {
                UserRepository.Update(_userId.Value, login, role, _mustChangeBox.Checked,
                    string.IsNullOrEmpty(password) ? null : password);
            }
            else
            {
                if (string.IsNullOrEmpty(password))
                {
                    Ui.ShowError(this, "Для нового пользователя необходимо задать пароль.");
                    _passwordBox.Focus();
                    return;
                }

                UserRepository.Add(login, password, role, _mustChangeBox.Checked);
            }

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
