using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed class ChangePasswordForm : Form
{
    private readonly CurrentUser _user;
    private readonly bool _forced;
    private readonly TextBox _passwordBox;
    private readonly TextBox _repeatBox;
    private bool _allowClose;

    public ChangePasswordForm(CurrentUser user, bool forced)
    {
        _user = user ?? throw new ArgumentNullException(nameof(user));
        _forced = forced;

        Ui.ConfigureForm(this);
        Text = forced ? "Обязательная смена пароля" : "Смена пароля";
        ClientSize = new Size(470, forced ? 300 : 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ControlBox = !forced;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 18, 24, 18),
            ColumnCount = 2,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 1));

        var message = new Label
        {
            Text = forced
                ? $"Для пользователя «{user.Login}» требуется смена пароля.\nЗадайте новый пароль (не менее 4 символов)."
                : $"Пользователь: {user.Login}\nЗадайте новый пароль (не менее 4 символов).",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(60, 68, 78),
            AutoSize = false
        };
        layout.Controls.Add(message, 0, 0);
        layout.SetColumnSpan(message, 2);

        _passwordBox = Ui.CreateTextBox(260);
        _passwordBox.UseSystemPasswordChar = true;
        _repeatBox = Ui.CreateTextBox(260);
        _repeatBox.UseSystemPasswordChar = true;

        layout.Controls.Add(Ui.CreateLabel("Новый пароль:", 145), 0, 1);
        layout.Controls.Add(_passwordBox, 1, 1);
        layout.Controls.Add(Ui.CreateLabel("Повторите пароль:", 145), 0, 2);
        layout.Controls.Add(_repeatBox, 1, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        var saveButton = Ui.CreatePrimaryButton("Сменить пароль", SaveClick, 150);
        buttons.Controls.Add(saveButton);
        if (!forced)
        {
            var cancelButton = Ui.CreateButton("Отмена", (_, _) =>
            {
                _allowClose = true;
                DialogResult = DialogResult.Cancel;
            }, 100);
            buttons.Controls.Add(cancelButton);
            CancelButton = cancelButton;
        }

        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = saveButton;
        FormClosing += (_, e) =>
        {
            if (_forced && !_allowClose)
            {
                e.Cancel = true;
                Ui.ShowInfo(this, "Необходимо сменить пароль, чтобы продолжить работу.");
            }
        };
        Shown += (_, _) => _passwordBox.Focus();
    }

    private void SaveClick(object sender, EventArgs e)
    {
        var password = _passwordBox.Text;
        var repeat = _repeatBox.Text;

        if (password.Length < 4)
        {
            Ui.ShowError(this, "Пароль должен содержать не менее 4 символов.");
            return;
        }
        if (password != repeat)
        {
            Ui.ShowError(this, "Пароли не совпадают.");
            _repeatBox.SelectAll();
            _repeatBox.Focus();
            return;
        }

        try
        {
            UserRepository.ChangeOwnPassword(_user.Id, password);
            _user.MustChangePassword = false;
            if (Session.CurrentUser != null)
                Session.CurrentUser.MustChangePassword = false;

            _allowClose = true;
            Ui.ShowInfo(this, "Пароль успешно изменён.");
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось сменить пароль.\n\n" + ex.Message);
        }
    }
}
