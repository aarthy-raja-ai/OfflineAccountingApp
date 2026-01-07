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
            return CreatePrintDocument("INVOICE", invoice.InvoiceNumber, invoice.Date, invoice.Party, invoice.Items.Select(i => new DocItem { Name = i.ItemName, Qty = i.Quantity, Rate = i.Rate, Total = i.Total }).ToList(), invoice.TotalAmount, invoice.TotalTax, company);
        }

        public object CreateQuotationDocument(Quotation quotation, Company company)
        {
            return CreatePrintDocument("QUOTATION", quotation.QuotationNumber, quotation.Date, quotation.Party, quotation.Items.Select(i => new DocItem { Name = i.ItemName, Qty = i.Quantity, Rate = i.Rate, Total = i.Total }).ToList(), quotation.TotalAmount, quotation.TotalTax, company);
        }

        private FixedDocument CreatePrintDocument(string title, string? number, DateTime date, Party party, System.Collections.Generic.List<DocItem> items, decimal total, decimal tax, Company company)
        {
            FixedDocument fixedDoc = new FixedDocument();
            PageContent pageContent = new PageContent();
            FixedPage fixedPage = new FixedPage();

            // Set Page Size (A4)
            fixedPage.Width = 793; // 8.27 inches * 96 DPI
            fixedPage.Height = 1122; // 11.69 inches * 96 DPI

            Border paddingBorder = new Border { Padding = new Thickness(40), Width = fixedPage.Width, Height = fixedPage.Height };
            Grid mainGrid = new Grid();
            paddingBorder.Child = mainGrid;

            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Address
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Items
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer

            // 1. Header
            StackPanel header = new StackPanel();
            header.Children.Add(new TextBlock { Text = company.Name, FontSize = 24, FontWeight = FontWeights.Bold });
            header.Children.Add(new TextBlock { Text = $"{company.Address}, {company.State}", FontSize = 12 });
            header.Children.Add(new TextBlock { Text = $"GSTIN: {company.GSTIN}", FontSize = 12 });
            header.Children.Add(new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, -40, 0, 0) });
            Grid.SetRow(header, 0);
            mainGrid.Children.Add(header);

            // 2. Info Section
            Grid infoGrid = new Grid { Margin = new Thickness(0, 30, 0, 0) };
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel partyInfo = new StackPanel();
            partyInfo.Children.Add(new TextBlock { Text = "Bill To:", FontWeight = FontWeights.Bold });
            partyInfo.Children.Add(new TextBlock { Text = party.Name });
            partyInfo.Children.Add(new TextBlock { Text = party.Address });
            partyInfo.Children.Add(new TextBlock { Text = $"GSTIN: {party.GSTIN}" });
            Grid.SetColumn(partyInfo, 0);
            infoGrid.Children.Add(partyInfo);

            StackPanel docInfo = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            docInfo.Children.Add(new TextBlock { Text = $"{title} No: {number}", FontWeight = FontWeights.Bold });
            docInfo.Children.Add(new TextBlock { Text = $"Date: {date:dd-MMM-yyyy}" });
            Grid.SetColumn(docInfo, 1);
            infoGrid.Children.Add(docInfo);

            Grid.SetRow(infoGrid, 1);
            mainGrid.Children.Add(infoGrid);

            // 3. Items Table
            DataGrid itemsGrid = new DataGrid
            {
                ItemsSource = items,
                AutoGenerateColumns = false,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                BorderThickness = new Thickness(0, 1, 0, 1),
                BorderBrush = Brushes.Black,
                Margin = new Thickness(0, 30, 0, 0)
            };
            itemsGrid.Columns.Add(new DataGridTextColumn { Header = "Item Description", Binding = new System.Windows.Data.Binding("Name"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            itemsGrid.Columns.Add(new DataGridTextColumn { Header = "Qty", Binding = new System.Windows.Data.Binding("Qty"), Width = 60 });
            itemsGrid.Columns.Add(new DataGridTextColumn { Header = "Rate", Binding = new System.Windows.Data.Binding("Rate"), Width = 100 });
            itemsGrid.Columns.Add(new DataGridTextColumn { Header = "Amount", Binding = new System.Windows.Data.Binding("Total"), Width = 100 });

            Grid.SetRow(itemsGrid, 2);
            mainGrid.Children.Add(itemsGrid);

            // 4. Totals
            StackPanel footer = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
            footer.Children.Add(new TextBlock { Text = $"Total Tax: ₹ {tax:N2}", FontSize = 14 });
            footer.Children.Add(new TextBlock { Text = $"Grand Total: ₹ {total:N2}", FontSize = 18, FontWeight = FontWeights.Bold });
            Grid.SetRow(footer, 3);
            mainGrid.Children.Add(footer);

            fixedPage.Children.Add(paddingBorder);
            ((System.Windows.Markup.IAddChild)pageContent).AddChild(fixedPage);
            fixedDoc.Pages.Add(pageContent);

            return fixedDoc;
        }

        private class DocItem
        {
            public string Name { get; set; } = string.Empty;
            public decimal Qty { get; set; }
            public decimal Rate { get; set; }
            public decimal Total { get; set; }
        }
    }
}
