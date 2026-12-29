using System;
using System.Text.RegularExpressions;

namespace Retailer.Infrastructure.Reporting.QuestPdf;

/// <summary>
/// Resolves formatted voucher numbers (e.g. "SL-101", "PU-25", "PV-12") to their
/// corresponding web application routes so PDF reports can embed clickable hyperlinks.
/// </summary>
public static class VoucherLinkHelper
{
    public static string? GetVoucherWebRoute(string? rawVoucherNo, string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(rawVoucherNo)) return null;

        string trimmed = rawVoucherNo.Trim();
        if (trimmed == "-") return null;

        string prefix = string.Empty;
        string cleanNo = trimmed;

        int dashIdx = trimmed.IndexOf('-');
        if (dashIdx > 0)
        {
            prefix = trimmed.Substring(0, dashIdx).ToUpperInvariant();
            cleanNo = trimmed.Substring(dashIdx + 1).Trim();
        }
        else
        {
            var match = Regex.Match(trimmed, @"^([A-Za-z]+)(\d+)$");
            if (match.Success)
            {
                prefix = match.Groups[1].Value.ToUpperInvariant();
                cleanNo = match.Groups[2].Value;
            }
        }

        if (string.IsNullOrWhiteSpace(cleanNo)) return null;

        string? relativePath = prefix switch
        {
            "PV" or "CPV" or "BPV" => $"/daily-entries/payment-voucher/{Uri.EscapeDataString(cleanNo)}",
            "RV" or "CRV" or "BRV" => $"/daily-entries/receipt-voucher/{Uri.EscapeDataString(cleanNo)}",
            "JV" => $"/daily-entries/journal-voucher/{Uri.EscapeDataString(cleanNo)}",
            "SL" or "SI" => $"/daily-entries/sale/{Uri.EscapeDataString(cleanNo)}",
            "PU" or "PI" => $"/daily-entries/purchase/{Uri.EscapeDataString(cleanNo)}",
            "SR" => $"/daily-entries/sale-return/{Uri.EscapeDataString(cleanNo)}",
            "PR" => $"/daily-entries/purchase-return/{Uri.EscapeDataString(cleanNo)}",
            "SA" or "ADJ" => $"/daily-entries/stock-adjustment/{Uri.EscapeDataString(cleanNo)}",
            "SS" or "SP" => $"/daily-entries/sale-supply/{Uri.EscapeDataString(cleanNo)}",
            "MF" => $"/daily-entries/manufacturing/{Uri.EscapeDataString(cleanNo)}",
            "SO" => $"/orders/sale-orders/{Uri.EscapeDataString(cleanNo)}",
            "PO" => $"/orders/purchase-orders/{Uri.EscapeDataString(cleanNo)}",
            "JO" => $"/orders/job-orders/{Uri.EscapeDataString(cleanNo)}",
            _ => null
        };

        if (string.IsNullOrEmpty(relativePath)) return null;

        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            return $"{baseUrl.TrimEnd('/')}{relativePath}";
        }

        return relativePath;
    }
}
