using System.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AnimalHotel.Data;

public static class ReportPdfExporter
{
    public static void Export(DataTable data, string title, string subtitle, string filePath, decimal? total = null)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(28);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(9).FontColor(Colors.Grey.Darken3));

                page.Header().Column(header =>
                {
                    header.Item().Text(title).FontSize(16).SemiBold().FontColor(Colors.Blue.Darken3);
                    header.Item().PaddingTop(2).Text(subtitle).FontSize(9).FontColor(Colors.Grey.Darken1);
                    header.Item().PaddingTop(2).Text($"Сформировано: {DateTime.Now:dd.MM.yyyy HH:mm}")
                        .FontSize(8).FontColor(Colors.Grey.Medium);
                });

                page.Content().PaddingVertical(12).Column(column =>
                {
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            foreach (DataColumn _ in data.Columns)
                                columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            foreach (DataColumn dataColumn in data.Columns)
                            {
                                header.Cell().Element(HeaderCell).Text(dataColumn.ColumnName);
                            }
                        });

                        foreach (DataRow row in data.Rows)
                        {
                            foreach (DataColumn dataColumn in data.Columns)
                            {
                                table.Cell().Element(BodyCell).Text(FormatValue(row[dataColumn]));
                            }
                        }
                    });

                    if (total.HasValue)
                    {
                        column.Item().PaddingTop(8).AlignRight()
                            .Text($"Итого: {total.Value:N2} руб.")
                            .FontSize(11).SemiBold().FontColor(Colors.Blue.Darken3);
                    }
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text("Хостел для животных").FontSize(8).FontColor(Colors.Grey.Medium);
                    row.ConstantItem(110).AlignRight().Text(text =>
                    {
                        text.Span("Страница ").FontSize(8).FontColor(Colors.Grey.Medium);
                        text.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Darken1);
                        text.Span(" из ").FontSize(8).FontColor(Colors.Grey.Medium);
                        text.TotalPages().FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });
            });
        }).GeneratePdf(filePath);
    }

    private static IContainer HeaderCell(IContainer container)
    {
        return container
            .Background(Colors.Blue.Lighten4)
            .BorderBottom(1)
            .BorderColor(Colors.Blue.Lighten2)
            .Padding(5)
            .AlignMiddle();
    }

    private static IContainer BodyCell(IContainer container)
    {
        return container
            .BorderBottom(0.5f)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(5)
            .AlignMiddle();
    }

    private static string FormatValue(object value)
    {
        if (value == null || value == DBNull.Value) return string.Empty;
        return value switch
        {
            DateTime dateTime => dateTime.TimeOfDay == TimeSpan.Zero
                ? dateTime.ToString("dd.MM.yyyy")
                : dateTime.ToString("dd.MM.yyyy HH:mm"),
            decimal number => number.ToString("N2"),
            double number => number.ToString("N2"),
            bool flag => flag ? "Да" : "Нет",
            _ => Convert.ToString(value)
        };
    }
}
