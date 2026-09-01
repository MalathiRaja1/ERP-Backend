using ERP.Api.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Services;

public interface IPdfService
{
    byte[] GenerateInvoicePdf(Invoice invoice, CompanySettings company);
    byte[] GenerateQuotationPdf(Quotation quotation, CompanySettings company);
}

public class PdfService : IPdfService
{
    public byte[] GenerateInvoicePdf(Invoice invoice, CompanySettings company)
    {
        var order = invoice.SalesOrder!;
        var customer = order.Customer!;
        var paid = invoice.Payments.Sum(p => p.Amount);
        var due = invoice.TotalAmount - paid;
        var isIntraState = !string.IsNullOrWhiteSpace(customer.State) &&
            string.Equals(company.State?.Trim(), customer.State.Trim(), StringComparison.OrdinalIgnoreCase);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(string.IsNullOrEmpty(company.CompanyName) ? "Your Company" : company.CompanyName).FontSize(18).Bold();
                            if (!string.IsNullOrEmpty(company.Address)) c.Item().Text(company.Address).FontSize(9);
                            if (!string.IsNullOrEmpty(company.Gstin)) c.Item().Text($"GSTIN: {company.Gstin}").FontSize(9);
                        });
                        row.ConstantItem(200).Column(c =>
                        {
                            c.Item().AlignRight().Text("TAX INVOICE").FontSize(16).Bold();
                            c.Item().AlignRight().Text(invoice.InvoiceNumber).FontSize(11).FontColor(Colors.Grey.Darken1);
                        });
                    });
                    col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingTop(16).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Bill To").Bold();
                            c.Item().Text(customer.Name);
                            if (!string.IsNullOrEmpty(customer.Address)) c.Item().Text(customer.Address);
                            if (!string.IsNullOrEmpty(customer.State)) c.Item().Text($"State: {customer.State}");
                            if (!string.IsNullOrEmpty(customer.Gstin)) c.Item().Text($"GSTIN: {customer.Gstin}");
                        });
                        row.ConstantItem(200).Column(c =>
                        {
                            c.Item().AlignRight().Text($"Issue Date: {invoice.IssueDate:d}");
                            c.Item().AlignRight().Text($"Due Date: {invoice.DueDate:d}");
                            c.Item().AlignRight().Text($"Status: {invoice.Status}");
                            c.Item().AlignRight().Text($"Order Ref: {order.OrderNumber}");
                        });
                    });

                    col.Item().PaddingTop(16).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.RelativeColumn(1.2f);
                            c.RelativeColumn(0.8f);
                            c.RelativeColumn(1.2f);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1.3f);
                            c.RelativeColumn(1.3f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Product").Bold();
                            header.Cell().Text("HSN").Bold();
                            header.Cell().Text("Qty").Bold();
                            header.Cell().AlignRight().Text("Unit Price").Bold();
                            header.Cell().AlignRight().Text("GST%").Bold();
                            header.Cell().AlignRight().Text("Taxable").Bold();
                            header.Cell().AlignRight().Text("Total").Bold();
                            header.Cell().ColumnSpan(7).PaddingTop(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                        });

                        foreach (var item in order.Items)
                        {
                            var lineSubtotal = item.Quantity * item.UnitPrice;
                            var lineTax = Math.Round(lineSubtotal * item.TaxRatePercent / 100m, 2);
                            table.Cell().Text(item.Product?.Name ?? "");
                            table.Cell().Text(item.Product?.HsnCode ?? "-");
                            table.Cell().Text(item.Quantity.ToString());
                            table.Cell().AlignRight().Text($"₹{item.UnitPrice:F2}");
                            table.Cell().AlignRight().Text($"{item.TaxRatePercent:F1}%");
                            table.Cell().AlignRight().Text($"₹{lineSubtotal:F2}");
                            table.Cell().AlignRight().Text($"₹{lineSubtotal + lineTax:F2}");
                        }
                    });

                    col.Item().PaddingTop(16).AlignRight().Column(totals =>
                    {
                        totals.Item().Text($"Subtotal (Taxable Value): ₹{invoice.Subtotal:F2}");
                        if (isIntraState)
                        {
                            totals.Item().Text($"CGST: ₹{invoice.CgstAmount:F2}");
                            totals.Item().Text($"SGST: ₹{invoice.SgstAmount:F2}");
                        }
                        else
                        {
                            totals.Item().Text($"IGST: ₹{invoice.IgstAmount:F2}");
                        }
                        totals.Item().PaddingTop(4).Text($"Grand Total: ₹{invoice.TotalAmount:F2}").FontSize(13).Bold();
                        totals.Item().Text($"Paid: ₹{paid:F2}");
                        totals.Item().Text($"Amount Due: ₹{due:F2}").FontColor(due > 0 ? Colors.Red.Medium : Colors.Green.Medium).Bold();
                    });

                    if (!string.IsNullOrEmpty(invoice.Irn))
                    {
                        col.Item().PaddingTop(16).Background(Colors.Grey.Lighten3).Padding(8).Column(c =>
                        {
                            c.Item().Text("e-Invoice Details").Bold().FontSize(9);
                            c.Item().Text($"IRN: {invoice.Irn}").FontSize(8);
                            if (!string.IsNullOrEmpty(invoice.AckNumber)) c.Item().Text($"Ack No: {invoice.AckNumber}").FontSize(8);
                            if (invoice.AckDate.HasValue) c.Item().Text($"Ack Date: {invoice.AckDate:d}").FontSize(8);
                        });
                    }

                    if (!string.IsNullOrEmpty(invoice.TermsAndConditions))
                    {
                        col.Item().PaddingTop(16).Text("Terms & Conditions").Bold();
                        col.Item().Text(invoice.TermsAndConditions).FontSize(9);
                    }
                });

                page.Footer().AlignCenter().Text("Generated by ERP System — This is a computer-generated invoice.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });

        return document.GeneratePdf();
    }

    public byte[] GenerateQuotationPdf(Quotation quotation, CompanySettings company)
    {
        var customer = quotation.Customer!;
        var isIntraState = !string.IsNullOrWhiteSpace(customer.State) &&
            string.Equals(company.State?.Trim(), customer.State.Trim(), StringComparison.OrdinalIgnoreCase);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(string.IsNullOrEmpty(company.CompanyName) ? "Your Company" : company.CompanyName).FontSize(18).Bold();
                            if (!string.IsNullOrEmpty(company.Address)) c.Item().Text(company.Address).FontSize(9);
                            if (!string.IsNullOrEmpty(company.Gstin)) c.Item().Text($"GSTIN: {company.Gstin}").FontSize(9);
                        });
                        row.ConstantItem(200).Column(c =>
                        {
                            c.Item().AlignRight().Text("QUOTATION").FontSize(16).Bold();
                            c.Item().AlignRight().Text(quotation.QuotationNumber).FontSize(11).FontColor(Colors.Grey.Darken1);
                        });
                    });
                    col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingTop(16).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Prepared For").Bold();
                            c.Item().Text(customer.Name);
                            if (!string.IsNullOrEmpty(customer.Address)) c.Item().Text(customer.Address);
                            if (!string.IsNullOrEmpty(customer.State)) c.Item().Text($"State: {customer.State}");
                            if (!string.IsNullOrEmpty(customer.Gstin)) c.Item().Text($"GSTIN: {customer.Gstin}");
                        });
                        row.ConstantItem(200).Column(c =>
                        {
                            c.Item().AlignRight().Text($"Date: {quotation.QuotationDate:d}");
                            c.Item().AlignRight().Text($"Valid Until: {quotation.ValidUntil:d}");
                            c.Item().AlignRight().Text($"Status: {quotation.Status}");
                        });
                    });

                    col.Item().PaddingTop(16).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.RelativeColumn(1.2f);
                            c.RelativeColumn(0.8f);
                            c.RelativeColumn(1.2f);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1.3f);
                            c.RelativeColumn(1.3f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Product").Bold();
                            header.Cell().Text("HSN").Bold();
                            header.Cell().Text("Qty").Bold();
                            header.Cell().AlignRight().Text("Unit Price").Bold();
                            header.Cell().AlignRight().Text("GST%").Bold();
                            header.Cell().AlignRight().Text("Taxable").Bold();
                            header.Cell().AlignRight().Text("Total").Bold();
                            header.Cell().ColumnSpan(7).PaddingTop(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                        });

                        foreach (var item in quotation.Items)
                        {
                            var lineSubtotal = item.Quantity * item.UnitPrice;
                            var lineTax = Math.Round(lineSubtotal * item.TaxRatePercent / 100m, 2);
                            table.Cell().Text(item.Product?.Name ?? "");
                            table.Cell().Text(item.Product?.HsnCode ?? "-");
                            table.Cell().Text(item.Quantity.ToString());
                            table.Cell().AlignRight().Text($"₹{item.UnitPrice:F2}");
                            table.Cell().AlignRight().Text($"{item.TaxRatePercent:F1}%");
                            table.Cell().AlignRight().Text($"₹{lineSubtotal:F2}");
                            table.Cell().AlignRight().Text($"₹{lineSubtotal + lineTax:F2}");
                        }
                    });

                    col.Item().PaddingTop(16).AlignRight().Column(totals =>
                    {
                        totals.Item().Text($"Subtotal (Taxable Value): ₹{quotation.Subtotal:F2}");
                        if (isIntraState)
                        {
                            totals.Item().Text($"CGST: ₹{quotation.CgstAmount:F2}");
                            totals.Item().Text($"SGST: ₹{quotation.SgstAmount:F2}");
                        }
                        else
                        {
                            totals.Item().Text($"IGST: ₹{quotation.IgstAmount:F2}");
                        }
                        totals.Item().PaddingTop(4).Text($"Grand Total: ₹{quotation.TotalAmount:F2}").FontSize(13).Bold();
                    });

                    if (!string.IsNullOrEmpty(quotation.Notes))
                    {
                        col.Item().PaddingTop(20).Text("Notes").Bold();
                        col.Item().Text(quotation.Notes).FontSize(9);
                    }

                    if (!string.IsNullOrEmpty(quotation.TermsAndConditions))
                    {
                        col.Item().PaddingTop(16).Text("Terms & Conditions").Bold();
                        col.Item().Text(quotation.TermsAndConditions).FontSize(9);
                    }
                });

                page.Footer().AlignCenter().Text("Generated by ERP System").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });

        return document.GeneratePdf();
    }
}
