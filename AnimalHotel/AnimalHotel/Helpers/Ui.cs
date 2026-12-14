using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace AnimalHotel.Helpers;

public static class Ui
{
    public static readonly Font DefaultFont = new("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font HeaderFont = new("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point);

    public static void ConfigureForm(Form form)
    {
        form.Font = DefaultFont;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.BackColor = Color.FromArgb(245, 247, 250);
        form.AutoScaleMode = AutoScaleMode.Dpi;
    }

    public static Button CreateButton(string text, EventHandler onClick = null, int width = 130)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = 32,
            Margin = new Padding(4, 4, 4, 4),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 214);
        if (onClick != null) button.Click += onClick;
        return button;
    }

    public static Button CreatePrimaryButton(string text, EventHandler onClick = null, int width = 150)
    {
        var button = CreateButton(text, onClick, width);
        button.BackColor = Color.FromArgb(34, 105, 170);
        button.ForeColor = Color.White;
        button.FlatAppearance.BorderColor = Color.FromArgb(34, 105, 170);
        return button;
    }

    public static Label CreateLabel(string text, int width = 150)
    {
        return new Label
        {
            Text = text,
            Width = width,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(3, 3, 3, 3)
        };
    }

    public static TextBox CreateTextBox(int width = 220, bool multiline = false)
    {
        return new TextBox
        {
            Width = width,
            Height = multiline ? 70 : 26,
            Multiline = multiline,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
            Margin = new Padding(3, 3, 3, 3)
        };
    }

    public static ComboBox CreateCombo(int width = 220)
    {
        return new ComboBox
        {
            Width = width,
            Height = 26,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(3, 3, 3, 3)
        };
    }

    public static DataGridView CreateGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AutoGenerateColumns = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeight = 34,
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(230, 233, 238),
            MultiSelect = false,
            RowHeadersVisible = false,
            RowTemplate = { Height = 28 },
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
        };

        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 241, 247);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(45, 55, 65);
        grid.ColumnHeadersDefaultCellStyle.Font = HeaderFont;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5);
        grid.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(207, 226, 245);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 252);

        return grid;
    }

    public static DataGridViewTextBoxColumn TextColumn(string name, string header, int width = 120,
        bool readOnly = false)
    {
        return new DataGridViewTextBoxColumn
        {
            Name = name,
            DataPropertyName = name,
            HeaderText = header,
            Width = width,
            ReadOnly = readOnly,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
    }

    public static DataGridViewTextBoxColumn HiddenIdColumn()
    {
        return new DataGridViewTextBoxColumn
        {
            Name = "Id",
            DataPropertyName = "Id",
            Visible = false
        };
    }

    public static void ShowError(IWin32Window owner, string message)
    {
        MessageBox.Show(owner, message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void ShowInfo(IWin32Window owner, string message)
    {
        MessageBox.Show(owner, message, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static bool Confirm(IWin32Window owner, string message, string title = "Подтверждение")
    {
        return MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo,
                   MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    public static string StringValue(DataRowView row, string column)
    {
        if (row == null || row.Row.Table.Columns.Contains(column) == false) return null;
        var value = row[column];
        return value == null || value == DBNull.Value ? null : Convert.ToString(value);
    }

    public static int IntValue(DataRowView row, string column)
    {
        if (row == null || row.Row.Table.Columns.Contains(column) == false) return 0;
        var value = row[column];
        return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
    }

    public static decimal DecimalValue(DataRowView row, string column)
    {
        if (row == null || row.Row.Table.Columns.Contains(column) == false) return 0m;
        var value = row[column];
        return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
    }

    public static bool BoolValue(DataRowView row, string column)
    {
        if (row == null || row.Row.Table.Columns.Contains(column) == false) return false;
        var value = row[column];
        return value != null && value != DBNull.Value && Convert.ToBoolean(value);
    }

    public static void FormatReportGrid(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToOrderColumns = false;
        foreach (DataGridViewColumn column in grid.Columns)
        {
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (column.ValueType == typeof(decimal))
                column.DefaultCellStyle.Format = "N2";
            if (column.ValueType == typeof(DateTime))
                column.DefaultCellStyle.Format = "dd.MM.yyyy";
            if (column.ValueType == typeof(bool))
                column.DefaultCellStyle.NullValue = "Нет";
        }
    }
}
