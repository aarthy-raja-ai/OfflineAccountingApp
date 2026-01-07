using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class JournalEntryViewModel : ObservableObject
    {
        private readonly ILedgerRepository _ledgerRepository;
        private readonly IAccountingTransactionRepository _transactionRepository;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private ObservableCollection<Ledger> _ledgers = new();

        [ObservableProperty]
        private ObservableCollection<AccountingTransaction> _transactions = new();

        [ObservableProperty]
        private AccountingTransaction _currentTransaction = null!;

        [ObservableProperty]
        private ObservableCollection<JournalEntry> _currentEntries = new();

        [ObservableProperty]
        private Ledger? _selectedLedger;

        [ObservableProperty]
        private decimal _entryAmount;

        [ObservableProperty]
        private bool _isDebit = true;

        [ObservableProperty]
        private string _entryDescription = "";

        public JournalEntryViewModel(
            ILedgerRepository ledgerRepository,
            IAccountingTransactionRepository transactionRepository,
            IUserContext userContext)
        {
            _ledgerRepository = ledgerRepository;
            _transactionRepository = transactionRepository;
            _userContext = userContext;

            CreateNewTransaction();
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            await LoadDataAsync();
        }

        private void CreateNewTransaction()
        {
            CurrentTransaction = new AccountingTransaction
            {
                Date = DateTime.Today,
                Narration = ""
            };
            CurrentEntries.Clear();
        }

        private async Task LoadDataAsync()
        {
            var ledgers = await _ledgerRepository.GetAllAsync();
            Ledgers.Clear();
            foreach (var l in ledgers.Where(x => x.CompanyId == _userContext.ActiveCompany!.Id))
            {
                Ledgers.Add(l);
            }

            var txns = await _transactionRepository.GetAllAsync();
            Transactions.Clear();
            foreach (var t in txns.Where(x => x.CompanyId == _userContext.ActiveCompany!.Id).OrderByDescending(x => x.Date).Take(50))
            {
                Transactions.Add(t);
            }
        }

        [RelayCommand]
        public void AddEntry()
        {
            if (SelectedLedger == null || EntryAmount <= 0)
            {
                MessageBox.Show("Please select a Ledger and enter an Amount.");
                return;
            }

            var entry = new JournalEntry
            {
                LedgerId = SelectedLedger.Id,
                Ledger = SelectedLedger,
                Amount = EntryAmount,
                IsDebit = IsDebit,
                Description = EntryDescription
            };
            CurrentEntries.Add(entry);

            // Reset
            SelectedLedger = null;
            EntryAmount = 0;
            EntryDescription = "";
        }

        [RelayCommand]
        public void RemoveEntry(JournalEntry entry)
        {
            CurrentEntries.Remove(entry);
        }

        [RelayCommand]
        public async Task SaveTransactionAsync()
        {
            if (CurrentEntries.Count < 2)
            {
                MessageBox.Show("A Journal Entry must have at least 2 entries (Debit and Credit).");
                return;
            }

            decimal totalDebit = CurrentEntries.Where(e => e.IsDebit).Sum(e => e.Amount);
            decimal totalCredit = CurrentEntries.Where(e => !e.IsDebit).Sum(e => e.Amount);

            if (totalDebit != totalCredit)
            {
                MessageBox.Show($"Debits ({totalDebit:N2}) must equal Credits ({totalCredit:N2}).");
                return;
            }

            if (string.IsNullOrWhiteSpace(CurrentTransaction.Narration))
            {
                MessageBox.Show("Please enter a Narration for this entry.");
                return;
            }

            try
            {
                CurrentTransaction.CompanyId = _userContext.ActiveCompany!.Id;
                CurrentTransaction.ReferenceType = "Manual";
                foreach (var entry in CurrentEntries)
                {
                    CurrentTransaction.JournalEntries.Add(new JournalEntry
                    {
                        LedgerId = entry.LedgerId,
                        Amount = entry.Amount,
                        IsDebit = entry.IsDebit,
                        Description = entry.Description
                    });
                }

                await _transactionRepository.AddAsync(CurrentTransaction);

                MessageBox.Show("Journal Entry saved successfully!");
                CreateNewTransaction();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving: {ex.Message}");
            }
        }
    }
}
