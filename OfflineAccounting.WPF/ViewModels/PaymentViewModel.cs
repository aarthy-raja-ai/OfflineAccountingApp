using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Domain.Constants;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class PaymentViewModel : ObservableObject
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IAccountingService _accountingService;
        private readonly IUserContext _userContext;
        private readonly IAuditService _auditService;

        [ObservableProperty]
        private ObservableCollection<Party> _parties = new();

        [ObservableProperty]
        private ObservableCollection<Payment> _payments = new();

        [ObservableProperty]
        private ObservableCollection<Invoice> _outstandingInvoices = new();

        [ObservableProperty]
        private ObservableCollection<Purchase> _outstandingPurchases = new();

        [ObservableProperty]
        private Payment _currentPayment = null!;

        [ObservableProperty]
        private Party? _selectedParty;

        async partial void OnSelectedPartyChanged(Party? value)
        {
            SelectedInvoice = null;
            SelectedPurchase = null;
            OutstandingInvoices.Clear();
            OutstandingPurchases.Clear();

            if (value != null)
            {
                var invoices = await _invoiceRepository.GetAllAsync();
                foreach (var inv in invoices.Where(i => i.PartyId == value.Id && i.BalanceAmount > 0))
                {
                    OutstandingInvoices.Add(inv);
                }

                var purchases = await _purchaseRepository.GetAllAsync();
                foreach (var pur in purchases.Where(p => p.PartyId == value.Id && p.BalanceAmount > 0))
                {
                    OutstandingPurchases.Add(pur);
                }
            }
        }

        [ObservableProperty]
        private Invoice? _selectedInvoice;

        [ObservableProperty]
        private Purchase? _selectedPurchase;

        public PaymentViewModel(
            IPaymentRepository paymentRepository, 
            IPartyRepository partyRepository,
            IInvoiceRepository invoiceRepository,
            IPurchaseRepository purchaseRepository,
            IAccountingService accountingService,
            IUserContext userContext,
            IAuditService auditService)
        {
            _paymentRepository = paymentRepository;
            _partyRepository = partyRepository;
            _invoiceRepository = invoiceRepository;
            _purchaseRepository = purchaseRepository;
            _accountingService = accountingService;
            _userContext = userContext;
            _auditService = auditService;

            CreateNewPayment();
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

        private void CreateNewPayment()
        {
            CurrentPayment = new Payment
            {
                Date = DateTime.Now,
                Type = Constants.PaymentTypes.Receipt, // Default to Money In
                Mode = Constants.PaymentModes.Cash
            };
            SelectedParty = null;
        }

        private async Task LoadDataAsync()
        {
            var p = await _partyRepository.GetAllAsync();
            Parties = new ObservableCollection<Party>(p);
            
            // Load last 20 payments for reference
            var paymentsList = await _paymentRepository.GetAllAsync(); // In real app, perform paging/limit
            Payments.Clear();
            foreach (var item in paymentsList)
            {
                Payments.Add(item);
            }
        }

        [RelayCommand]
        public async Task SavePaymentAsync()
        {
            if (SelectedParty == null)
            {
                MessageBox.Show("Please select a Party.");
                return;
            }
            if (CurrentPayment.Amount <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.");
                return;
            }

            // Validation against linked documents
            if (SelectedInvoice != null && CurrentPayment.Amount > SelectedInvoice.BalanceAmount)
            {
                MessageBox.Show($"Payment amount exceeds Invoice balance ({SelectedInvoice.BalanceAmount:N2}).");
                return;
            }
            if (SelectedPurchase != null && CurrentPayment.Amount > SelectedPurchase.BalanceAmount)
            {
                MessageBox.Show($"Payment amount exceeds Purchase balance ({SelectedPurchase.BalanceAmount:N2}).");
                return;
            }

            try
            {
                CurrentPayment.PartyId = SelectedParty.Id;
                CurrentPayment.CompanyId = _userContext.ActiveCompany!.Id;
                CurrentPayment.InvoiceId = SelectedInvoice?.Id;
                CurrentPayment.PurchaseId = SelectedPurchase?.Id;
                
                await _paymentRepository.AddAsync(CurrentPayment);

                // Update Linked Invoice
                if (SelectedInvoice != null)
                {
                    SelectedInvoice.PaidAmount += CurrentPayment.Amount;
                    SelectedInvoice.BalanceAmount -= CurrentPayment.Amount;
                    await _invoiceRepository.UpdateAsync(SelectedInvoice);
                }

                // Update Linked Purchase
                if (SelectedPurchase != null)
                {
                    SelectedPurchase.PaidAmount += CurrentPayment.Amount;
                    SelectedPurchase.BalanceAmount -= CurrentPayment.Amount;
                    await _purchaseRepository.UpdateAsync(SelectedPurchase);
                }

                // Post to Accounting (Double-entry)
                CurrentPayment.Party = SelectedParty;
                await _accountingService.PostPaymentAsync(CurrentPayment);

                // Update General Party Balance
                if (CurrentPayment.Type == Constants.PaymentTypes.Receipt)
                {
                    SelectedParty.CurrentBalance -= CurrentPayment.Amount;
                }
                else // Payment
                {
                    SelectedParty.CurrentBalance += CurrentPayment.Amount;
                }
                
                await _partyRepository.UpdateAsync(SelectedParty);

                await _auditService.LogActionAsync("Create", "Payment", CurrentPayment.Id.ToString(), $"{CurrentPayment.Type} of {CurrentPayment.Amount} for {SelectedParty.Name} against { (SelectedInvoice != null ? "Inv#"+SelectedInvoice.InvoiceNumber : SelectedPurchase != null ? "Pur#"+SelectedPurchase.ReferenceNumber : "Account" ) }");

                MessageBox.Show("Payment Recorded Successfully!");
                CreateNewPayment();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving payment: {ex.Message}");
            }
        }
    }
}
