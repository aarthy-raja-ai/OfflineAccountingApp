using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class AccountingService : IAccountingService
    {
        private readonly AppDbContext _context;

        public AccountingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task PostInvoiceAsync(Invoice invoice)
        {
            if (invoice.Party == null)
            {
                throw new ArgumentException("Invoice.Party cannot be null when posting to accounting");
            }

            var transaction = new AccountingTransaction
            {
                Date = invoice.Date,
                Narration = $"Invoice #{invoice.InvoiceNumber}",
                ReferenceId = invoice.Id,
                ReferenceType = "Invoice",
                CompanyId = invoice.CompanyId
            };

            // 1. Debit Party (Customer)
            var partyLedger = await GetOrCreatePartyLedgerAsync(invoice.Party);
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = partyLedger.Id,
                Amount = invoice.TotalAmount,
                IsDebit = true,
                Description = "Sales Invoice"
            });

            // 2. Credit Sales
            var salesLedger = await GetOrCreateLedgerAsync("Sales", "Income", invoice.CompanyId);
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = salesLedger.Id,
                Amount = invoice.TotalAmount - invoice.TotalTax,
                IsDebit = false,
                Description = "Sales Revenue"
            });

            // 3. Credit Tax Ledgers
            if (invoice.TotalCGST > 0)
            {
                var cgstLedger = await GetOrCreateLedgerAsync("Output CGST", "Liability", invoice.CompanyId);
                transaction.JournalEntries.Add(new JournalEntry { LedgerId = cgstLedger.Id, Amount = invoice.TotalCGST, IsDebit = false });
            }
            if (invoice.TotalSGST > 0)
            {
                var sgstLedger = await GetOrCreateLedgerAsync("Output SGST", "Liability", invoice.CompanyId);
                transaction.JournalEntries.Add(new JournalEntry { LedgerId = sgstLedger.Id, Amount = invoice.TotalSGST, IsDebit = false });
            }
            if (invoice.TotalIGST > 0)
            {
                var igstLedger = await GetOrCreateLedgerAsync("Output IGST", "Liability", invoice.CompanyId);
                transaction.JournalEntries.Add(new JournalEntry { LedgerId = igstLedger.Id, Amount = invoice.TotalIGST, IsDebit = false });
            }

            _context.AccountingTransactions.Add(transaction);
            await _context.SaveChangesAsync();
        }

        public async Task PostPaymentAsync(Payment payment)
        {
            if (payment.Party == null)
            {
                throw new ArgumentException("Payment.Party cannot be null when posting to accounting");
            }

            var transaction = new AccountingTransaction
            {
                Date = payment.Date,
                Narration = $"Payment: {payment.Mode}",
                ReferenceId = payment.Id,
                ReferenceType = "Payment",
                CompanyId = payment.CompanyId
            };

            // 1. Debit Ledger (usually the party or an expense)
            // For now assuming all payments are from parties
            var partyLedger = await GetOrCreatePartyLedgerAsync(payment.Party);
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = partyLedger.Id,
                Amount = payment.Amount,
                IsDebit = false, // Credit party (reducing their debt)
                Description = "Payment Received"
            });

            // 2. Debit Cash/Bank
            var targetLedgerName = payment.Mode == "Cash" ? "Cash" : "Bank";
            var assetLedger = await GetOrCreateLedgerAsync(targetLedgerName, "Asset", payment.CompanyId);
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = assetLedger.Id,
                Amount = payment.Amount,
                IsDebit = true
            });

            _context.AccountingTransactions.Add(transaction);
            await _context.SaveChangesAsync();
        }

        public async Task PostPurchaseAsync(Purchase purchase)
        {
            if (purchase.Party == null)
            {
                throw new ArgumentException("Purchase.Party cannot be null when posting to accounting");
            }

            var transaction = new AccountingTransaction
            {
                Date = purchase.Date,
                Narration = $"Purchase from {purchase.Party.Name}",
                ReferenceId = purchase.Id,
                ReferenceType = "Purchase",
                CompanyId = purchase.CompanyId
            };

            // 1. Debit Purchase (Expense)
            var purchaseLedger = await GetOrCreateLedgerAsync("Purchase", "Expense", purchase.CompanyId);
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = purchaseLedger.Id,
                Amount = purchase.TotalAmount - purchase.TotalTax,
                IsDebit = true,
                Description = "Inventory Purchase"
            });

            // 2. Debit Input Tax Ledgers
            if (purchase.TotalCGST > 0)
            {
                var cgstLedger = await GetOrCreateLedgerAsync("Input CGST", "Asset", purchase.CompanyId);
                transaction.JournalEntries.Add(new JournalEntry { LedgerId = cgstLedger.Id, Amount = purchase.TotalCGST, IsDebit = true });
            }
            if (purchase.TotalSGST > 0)
            {
                var sgstLedger = await GetOrCreateLedgerAsync("Input SGST", "Asset", purchase.CompanyId);
                transaction.JournalEntries.Add(new JournalEntry { LedgerId = sgstLedger.Id, Amount = purchase.TotalSGST, IsDebit = true });
            }
            if (purchase.TotalIGST > 0)
            {
                var igstLedger = await GetOrCreateLedgerAsync("Input IGST", "Asset", purchase.CompanyId);
                transaction.JournalEntries.Add(new JournalEntry { LedgerId = igstLedger.Id, Amount = purchase.TotalIGST, IsDebit = true });
            }

            // 3. Credit Party (Vendor)
            var partyLedger = await GetOrCreatePartyLedgerAsync(purchase.Party);
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = partyLedger.Id,
                Amount = purchase.TotalAmount,
                IsDebit = false,
                Description = "Credit Purchase"
            });

            _context.AccountingTransactions.Add(transaction);
            await _context.SaveChangesAsync();
        }

        public async Task PostExpenseAsync(Expense expense)
        {
            var transaction = new AccountingTransaction
            {
                Date = expense.Date,
                Narration = string.IsNullOrEmpty(expense.Description) ? "Expense Payment" : expense.Description,
                ReferenceId = expense.Id,
                ReferenceType = "Expense",
                CompanyId = expense.CompanyId
            };

            // 1. Debit Expense Ledger
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = expense.LedgerId,
                Amount = expense.Amount,
                IsDebit = true,
                Description = "Expense incurred"
            });

            // 2. Credit Cash/Bank
            var targetLedgerName = expense.Mode == "Cash" ? "Cash" : "Bank";
            var assetLedger = await GetOrCreateLedgerAsync(targetLedgerName, "Asset", expense.CompanyId);
            transaction.JournalEntries.Add(new JournalEntry
            {
                LedgerId = assetLedger.Id,
                Amount = expense.Amount,
                IsDebit = false,
                Description = $"Paid via {expense.Mode}"
            });

            _context.AccountingTransactions.Add(transaction);
            await _context.SaveChangesAsync();
            
            // Link transaction back to expense
            expense.TransactionId = transaction.Id;
            _context.Expenses.Update(expense);
            await _context.SaveChangesAsync();
        }

        public async Task SeedDefaultLedgersAsync(int companyId)
        {
            var defaultLedgers = new List<(string Name, string Group)>
            {
                ("Cash", "Asset"),
                ("Bank", "Asset"),
                ("Sales", "Income"),
                ("Purchase", "Expense"),
                ("Output CGST", "Liability"),
                ("Output SGST", "Liability"),
                ("Output IGST", "Liability"),
                ("Input CGST", "Asset"),
                ("Input SGST", "Asset"),
                ("Input IGST", "Asset")
            };

            foreach (var dl in defaultLedgers)
            {
                await GetOrCreateLedgerAsync(dl.Name, dl.Group, companyId);
            }
        }

        public async Task<Ledger> GetOrCreatePartyLedgerAsync(Party party)
        {
            var name = $"{party.Name} ({party.Type})";
            var group = party.Type == "Customer" ? "Asset" : "Liability"; // Debtors (Asset) vs Creditors (Liability)
            return await GetOrCreateLedgerAsync(name, group, party.CompanyId);
        }

        private async Task<Ledger> GetOrCreateLedgerAsync(string name, string group, int companyId)
        {
            var ledger = await _context.Ledgers
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(l => l.Name == name && l.CompanyId == companyId);

            if (ledger == null)
            {
                ledger = new Ledger
                {
                    Name = name,
                    Group = group,
                    CompanyId = companyId
                };
                _context.Ledgers.Add(ledger);
                await _context.SaveChangesAsync();
            }
            return ledger;
        }
    }
}
