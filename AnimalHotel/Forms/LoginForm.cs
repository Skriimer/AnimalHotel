using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed class LoginForm : Form
{
    private readonly TextBox _loginBox;
    private readonly TextBox _passwordBox;

    public CurrentUser AuthenticatedUser { get; private set; }

    public LoginForm()
    {
        Ui.ConfigureForm(this);
        Text = "Вход в систему — Хостел для животных";
        ClientSize = new Size(470, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 85,
            BackColor = Color.FromArgb(34, 105, 170)
        };
        header.Controls.Add(new Label
        {
            Text = "Хостел для животных",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 17F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 18)
        });
        header.Controls.Add(new Label
        {
            Text = "Управление клиентами, размещениями и оплатами",
            ForeColor = Color.FromArgb(220, 234, 247),
            AutoSize = true,
            Location = new Point(27, 52)
        });

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 18, 28, 18),
            ColumnCount = 2,
            RowCount = 5
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        _loginBox = Ui.CreateTextBox(250);
        _passwordBox = Ui.CreateTextBox(250);
        _passwordBox.UseSystemPasswordChar = true;

        content.Controls.Add(Ui.CreateLabel("Логин:", 85), 0, 0);
        content.Controls.Add(_loginBox, 1, 0);
        content.Controls.Add(Ui.CreateLabel("Пароль:", 85), 0, 1);
        content.Controls.Add(_passwordBox, 1, 1);

        var loginButton = Ui.CreatePrimaryButton("Войти", LoginClick, 150);
        var settingsButton = Ui.CreateButton("Настройки подключения", SettingsClick, 190);
        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        buttonPanel.Controls.Add(loginButton);
        buttonPanel.Controls.Add(settingsButton);
        content.Controls.Add(buttonPanel, 0, 2);
        content.SetColumnSpan(buttonPanel, 2);

        content.Controls.Add(new Label
        {
            Text = "Первый запуск: администратор admin / admin.\nПри первом входе потребуется сменить пароль.",
            AutoSize = true,
            ForeColor = Color.FromArgb(95, 102, 112),
            Padding = new Padding(3, 6, 3, 3)
        }, 0, 3);
        content.SetColumnSpan(content.GetControlFromPosition(0, 3), 2);

        var exitButton = Ui.CreateButton("Выход", (_, _) => Close(), 90);
        var bottomPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        bottomPanel.Controls.Add(exitButton);
        content.Controls.Add(bottomPanel, 0, 4);
        content.SetColumnSpan(bottomPanel, 2);

        Controls.Add(content);
        Controls.Add(header);
        AcceptButton = loginButton;
        CancelButton = exitButton;
        Shown += (_, _) => _loginBox.Focus();
    }

    private void LoginClick(object sender, EventArgs e)
    {
        var login = _loginBox.Text.Trim();
        var password = _passwordBox.Text;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
        {
            Ui.ShowError(this, "Введите логин и пароль.");
            return;
        }

        try
        {
            var user = UserRepository.Authenticate(login, password);
            if (user == null)
            {
                Ui.ShowError(this, "Неверный логин или пароль.");
                _passwordBox.SelectAll();
                _passwordBox.Focus();
                return;
            }

            Session.CurrentUser = user;
            try
            {
                AuditService.Log("Вход", "Пользователи", $"Выполнен вход пользователя {user.Login}.");
            }
            catch
            {
                // Не блокируем вход, если журнал временно недоступен.
            }

            AuthenticatedUser = user;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось выполнить вход.\n\n" + ex.Message);
        }
    }

    private void SettingsClick(object sender, EventArgs e)
    {
        using var form = new ConnectionSettingsForm();
        if (form.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            Db.Initialize();
            Ui.ShowInfo(this, "Подключение сохранено, база данных готова к работе.");
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Настройки сохранены, но подготовить базу данных не удалось.\n\n" + ex.Message);
        }
    }
}
