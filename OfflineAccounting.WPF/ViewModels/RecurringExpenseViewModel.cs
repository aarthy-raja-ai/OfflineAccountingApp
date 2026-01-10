using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class RecurringExpenseViewModel : ObservableObject
    {
        private readonly IExpenseService _expenseService;
        private readonly ILedgerRepository _ledgerRepository;
        private readonly IExpenseCategoryRepository _categoryRepository;
        private readonly IRecurringExpenseRepository _recurringRepository;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private ObservableCollection<RecurringExpense> _recurringExpenses = new();

        [ObservableProperty]
        private ObservableCollection<Ledger> _expenseLedgers = new();

        [ObservableProperty]
        private ObservableCollection<ExpenseCategory> _categories = new();

        [ObservableProperty]
        private RecurringExpense _currentRecurring = null!;

        [ObservableProperty]
        private Ledger? _selectedLedger;

        [ObservableProperty]
        private ExpenseCategory? _selectedCategory;

        public List<string> Frequencies { get; } = new() { "Daily", "Weekly", "Monthly", "Yearly" };
        public List<string> Modes { get; } = Constants.PaymentModes.All;

        public RecurringExpenseViewModel(
            IExpenseService expenseService,
            ILedgerRepository ledgerRepository,
            IExpenseCategoryRepository categoryRepository,
            IRecurringExpenseRepository recurringRepository,
            IUserContext userContext)
        {
            _expenseService = expenseService;
            _ledgerRepository = ledgerRepository;
            _categoryRepository = categoryRepository;
            _recurringRepository = recurringRepository;
            _userContext = userContext;

            CreateNewRecurring();
            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            try
            {
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CreateNewRecurring()
        {
            CurrentRecurring = new RecurringExpense
            {
                StartDate = DateTime.Today,
                Frequency = "Monthly",
                Mode = Constants.PaymentModes.Cash,
                IsActive = true,
                AutoCreate = true
            };
            SelectedLedger = null;
            SelectedCategory = null;
        }

        private async Task LoadDataAsync()
        {
            var recurring = await _recurringRepository.GetAllAsync();
            RecurringExpenses.Clear();
            foreach (var item in recurring.Where(r => r.CompanyId == _userContext.ActiveCompany!.Id))
            {
                RecurringExpenses.Add(item);
            }

            var ledgers = await _ledgerRepository.GetAllAsync();
            ExpenseLedgers.Clear();
            foreach (var ledger in ledgers.Where(l => l.Group == "Expense"))
            {
                ExpenseLedgers.Add(ledger);
            }

            var categories = await _categoryRepository.GetAllAsync();
            Categories.Clear();
            foreach (var cat in categories.Where(c => c.CompanyId == _userContext.ActiveCompany!.Id))
            {
                Categories.Add(cat);
            }
        }

        [RelayCommand]
        public async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(CurrentRecurring.Name))
            {
                MessageBox.Show("Please enter a name.");
                return;
            }
            if (SelectedLedger == null)
            {
                MessageBox.Show("Please select a Ledger Account.");
                return;
            }
            if (CurrentRecurring.Amount <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.");
                return;
            }

            try
            {
                CurrentRecurring.LedgerId = SelectedLedger.Id;
                CurrentRecurring.CategoryId = SelectedCategory?.Id;
                CurrentRecurring.CompanyId = _userContext.ActiveCompany!.Id;

                if (CurrentRecurring.Id == 0)
                    await _recurringRepository.AddAsync(CurrentRecurring);
                else
                    await _recurringRepository.UpdateAsync(CurrentRecurring);

                MessageBox.Show("Recurring Expense saved successfully!");
                CreateNewRecurring();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving: {ex.Message}");
            }
        }

        [RelayCommand]
        public void Edit(RecurringExpense item)
        {
            CurrentRecurring = item;
            SelectedLedger = ExpenseLedgers.FirstOrDefault(l => l.Id == item.LedgerId);
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == item.CategoryId);
        }

        [RelayCommand]
        public async Task DeleteAsync(RecurringExpense item)
        {
            if (MessageBox.Show($"Delete recurring expense '{item.Name}'?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _recurringRepository.DeleteAsync(item.Id);
                await LoadDataAsync();
            }
        }
    }
}
