using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OfflineAccounting.Application.Services;

namespace OfflineAccounting.WPF.Controls
{
    public partial class SmartComboBox : UserControl, INotifyPropertyChanged
    {
        private readonly FuzzySearchService _fuzzySearch;
        private ObservableCollection<object> _filteredItems;
        private string _searchText;

        public event PropertyChangedEventHandler? PropertyChanged;

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(SmartComboBox), 
                new PropertyMetadata(null, OnItemsSourceChanged));

        public static readonly DependencyProperty DisplayMemberPathProperty =
            DependencyProperty.Register(nameof(DisplayMemberPath), typeof(string), typeof(SmartComboBox), 
                new PropertyMetadata("Name"));

        public static readonly DependencyProperty FuzzyThresholdProperty =
            DependencyProperty.Register(nameof(FuzzyThreshold), typeof(double), typeof(SmartComboBox), 
                new PropertyMetadata(0.6));

        public IEnumerable? ItemsSource
        {
            get => (IEnumerable?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public string DisplayMemberPath
        {
            get => (string)GetValue(DisplayMemberPathProperty);
            set => SetValue(DisplayMemberPathProperty, value);
        }

        public double FuzzyThreshold
        {
            get => (double)GetValue(FuzzyThresholdProperty);
            set => SetValue(FuzzyThresholdProperty, value);
        }

        public ObservableCollection<object> FilteredItems
        {
            get => _filteredItems;
            set
            {
                _filteredItems = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredItems)));
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SearchText)));
                FilterItems(value);
            }
        }

        public SmartComboBox()
        {
            InitializeComponent();
            _fuzzySearch = new FuzzySearchService();
            _filteredItems = new ObservableCollection<object>();
            _searchText = string.Empty;
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SmartComboBox control)
            {
                control.RefreshFilteredItems();
            }
        }

        private void RefreshFilteredItems()
        {
            FilteredItems.Clear();
            
            if (ItemsSource != null)
            {
                foreach (var item in ItemsSource)
                {
                    FilteredItems.Add(item);
                }
            }
        }

        private void FilterItems(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText) || ItemsSource == null)
            {
                RefreshFilteredItems();
                return;
            }

            var items = ItemsSource.Cast<object>().ToList();
            
            // Use fuzzy search to filter
            var results = _fuzzySearch.Search(
                items,
                searchText,
                item => GetPropertyValue(item, DisplayMemberPath),
                FuzzyThreshold
            );

            FilteredItems.Clear();
            foreach (var item in results)
            {
                FilteredItems.Add(item);
            }

            // Auto-open dropdown if there are results
            if (FilteredItems.Count > 0)
            {
                MainComboBox.IsDropDownOpen = true;
            }
        }

        private string GetPropertyValue(object item, string propertyName)
        {
            var property = item.GetType().GetProperty(propertyName);
            return property?.GetValue(item)?.ToString() ?? string.Empty;
        }

        private void MainComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Update search text when item is selected
            if (MainComboBox.SelectedItem != null)
            {
                SearchText = GetPropertyValue(MainComboBox.SelectedItem, DisplayMemberPath);
            }
        }
    }
}
