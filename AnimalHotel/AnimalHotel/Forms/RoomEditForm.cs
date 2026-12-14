using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed class RoomEditForm : Form
{
    private readonly TextBox _nameBox;
    private readonly NumericUpDown _priceBox;

    public RoomEditForm()
    {
        Ui.ConfigureForm(this);
        Text = "Новый номер";
        ClientSize = new Size(450, 240);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22, 20, 22, 16),
            ColumnCount = 2,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

        _nameBox = Ui.CreateTextBox(250);
        _priceBox = new NumericUpDown
        {
            Width = 180,
            DecimalPlaces = 2,
            Minimum = 0.01m,
            Maximum = 99999999.99m,
            Increment = 100m,
            ThousandsSeparator = true,
            Dock = DockStyle.Fill
        };

        layout.Controls.Add(Ui.CreateLabel("Название номера *", 140), 0, 0);
        _nameBox.Dock = DockStyle.Fill;
        layout.Controls.Add(_nameBox, 1, 0);
        layout.Controls.Add(Ui.CreateLabel("Цена за сутки, руб. *", 140), 0, 1);
        layout.Controls.Add(_priceBox, 1, 1);

        var hint = new Label
        {
            Text = "Цена фиксируется в каждом размещении при его создании\nи не меняется при последующем изменении цены номера.",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(100, 106, 116)
        };
        layout.Controls.Add(hint, 0, 2);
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
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
        Shown += (_, _) => _nameBox.Focus();
    }

    private void SaveClick(object sender, EventArgs e)
    {
        try
        {
            RoomRepository.Add(_nameBox.Text, _priceBox.Value);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
