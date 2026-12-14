using System.Data;
using AnimalHotel.Data;
using AnimalHotel.Helpers;

namespace AnimalHotel.Forms;

public sealed class PlacementCreateForm : Form
{
    private readonly ComboBox _clientCombo;
    private readonly ComboBox _roomCombo;
    private readonly DateTimePicker _checkInPicker;
    private readonly DateTimePicker _checkOutPicker;
    private readonly Label _priceLabel;

    public PlacementCreateForm()
    {
        Ui.ConfigureForm(this);
        Text = "Новое размещение";
        ClientSize = new Size(590, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 20, 24, 18),
            ColumnCount = 2,
            RowCount = 7
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

        _clientCombo = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems
        };
        _roomCombo = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _checkInPicker = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today,
            MinDate = DateTime.Today
        };
        _checkOutPicker = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today.AddDays(1),
            MinDate = DateTime.Today.AddDays(1)
        };
        _priceLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(34, 105, 170)
        };

        layout.Controls.Add(Ui.CreateLabel("Клиент / животное *", 170), 0, 0);
        layout.Controls.Add(_clientCombo, 1, 0);
        layout.Controls.Add(Ui.CreateLabel("Номер *", 170), 0, 1);
        layout.Controls.Add(_roomCombo, 1, 1);
        layout.Controls.Add(Ui.CreateLabel("Плановая дата заезда *", 170), 0, 2);
        layout.Controls.Add(_checkInPicker, 1, 2);
        layout.Controls.Add(Ui.CreateLabel("Плановая дата выезда *", 170), 0, 3);
        layout.Controls.Add(_checkOutPicker, 1, 3);
        layout.Controls.Add(Ui.CreateLabel("Цена за сутки:", 170), 0, 4);
        layout.Controls.Add(_priceLabel, 1, 4);

        var hint = new Label
        {
            Text = "Размещение создаётся в статусе «Оформлен». Номер считается занятым только после операции «Заселить».\n" +
                   "Цена за сутки фиксируется сейчас и не изменится при изменении цены номера.",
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
        var saveButton = Ui.CreatePrimaryButton("Оформить заезд", SaveClick, 165);
        var cancelButton = Ui.CreateButton("Отмена", (_, _) => DialogResult = DialogResult.Cancel, 100);
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        layout.Controls.Add(buttons, 0, 6);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        _roomCombo.SelectedIndexChanged += (_, _) => UpdatePrice();
        _checkInPicker.ValueChanged += (_, _) =>
        {
            var minCheckout = _checkInPicker.Value.Date.AddDays(1);
            _checkOutPicker.MinDate = minCheckout;
            if (_checkOutPicker.Value.Date < minCheckout)
                _checkOutPicker.Value = minCheckout;
        };

        Load += (_, _) => LoadLookups();
        Shown += (_, _) => _clientCombo.Focus();
    }

    private void LoadLookups()
    {
        try
        {
            var clients = ClientRepository.GetForCombo();
            var clientItems = new List<LookupItem>();
            foreach (DataRow row in clients.Rows)
            {
                clientItems.Add(new LookupItem
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Text = $"{row["FullName"]} — {row["AnimalName"]}"
                });
            }

            _clientCombo.DataSource = clientItems;
            _clientCombo.DisplayMember = nameof(LookupItem.Text);
            _clientCombo.ValueMember = nameof(LookupItem.Id);

            var rooms = RoomRepository.GetForCombo();
            var roomItems = new List<LookupItem>();
            foreach (DataRow row in rooms.Rows)
            {
                var price = Convert.ToDecimal(row["PricePerDay"]);
                roomItems.Add(new LookupItem
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Price = price,
                    Text = $"{row["Name"]} — {price:N2} руб./сут."
                });
            }

            _roomCombo.DataSource = roomItems;
            _roomCombo.DisplayMember = nameof(LookupItem.Text);
            _roomCombo.ValueMember = nameof(LookupItem.Id);
            UpdatePrice();

            if (clientItems.Count == 0)
                Ui.ShowInfo(this, "Сначала добавьте хотя бы одну запись в разделе «Клиенты и животные».");
            if (roomItems.Count == 0)
                Ui.ShowInfo(this, "Сначала добавьте хотя бы один номер в разделе «Номера».");
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, "Не удалось загрузить списки.\n\n" + ex.Message);
        }
    }

    private void UpdatePrice()
    {
        if (_roomCombo.SelectedItem is LookupItem item)
            _priceLabel.Text = $"{item.Price:N2} руб. / сутки";
        else
            _priceLabel.Text = "—";
    }

    private void SaveClick(object sender, EventArgs e)
    {
        if (_clientCombo.SelectedItem is not LookupItem client)
        {
            Ui.ShowError(this, "Выберите клиента и животное.");
            return;
        }
        if (_roomCombo.SelectedItem is not LookupItem room)
        {
            Ui.ShowError(this, "Выберите номер.");
            return;
        }

        try
        {
            PlacementRepository.Create(client.Id, room.Id,
                _checkInPicker.Value.Date, _checkOutPicker.Value.Date);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
