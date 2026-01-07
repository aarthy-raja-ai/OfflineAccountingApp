using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    public class InvoiceItem : System.ComponentModel.INotifyPropertyChanged
    {
        [Key]
        public int Id { get; set; }

        public int InvoiceId { get; set; }
        public Invoice Invoice { get; set; } = null!;

        public int ItemId { get; set; }
        public Item Item { get; set; } = null!;

        public string ItemName { get; set; } = string.Empty; 
        public string? Description { get; set; } 
        public string? HSNCode { get; set; } 

        private decimal _quantity;
        public decimal Quantity 
        { 
            get => _quantity; 
            set { _quantity = value; OnPropertyChanged(nameof(Quantity)); } 
        }

        private decimal _rate;
        public decimal Rate 
        { 
            get => _rate; 
            set { _rate = value; OnPropertyChanged(nameof(Rate)); } 
        }

        private decimal _discount;
        public decimal Discount 
        { 
            get => _discount; 
            set { _discount = value; OnPropertyChanged(nameof(Discount)); } 
        }

        public decimal TaxRate { get; set; }

        private decimal _taxAmount;
        public decimal TaxAmount 
        { 
            get => _taxAmount; 
            set { _taxAmount = value; OnPropertyChanged(nameof(TaxAmount)); } 
        }

        private decimal _cgst;
        public decimal CGST 
        { 
            get => _cgst; 
            set { _cgst = value; OnPropertyChanged(nameof(CGST)); } 
        }

        private decimal _sgst;
        public decimal SGST 
        { 
            get => _sgst; 
            set { _sgst = value; OnPropertyChanged(nameof(SGST)); } 
        }

        private decimal _igst;
        public decimal IGST 
        { 
            get => _igst; 
            set { _igst = value; OnPropertyChanged(nameof(IGST)); } 
        }

        private decimal _total;
        public decimal Total 
        { 
            get => _total; 
            set { _total = value; OnPropertyChanged(nameof(Total)); } 
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }
}
