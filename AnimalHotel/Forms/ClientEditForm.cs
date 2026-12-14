using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed class ClientEditForm : Form
{
    private readonly TextBox _fullNameBox;
    private readonly TextBox _phoneBox;
    private readonly TextBox _emailBox;
    private readonly TextBox _addressBox;
    private readonly TextBox _animalNameBox;
    private readonly TextBox _speciesBox;
    private readonly TextBox _breedBox;
    private readonly TextBox _ageBox;
    private readonly TextBox _notesBox;

    public int CreatedId { get; private set; }

    public ClientEditForm()
    {
        Ui.ConfigureForm(this);
        Text = "Новая запись: владелец и животное";
        ClientSize = new Size(760, 555);
        MinimumSize = new Size(760, 555);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 2,
            RowCount = 2
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        _fullNameBox = Ui.CreateTextBox(250);
        _phoneBox = Ui.CreateTextBox(250);
        _emailBox = Ui.CreateTextBox(250);
        _addressBox = Ui.CreateTextBox(250, true);
        _addressBox.Height = 68;

        _animalNameBox = Ui.CreateTextBox(250);
        _speciesBox = Ui.CreateTextBox(250);
        _breedBox = Ui.CreateTextBox(250);
        _ageBox = Ui.CreateTextBox(250);
        _notesBox = Ui.CreateTextBox(250, true);
        _notesBox.Height = 92;

        var ownerGroup = new GroupBox
        {
            Text = "Данные владельца",
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            Margin = new Padding(4)
        };
        var ownerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(8)
        };
        ownerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        ownerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++)
            ownerLayout.RowStyles.Add(new RowStyle(i == 3 ? SizeType.Absolute : SizeType.Absolute, i == 3 ? 74 : 42));
        ownerLayout.RowStyles[4] = new RowStyle(SizeType.Percent, 100);

        AddField(ownerLayout, 0, "ФИО *", _fullNameBox);
        AddField(ownerLayout, 1, "Телефон *", _phoneBox);
        AddField(ownerLayout, 2, "Email", _emailBox);
        AddField(ownerLayout, 3, "Адрес", _addressBox);
        ownerGroup.Controls.Add(ownerLayout);

        var animalGroup = new GroupBox
        {
            Text = "Данные животного",
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            Margin = new Padding(4)
        };
        var animalLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(8)
        };
        animalLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        animalLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 4; i++)
            animalLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        animalLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        AddField(animalLayout, 0, "Кличка *", _animalNameBox);
        AddField(animalLayout, 1, "Вид *", _speciesBox);
        AddField(animalLayout, 2, "Порода", _breedBox);
        AddField(animalLayout, 3, "Возраст / дата рожд.", _ageBox);
        AddField(animalLayout, 4, "Особые отметки", _notesBox);
        animalGroup.Controls.Add(animalLayout);

        main.Controls.Add(ownerGroup, 0, 0);
        main.Controls.Add(animalGroup, 1, 0);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0)
        };
        var saveButton = Ui.CreatePrimaryButton("Сохранить", SaveClick, 130);
        var cancelButton = Ui.CreateButton("Отмена", (_, _) => DialogResult = DialogResult.Cancel, 100);
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        main.Controls.Add(buttons, 0, 1);
        main.SetColumnSpan(buttons, 2);

        Controls.Add(main);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
        Shown += (_, _) => _fullNameBox.Focus();
    }

    private static void AddField(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.Controls.Add(Ui.CreateLabel(label, 125), 0, row);
        control.Dock = DockStyle.Fill;
        layout.Controls.Add(control, 1, row);
    }

    private void SaveClick(object sender, EventArgs e)
    {
        try
        {
            CreatedId = ClientRepository.Add(
                _fullNameBox.Text,
                _phoneBox.Text,
                _emailBox.Text,
                _addressBox.Text,
                _animalNameBox.Text,
                _speciesBox.Text,
                _breedBox.Text,
                _ageBox.Text,
                _notesBox.Text);

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
