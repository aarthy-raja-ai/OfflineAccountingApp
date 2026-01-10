using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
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
    public partial class ExpenseViewModel : ObservableObject
    {
        private readonly IExpenseService _expenseService;
        private readonly ILedgerRepository _ledgerRepository;
        private readonly IExpenseCategoryRepository _categoryRepository;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private ObservableCollection<Expense> _expenses = new();

        [ObservableProperty]
        private ObservableCollection<Ledger> _expenseLedgers = new();

        [ObservableProperty]
        private ObservableCollection<ExpenseCategory> _categories = new();

        [ObservableProperty]
        private Expense _currentExpense = null!;

        [ObservableProperty]
        private Ledger? _selectedLedger;

        [ObservableProperty]
        private ExpenseCategory? _selectedCategory;

        public ExpenseViewModel(
            IExpenseService expenseService,
            ILedgerRepository ledgerRepository,
            IExpenseCategoryRepository categoryRepository,
            IUserContext userContext)
        {
            _expenseService = expenseService;
            _ledgerRepository = ledgerRepository;
            _categoryRepository = categoryRepository;
            _userContext = userContext;

            CreateNewExpense();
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

        private void CreateNewExpense()
        {
            CurrentExpense = new Expense
            {
                Date = DateTime.Now,
                Mode = Constants.PaymentModes.Cash
            };
            SelectedLedger = null;
        }

        private async Task LoadDataAsync()
        {
            var expenses = await _expenseService.GetAllExpensesAsync();
            Expenses.Clear();
            foreach (var item in expenses)
            {
                Expenses.Add(item);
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
        public void PickReceipt()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg, *.jpeg, *.png, *.pdf)|*.jpg;*.jpeg;*.png;*.pdf"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                CurrentExpense.ReceiptPath = openFileDialog.FileName;
                OnPropertyChanged(nameof(CurrentExpense));
            }
        }

        [RelayCommand]
        public async Task SaveExpenseAsync()
        {
            if (SelectedLedger == null)
            {
                MessageBox.Show("Please select an Expense Category.");
                return;
            }
            if (CurrentExpense.Amount <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.");
                return;
            }

            try
            {
                CurrentExpense.LedgerId = SelectedLedger.Id;
                CurrentExpense.CategoryId = SelectedCategory?.Id;
                CurrentExpense.CompanyId = _userContext.ActiveCompany!.Id;

                if (!string.IsNullOrEmpty(CurrentExpense.ReceiptPath) && System.IO.File.Exists(CurrentExpense.ReceiptPath))
                {
                    // Copy receipt to local storage
                    var savedPath = await _expenseService.SaveReceiptAsync(CurrentExpense.ReceiptPath);
                    CurrentExpense.ReceiptPath = savedPath;
                }

                await _expenseService.CreateExpenseAsync(CurrentExpense);

                MessageBox.Show("Expense recorded successfully!");
                CreateNewExpense();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving expense: {ex.Message}");
            }
        }

        [RelayCommand]
        public async Task DeleteExpenseAsync(Expense expense)
        {
            if (MessageBox.Show("Are you sure you want to delete this expense?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _expenseService.DeleteExpenseAsync(expense.Id);
                await LoadDataAsync();
            }
        }
        [RelayCommand]
        public async Task AddCategoryAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            
            var category = new ExpenseCategory { Name = name, CompanyId = _userContext.ActiveCompany!.Id };
            await _categoryRepository.AddAsync(category);
            await LoadDataAsync();
        }

        [RelayCommand]
        public async Task DeleteCategoryAsync(ExpenseCategory category)
        {
            if (MessageBox.Show($"Delete category '{category.Name}'?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _categoryRepository.DeleteAsync(category.Id);
                await LoadDataAsync();
            }
        }
    }
}
