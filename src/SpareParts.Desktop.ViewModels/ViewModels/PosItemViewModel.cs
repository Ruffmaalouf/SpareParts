using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    public class PosItemViewModel : INotifyPropertyChanged
    {
        private int _partId;
        private string _description = string.Empty;
        private string _partNumber = string.Empty;
        private int _quantity;
        private decimal _unitPrice;
        private decimal _baseAmount;
        private int? _available;
        private string _priceInput = "0";

        public int PartId
        {
            get => _partId;
            set
            {
                if (_partId == value)
                {
                    return;
                }

                _partId = value;
                OnPropertyChanged(nameof(PartId));
            }
        }

        public string Description
        {
            get => _description;
            set
            {
                if (_description == value)
                {
                    return;
                }

                _description = value;
                OnPropertyChanged(nameof(Description));
            }
        }

        /// <summary>The manufacturer number; the part id until it is known for lines read from a saved invoice.</summary>
        public string PartNumber
        {
            get => _partNumber;
            set
            {
                if (_partNumber == value)
                {
                    return;
                }

                _partNumber = value;
                OnPropertyChanged(nameof(PartNumber));
            }
        }

        public string CarName { get; init; } = string.Empty;
        public bool HasCarName => !string.IsNullOrWhiteSpace(CarName);

        /// <summary>How many this sale may take; unknown for lines read from a saved invoice.</summary>
        public int? Available
        {
            get => _available;
            set
            {
                if (_available == value)
                {
                    return;
                }

                _available = value;
                OnPropertyChanged(nameof(Available));
                OnPropertyChanged(nameof(IsTooMany));
                OnPropertyChanged(nameof(CanIncrease));
                OnPropertyChanged(nameof(StockWarning));
            }
        }

        public bool IsTooMany => _available.HasValue && _quantity > _available.Value;
        public bool CanIncrease => !_available.HasValue || _quantity < _available.Value;
        public string StockWarning => IsTooMany ? $"Only {_available} in stock" : string.Empty;

        public int Quantity
        {
            get => _quantity;
            set
            {
                if (_quantity == value)
                {
                    return;
                }

                _quantity = value;
                OnPropertyChanged(nameof(Quantity));
                OnPropertyChanged(nameof(LineTotal));
                OnPropertyChanged(nameof(IsTooMany));
                OnPropertyChanged(nameof(CanIncrease));
                OnPropertyChanged(nameof(StockWarning));
            }
        }

        public decimal UnitPrice
        {
            get => _unitPrice;
            set
            {
                if (_unitPrice == value)
                {
                    return;
                }

                _unitPrice = value;
                if (!PartFinderText.TryReadAmount(_priceInput, out var typed) || typed != value)
                {
                    _priceInput = PartFinderText.Input(value);
                    OnPropertyChanged(nameof(PriceInput));
                }

                OnPropertyChanged(nameof(UnitPrice));
                OnPropertyChanged(nameof(LineTotal));
            }
        }

        /// <summary>The unit price as it is being typed.</summary>
        public string PriceInput
        {
            get => _priceInput;
            set
            {
                if (_priceInput == value)
                {
                    return;
                }

                _priceInput = value;
                OnPropertyChanged(nameof(PriceInput));
                UnitPrice = PartFinderText.TryReadAmount(value, out var price) && price > 0m ? price : 0m;
            }
        }

        public decimal BaseAmount
        {
            get => _baseAmount;
            set
            {
                if (_baseAmount == value)
                {
                    return;
                }

                _baseAmount = value;
                OnPropertyChanged(nameof(BaseAmount));
            }
        }

        public decimal LineTotal => Quantity * UnitPrice;

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
