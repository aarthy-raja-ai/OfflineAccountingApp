using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Linq;

namespace OfflineAccounting.Infrastructure.Services
{
    public class DocumentService : IDocumentService
    {
        public object CreateInvoiceDocument(Invoice invoice, Company company)
        {
            var items = invoice.Items.Select(i => new DocItem 
            { 
                Name = i.ItemName, 
                Qty = i.Quantity, 
                Rate = i.Rate, 
                TaxRate = i.TaxRate,
                TaxAmount = i.TaxAmount,
                Total = i.Total 
            }).ToList();

            return CreatePrintDocument("TAX INVOICE", invoice.InvoiceNumber, invoice.Date, invoice.Party, items, invoice.TotalAmount, invoice.TotalTax, company);
        }

        public object CreateQuotationDocument(Quotation quotation, Company company)
        {
            var items = quotation.Items.Select(i => new DocItem 
            { 
                Name = i.ItemName, 
                Qty = i.Quantity, 
                Rate = i.Rate, 
                TaxRate = i.TaxRate,
                TaxAmount = i.TaxAmount,
                Total = i.Total 
            }).ToList();

            return CreatePrintDocument("QUOTATION", quotation.QuotationNumber, quotation.Date, quotation.Party, items, quotation.TotalAmount, quotation.TotalTax, company);
        }

        private FixedDocument CreatePrintDocument(string title, string? number, DateTime date, Party party, System.Collections.Generic.List<DocItem> items, decimal total, decimal tax, Company company)
        {
            FixedDocument fixedDoc = new FixedDocument();
            PageContent pageContent = new PageContent();
            FixedPage fixedPage = new FixedPage();

            // Set Page Size (A4)
            fixedPage.Width = 793; 
            fixedPage.Height = 1122;

            Border paddingBorder = new Border { Padding = new Thickness(40), Width = fixedPage.Width, Height = fixedPage.Height };
            Grid mainGrid = new Grid();
            paddingBorder.Child = mainGrid;

            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header (Company Info)
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Title & Doc Info
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Party Info
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Items Table
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Totals & Signatory

            // 1. Company Header
            Grid headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel companyInfo = new StackPanel();
            companyInfo.Children.Add(new TextBlock { Text = company.Name.ToUpper(), FontSize = 24, FontWeight = FontWeights.ExtraBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)) });
            companyInfo.Children.Add(new TextBlock { Text = company.Address, FontSize = 10, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0), Foreground = Brushes.DimGray });
            companyInfo.Children.Add(new TextBlock { Text = $"GSTIN: {company.GSTIN}", FontSize = 11, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 0) });
            companyInfo.Children.Add(new TextBlock { Text = $"📞 {company.PhoneNumber}  ✉️ {company.Email}", FontSize = 10, Margin = new Thickness(0, 2, 0, 0), Foreground = Brushes.Gray });
            Grid.SetColumn(companyInfo, 0);
            headerGrid.Children.Add(companyInfo);

            StackPanel titlePanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            titlePanel.Children.Add(new TextBlock { Text = title.ToUpper(), FontSize = 28, FontWeight = FontWeights.Black, Foreground = new SolidColorBrush(Color.FromRgb(37, 99, 235)) });
            titlePanel.Children.Add(new TextBlock { Text = "Original for Recipient", FontSize = 9, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, Foreground = Brushes.Gray });
            Grid.SetColumn(titlePanel, 1);
            headerGrid.Children.Add(titlePanel);

            Grid.SetRow(headerGrid, 0);
            mainGrid.Children.Add(headerGrid);

            // 2. Document Details Bar
            Border detailsBar = new Border { Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)), Padding = new Thickness(15), Margin = new Thickness(0, 25, 0, 0), CornerRadius = new CornerRadius(4), BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)), BorderThickness = new Thickness(1) };
            Grid detailsGrid = new Grid();
            detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            AddInfoStack(detailsGrid, "Invoice Number", number ?? "-", 0);
            AddInfoStack(detailsGrid, "Invoice Date", date.ToString("dd-MMM-yyyy"), 1);
            AddInfoStack(detailsGrid, "Place of Supply", company.State ?? "-", 2);

            detailsBar.Child = detailsGrid;
            Grid.SetRow(detailsBar, 1);
            mainGrid.Children.Add(detailsBar);

            // 3. Billing Info
            Grid partyGrid = new Grid { Margin = new Thickness(0, 25, 0, 0) };
            partyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            partyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel billTo = new StackPanel();
            billTo.Children.Add(new TextBlock { Text = "BILL TO", FontSize = 10, FontWeight = FontWeights.Black, Foreground = Brushes.SteelBlue, Margin = new Thickness(0, 0, 0, 5) });
            billTo.Children.Add(new TextBlock { Text = party?.Name ?? "Cash Customer", FontSize = 15, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42)) });
            billTo.Children.Add(new TextBlock { Text = party?.Address ?? "-", FontSize = 10, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0), Foreground = Brushes.DimGray });
            billTo.Children.Add(new TextBlock { Text = $"GSTIN: {party?.GSTIN ?? "-"}", FontSize = 10, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 0) });
            Grid.SetColumn(billTo, 0);
            partyGrid.Children.Add(billTo);

            Grid.SetRow(partyGrid, 2);
            mainGrid.Children.Add(partyGrid);

            // 4. Items Table
            Grid itemsTableGrid = new Grid { Margin = new Thickness(0, 30, 0, 0) };
            itemsTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(35) }); // S.No
            itemsTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Description
            itemsTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) }); // Qty
            itemsTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) }); // Rate
            itemsTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) }); // Tax%
            itemsTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) }); // TaxAmt
            itemsTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Amount

            // Table Header Row
            itemsTableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Border tableHeader = new Border { Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Padding = new Thickness(5, 10, 5, 10), CornerRadius = new CornerRadius(4, 4, 0, 0) };
            Grid tableHeaderGrid = new Grid();
            foreach (var col in itemsTableGrid.ColumnDefinitions) tableHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = col.Width });
            
            AddTableCell(tableHeaderGrid, "#", 0, true);
            AddTableCell(tableHeaderGrid, "Description", 1, true);
            AddTableCell(tableHeaderGrid, "Qty", 2, true);
            AddTableCell(tableHeaderGrid, "Rate", 3, true);
            AddTableCell(tableHeaderGrid, "Tax%", 4, true);
            AddTableCell(tableHeaderGrid, "Tax Amt", 5, true);
            AddTableCell(tableHeaderGrid, "Total", 6, true);
            
            tableHeader.Child = tableHeaderGrid;
            Grid.SetRow(tableHeader, 0);
            Grid.SetColumnSpan(tableHeader, 7);
            itemsTableGrid.Children.Add(tableHeader);

            // Item Rows
            int r = 1;
            foreach (var item in items)
            {
                itemsTableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Border rowBorder = new Border { Padding = new Thickness(5, 8, 5, 8), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = new SolidColorBrush(Color.FromRgb(241, 245, 249)) };
                Grid rowGrid = new Grid();
                foreach (var col in itemsTableGrid.ColumnDefinitions) rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = col.Width });

                AddTableCell(rowGrid, r.ToString(), 0);
                AddTableCell(rowGrid, item.Name, 1);
                AddTableCell(rowGrid, item.Qty.ToString("N0"), 2);
                AddTableCell(rowGrid, item.Rate.ToString("N2"), 3);
                AddTableCell(rowGrid, item.TaxRate.ToString("0") + "%", 4);
                AddTableCell(rowGrid, item.TaxAmount.ToString("N2"), 5);
                AddTableCell(rowGrid, item.Total.ToString("N2"), 6);

                rowBorder.Child = rowGrid;
                Grid.SetRow(rowBorder, r++);
                Grid.SetColumnSpan(rowBorder, 7);
                itemsTableGrid.Children.Add(rowBorder);
            }

            Grid.SetRow(itemsTableGrid, 3);
            mainGrid.Children.Add(itemsTableGrid);

            // 5. Footer (Totals & Signature)
            Grid footerGrid = new Grid { Margin = new Thickness(0, 30, 0, 0), VerticalAlignment = VerticalAlignment.Bottom };
            footerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            footerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Amount in Words
            TextBlock amtWords = new TextBlock { Text = $"Amount in Words: {NumberToWords((double)total)} Only", FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 10, 0, 10), TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(amtWords, 0);
            Grid.SetRow(amtWords, 0);
            footerGrid.Children.Add(amtWords);

            // Left Side: Terms or Notes
            StackPanel termsPanel = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            termsPanel.Children.Add(new TextBlock { Text = "Terms & Conditions:", FontSize = 9, FontWeight = FontWeights.Black, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 3) });
            termsPanel.Children.Add(new TextBlock { Text = "1. E.&O.E. Goods once sold will not be taken back.", FontSize = 8, Foreground = Brushes.DimGray });
            termsPanel.Children.Add(new TextBlock { Text = "2. Interest @ 18% p.a. will be charged if not paid on due date.", FontSize = 8, Foreground = Brushes.DimGray });
            termsPanel.Children.Add(new TextBlock { Text = "3. Subject to jurisdiction of local courts.", FontSize = 8, Foreground = Brushes.DimGray });
            Grid.SetColumn(termsPanel, 0);
            Grid.SetRow(termsPanel, 1);
            footerGrid.Children.Add(termsPanel);

            // Right Side: Totals
            StackPanel totalsPanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetRowSpan(totalsPanel, 2);
            
            AddSummaryRow(totalsPanel, "Taxable Amount:", total - tax);
            AddSummaryRow(totalsPanel, "Total Tax:", tax);

            Border grandTotalBorder = new Border { Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Padding = new Thickness(12, 8, 12, 8), CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 10, 0, 10) };
            Grid grandTotalGrid = new Grid { Width = 200 };
            grandTotalGrid.Children.Add(new TextBlock { Text = "TOTAL", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
            grandTotalGrid.Children.Add(new TextBlock { Text = "₹ " + total.ToString("N2"), FontSize = 16, FontWeight = FontWeights.Black, HorizontalAlignment = HorizontalAlignment.Right, Foreground = Brushes.White });
            grandTotalBorder.Child = grandTotalGrid;
            totalsPanel.Children.Add(grandTotalBorder);

            // Authorized Signatory
            TextBlock signBlock = new TextBlock { Text = $"For {company.Name}\n\n\n\n\nAuthorized Signatory", FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, TextAlignment = TextAlignment.Right };
            totalsPanel.Children.Add(signBlock);

            Grid.SetColumn(totalsPanel, 1);
            footerGrid.Children.Add(totalsPanel);

            Grid.SetRow(footerGrid, 4);
            mainGrid.Children.Add(footerGrid);

            fixedPage.Children.Add(paddingBorder);
            ((System.Windows.Markup.IAddChild)pageContent).AddChild(fixedPage);
            fixedDoc.Pages.Add(pageContent);

            return fixedDoc;
        }

        private void AddSummaryRow(StackPanel panel, string label, decimal val)
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 4), Width = 200 };
            g.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = Brushes.DimGray });
            g.Children.Add(new TextBlock { Text = "₹ " + val.ToString("N2"), FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right });
            panel.Children.Add(g);
        }

        private string NumberToWords(double number)
        {
            if (number == 0) return "Zero";
            if (number < 0) return "Minus " + NumberToWords(Math.Abs(number));

            long intPart = (long)number;
            int decPart = (int)Math.Round((number - intPart) * 100);

            string words = IntegerToWords(intPart);
            if (decPart > 0)
            {
                words += " and " + IntegerToWords(decPart) + " Paise";
            }
            return words;
        }

        private string IntegerToWords(long n)
        {
            if (n == 0) return "";
            if (n < 20)
            {
                string[] units = { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen" };
                return units[n];
            }
            if (n < 100)
            {
                string[] tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };
                return tens[n / 10] + ((n % 10 != 0) ? " " + IntegerToWords(n % 10) : "");
            }
            if (n < 1000) return IntegerToWords(n / 100) + " Hundred" + ((n % 100 != 0) ? " and " + IntegerToWords(n % 100) : "");
            if (n < 100000) return IntegerToWords(n / 1000) + " Thousand" + ((n % 1000 != 0) ? " " + IntegerToWords(n % 1000) : "");
            if (n < 10000000) return IntegerToWords(n / 100000) + " Lakh" + ((n % 100000 != 0) ? " " + IntegerToWords(n % 100000) : "");
            return IntegerToWords(n / 10000000) + " Crore" + ((n % 10000000 != 0) ? " " + IntegerToWords(n % 10000000) : "");
        }

        private void AddInfoStack(Grid grid, string label, string value, int column)
        {
            StackPanel stack = new StackPanel { Margin = new Thickness(5, 0, 5, 0) };
            stack.Children.Add(new TextBlock { Text = label.ToUpper(), FontSize = 8, FontWeight = FontWeights.Black, Foreground = Brushes.SteelBlue });
            stack.Children.Add(new TextBlock { Text = value, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42)) });
            Grid.SetColumn(stack, column);
            grid.Children.Add(stack);
        }

        private void AddTableCell(Grid grid, string text, int column, bool isHeader = false)
        {
            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = isHeader ? 11 : 10,
                FontWeight = isHeader ? FontWeights.Black : FontWeights.SemiBold,
                Foreground = isHeader ? Brushes.White : new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = (column >= 2) ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(5, 0, 5, 0)
            };
            Grid.SetColumn(tb, column);
            grid.Children.Add(tb);
        }

        private class DocItem
        {
            public string Name { get; set; } = string.Empty;
            public decimal Qty { get; set; }
            public decimal Rate { get; set; }
            public decimal TaxRate { get; set; }
            public decimal TaxAmount { get; set; }
            public decimal Total { get; set; }
        }
    }
}
