using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Retailer.Infrastructure.Reporting.QuestPdf.Models;

namespace Retailer.Infrastructure.Reporting.QuestPdf.Documents;

public class PurchaseSummaryDocument : IDocument
{
    private readonly PurchaseSummaryReportHeader _header;
    private readonly List<PurchaseSummaryReportItem> _items;

    public PurchaseSummaryDocument(
        PurchaseSummaryReportHeader header,
        List<PurchaseSummaryReportItem> items)
    {
        _header = header ?? new PurchaseSummaryReportHeader();
        _items = items ?? new List<PurchaseSummaryReportItem>();
    }

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
    public DocumentSettings GetSettings() => DocumentSettings.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(28, Unit.Point);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(8.5f).FontFamily(Fonts.Lato).FontColor(Colors.Grey.Darken4));

            page.Header().Element(ComposeHeader);
            page.Content().Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });
    }

    private void ComposeHeader(IContainer container)
    {
        bool isMonth = string.Equals(_header.GroupBy, "month", StringComparison.OrdinalIgnoreCase);
        string groupTitle = isMonth ? "MONTH-WISE" : "DAY-WISE";

        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Column(brandCol =>
                {
                    brandCol.Item().Text(_header.CompanyName)
                        .FontSize(18)
                        .Bold()
                        .FontColor(Colors.Grey.Darken3);

                    brandCol.Item().PaddingTop(2).Text($"PURCHASE SUMMARY REPORT ({groupTitle})")
                        .FontSize(11)
                        .SemiBold()
                        .FontColor(Colors.Grey.Darken1);

                    brandCol.Item().PaddingTop(2).Text(
                        $"Period: {_header.FromDate:dd-MMM-yyyy} to {_header.ToDate:dd-MMM-yyyy}" +
                        (!string.IsNullOrWhiteSpace(_header.VendorFilter) ? $"  |  Vendor: {_header.VendorFilter}" : string.Empty))
                        .FontSize(9)
                        .FontColor(Colors.Grey.Darken2);
                });

                row.ConstantItem(280).AlignRight().Column(metaCol =>
                {
                    metaCol.Item().Text($"Generated: {_header.GeneratedAt:dd MMM yyyy, HH:mm}")
                        .FontSize(7.5f)
                        .FontColor(Colors.Grey.Darken1);

                    metaCol.Item().PaddingTop(4).Text($"NET PURCHASES: Rs. {_header.TotalNetPurchases:#,##0.00}")
                        .FontSize(10.5f)
                        .Bold()
                        .FontColor(Colors.Blue.Darken3);
                });
            });

            col.Item().PaddingTop(8).PaddingBottom(6).Row(kpiRow =>
            {
                ComposeKpiCard(kpiRow.RelativeItem(), "BILLS / RETURNS", $"{_header.TotalInvoices} / {_header.TotalReturnInvoices}", Colors.Grey.Darken3);
                kpiRow.ConstantItem(8);
                ComposeKpiCard(kpiRow.RelativeItem(), "GROSS PURCHASES", $"Rs. {_header.TotalGrossPurchases:#,##0.00}", Colors.Blue.Darken2);
                kpiRow.ConstantItem(8);
                ComposeKpiCard(kpiRow.RelativeItem(), "DISCOUNT", $"Rs. {_header.TotalDiscount:#,##0.00}", Colors.Amber.Darken3);
                kpiRow.ConstantItem(8);
                ComposeKpiCard(kpiRow.RelativeItem(), "RETURNS", $"Rs. {_header.TotalReturnAmount:#,##0.00}", Colors.Red.Darken2);
                kpiRow.ConstantItem(8);
                ComposeKpiCard(kpiRow.RelativeItem(), "NET PURCHASES", $"Rs. {_header.TotalNetPurchases:#,##0.00}", Colors.Indigo.Darken2);
                kpiRow.ConstantItem(8);
                ComposeKpiCard(kpiRow.RelativeItem(), "CASH PAID", $"Rs. {_header.TotalCashPaid:#,##0.00}", Colors.Teal.Darken2);
            });

            col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
        });
    }

    private static void ComposeKpiCard(IContainer container, string title, string value, string accentColor)
    {
        container.Border(1).BorderColor(Colors.Grey.Lighten3).Background(Colors.Grey.Lighten5).Padding(6).Column(c =>
        {
            c.Item().Text(title).FontSize(6.5f).Bold().FontColor(Colors.Grey.Darken1);
            c.Item().PaddingTop(1).Text(value).FontSize(9f).Bold().FontColor(accentColor);
        });
    }

    private void ComposeContent(IContainer container)
    {
        bool isMonth = string.Equals(_header.GroupBy, "month", StringComparison.OrdinalIgnoreCase);

        container.PaddingTop(6).Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.ConstantColumn(28);   // #
                cols.RelativeColumn(1.8f); // Date / Month
                cols.ConstantColumn(52);   // Bills
                cols.ConstantColumn(52);   // Returns
                cols.ConstantColumn(65);   // Net Qty
                cols.ConstantColumn(90);   // Gross Purchases
                cols.ConstantColumn(78);   // Discount
                cols.ConstantColumn(82);   // Returns Amt
                cols.ConstantColumn(92);   // Net Purchases
                cols.ConstantColumn(90);   // Cash Paid
                cols.ConstantColumn(88);   // Balance
            });

            table.Header(header =>
            {
                header.Cell().Element(HeaderCellStyle).Text("#").Bold();
                header.Cell().Element(HeaderCellStyle).Text(isMonth ? "Month" : "Date").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Bills").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Returns").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Net Qty").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Gross Purch.").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Discount").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Returns Amt").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Net Purch.").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Cash Paid").Bold();
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Balance").Bold();

                static IContainer HeaderCellStyle(IContainer c) =>
                    c.Background(Colors.Grey.Lighten4)
                     .BorderBottom(1.5f)
                     .BorderColor(Colors.Grey.Darken1)
                     .PaddingVertical(4)
                     .PaddingHorizontal(4);
            });

            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var bg = i % 2 == 0 ? Colors.White : Colors.Grey.Lighten5;

                table.Cell().Element(c => CellStyle(c, bg)).Text((i + 1).ToString());
                table.Cell().Element(c => CellStyle(c, bg)).Text(item.PeriodLabel).SemiBold();
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text(item.InvoiceCount.ToString());
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text(item.ReturnCount.ToString());
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text($"{item.NetQty:#,##0.##}");
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text($"{item.GrossPurchases:#,##0.00}");
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text($"{item.Discount:#,##0.00}");
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text($"{item.ReturnAmount:#,##0.00}")
                    .FontColor(item.ReturnAmount > 0 ? Colors.Red.Darken2 : Colors.Grey.Darken4);
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text($"{item.NetPurchases:#,##0.00}")
                    .Bold()
                    .FontColor(Colors.Indigo.Darken2);
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text($"{item.CashPaid:#,##0.00}");
                table.Cell().Element(c => CellStyle(c, bg)).AlignRight().Text($"{item.CreditBalance:#,##0.00}")
                    .FontColor(item.CreditBalance > 0 ? Colors.Amber.Darken3 : Colors.Grey.Darken3);
            }

            table.Cell().ColumnSpan(2).Element(TotalCellStyle).Text("GRAND TOTALS").Bold();
            table.Cell().Element(TotalCellStyle).AlignRight().Text(_header.TotalInvoices.ToString()).Bold();
            table.Cell().Element(TotalCellStyle).AlignRight().Text(_header.TotalReturnInvoices.ToString()).Bold();
            table.Cell().Element(TotalCellStyle).AlignRight().Text($"{_header.NetQty:#,##0.##}").Bold();
            table.Cell().Element(TotalCellStyle).AlignRight().Text($"{_header.TotalGrossPurchases:#,##0.00}").Bold();
            table.Cell().Element(TotalCellStyle).AlignRight().Text($"{_header.TotalDiscount:#,##0.00}").Bold();
            table.Cell().Element(TotalCellStyle).AlignRight().Text($"{_header.TotalReturnAmount:#,##0.00}").Bold()
                .FontColor(_header.TotalReturnAmount > 0 ? Colors.Red.Darken2 : Colors.Grey.Darken4);
            table.Cell().Element(TotalCellStyle).AlignRight().Text($"{_header.TotalNetPurchases:#,##0.00}").Bold()
                .FontColor(Colors.Indigo.Darken2);
            table.Cell().Element(TotalCellStyle).AlignRight().Text($"{_header.TotalCashPaid:#,##0.00}").Bold();
            table.Cell().Element(TotalCellStyle).AlignRight().Text($"{_header.TotalCreditBalance:#,##0.00}").Bold();

            static IContainer CellStyle(IContainer c, string bg) =>
                c.Background(bg)
                 .BorderBottom(0.5f)
                 .BorderColor(Colors.Grey.Lighten3)
                 .PaddingVertical(3.5f)
                 .PaddingHorizontal(4);

            static IContainer TotalCellStyle(IContainer c) =>
                c.Background(Colors.Grey.Lighten3)
                 .BorderTop(1.5f)
                 .BorderBottom(1.5f)
                 .BorderColor(Colors.Grey.Darken2)
                 .PaddingVertical(4.5f)
                 .PaddingHorizontal(4);
        });
    }

    private void ComposeFooter(IContainer container)
    {
        container.BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(4).Row(row =>
        {
            row.RelativeItem().Text(x =>
            {
                x.Span("RetailSuite Financial Reporting  |  Page ");
                x.CurrentPageNumber();
                x.Span(" of ");
                x.TotalPages();
            });

            row.AutoItem().Text($"Confidential — Printed: {DateTime.Now:yyyy-MM-dd HH:mm}")
                .FontSize(7.5f)
                .FontColor(Colors.Grey.Darken1);
        });
    }
}
