using SpareParts.Domain.Inventory;
using System;
using System.ComponentModel;
using System.Linq;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One part in the search list of the sale screen.</summary>
    public sealed class PartFinderRow : INotifyPropertyChanged
    {
        private int _quantityInSale;
        private bool _isEditingPrice;
        private bool _isSavingPrice;
        private string _priceInput = string.Empty;

        public PartFinderRow(PartSearchItemDto part, string query, bool showCar, int quantityInSale)
        {
            Part = part;
            Query = query;
            ShowCar = showCar && !string.IsNullOrWhiteSpace(part.CarName);
            _quantityInSale = quantityInSale;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public PartSearchItemDto Part { get; }
        public string Query { get; }
        public bool ShowCar { get; }

        /// <summary>Add the part to the sale as soon as its missing price is saved.</summary>
        public bool AddAfterPrice { get; set; }

        public string Name => Part.ShortName;
        public string FullName => Part.Name;
        public string CarName => Part.CarName;
        public string Number => string.IsNullOrWhiteSpace(Part.OEMNumber) ? Part.InternalCode : Part.OEMNumber;
        public bool IsOut => Part.AvailableQuantity <= 0;
        public bool IsSold => IsOut && !string.IsNullOrWhiteSpace(Part.SoldInvoiceNumber);
        public bool CanAdd => Part.AvailableQuantity - _quantityInSale > 0;
        public string AddText => CanAdd ? "ADD" : "ADDED";
        public string StockText => PartFinderText.Count(Math.Max(0, Part.AvailableQuantity - _quantityInSale));

        // With several cars in the list the spec says more than the diagram; inside one car both help.
        public string Detail
        {
            get
            {
                if (IsSold) return Part.SoldInvoiceNumber!;
                if (ShowCar) return FirstFilled(Part.Detail, Part.Place, Part.CategoryName);
                var place = FirstFilled(Part.Place, Part.CategoryName);
                return string.Join(" · ", new[] { place, Part.Detail }.Where(text => !string.IsNullOrWhiteSpace(text)));
            }
        }

        public string StockNote
        {
            get
            {
                if (!IsOut) return _quantityInSale > 0 ? $"{_quantityInSale} in sale" : "in stock";
                if (Part.ReservedQuantity > 0) return "reserved";
                return IsSold ? "sold" : "in stock";
            }
        }

        public bool HasPrice => Part.SalePrice > 0m;
        public string PriceMark => PartFinderText.CurrencyMark(Part.Currency);
        public string PriceText => PartFinderText.Amount(Part.SalePrice);
        public string SoldText => $"SOLD {PartFinderText.CurrencyMark(Part.SoldCurrency)}{PartFinderText.Amount(Part.SoldPrice ?? 0m)}";
        public bool ShowPrice => !IsSold && HasPrice && !_isEditingPrice;
        public bool ShowSetPrice => !IsSold && !HasPrice && !_isEditingPrice;

        public int QuantityInSale
        {
            get => _quantityInSale;
            set
            {
                if (_quantityInSale == value) return;
                _quantityInSale = value;
                OnPropertyChanged(nameof(QuantityInSale));
                OnPropertyChanged(nameof(CanAdd));
                OnPropertyChanged(nameof(AddText));
                OnPropertyChanged(nameof(StockText));
                OnPropertyChanged(nameof(StockNote));
            }
        }

        public bool IsEditingPrice
        {
            get => _isEditingPrice;
            set
            {
                if (_isEditingPrice == value) return;
                _isEditingPrice = value;
                OnPropertyChanged(nameof(IsEditingPrice));
                OnPropertyChanged(nameof(ShowPrice));
                OnPropertyChanged(nameof(ShowSetPrice));
            }
        }

        public bool IsSavingPrice
        {
            get => _isSavingPrice;
            set
            {
                if (_isSavingPrice == value) return;
                _isSavingPrice = value;
                OnPropertyChanged(nameof(IsSavingPrice));
            }
        }

        public string PriceInput
        {
            get => _priceInput;
            set
            {
                if (_priceInput == value) return;
                _priceInput = value;
                OnPropertyChanged(nameof(PriceInput));
            }
        }

        public void SetPrice(decimal salePrice)
        {
            Part.SalePrice = salePrice;
            OnPropertyChanged(nameof(HasPrice));
            OnPropertyChanged(nameof(PriceText));
            OnPropertyChanged(nameof(ShowPrice));
            OnPropertyChanged(nameof(ShowSetPrice));
        }

        /// <summary>The typed text is exactly this part's number, barcode or code.</summary>
        public bool IsExactMatch(string typed)
        {
            var text = PartFinderText.Compact(typed);
            return text.Length > 2
                && new[] { Part.OEMNumber, Part.Barcode, Part.InternalCode }.Any(value => PartFinderText.Compact(value) == text);
        }

        private static string FirstFilled(params string?[] values)
            => values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;

        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
