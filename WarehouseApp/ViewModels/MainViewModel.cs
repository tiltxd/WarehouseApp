using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;
using WarehouseApp.Services;
using WarehouseApp.Views;

namespace WarehouseApp.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _dbService;
        private ObservableCollection<ProductWithSupplier> _products;
        private string _searchText;
        private int _currentPage = 1;
        private readonly int _pageSize = 10;
        private int _totalPages;
        private int _totalItems;
        private string _selectedSortField = "Article";
        private bool _sortAscending = true;

        public ObservableCollection<ProductWithSupplier> Products
        {
            get => _products;
            set { _products = value; OnPropertyChanged(); }
        }

        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); }
        }

        public int CurrentPage
        {
            get => _currentPage;
            set { _currentPage = value; OnPropertyChanged(); OnPropertyChanged(nameof(PageDisplay)); }
        }

        public int TotalPages
        {
            get => _totalPages;
            set { _totalPages = value; OnPropertyChanged(); OnPropertyChanged(nameof(PageDisplay)); }
        }

        public string PageDisplay => $"Страница {CurrentPage} из {TotalPages}";

        public string SelectedSortField
        {
            get => _selectedSortField;
            set { _selectedSortField = value; OnPropertyChanged(); LoadProductsAsync(); }
        }

        public bool SortAscending
        {
            get => _sortAscending;
            set { _sortAscending = value; OnPropertyChanged(); LoadProductsAsync(); }
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand NextPageCommand { get; }
        public ICommand PrevPageCommand { get; }
        public ICommand ExportCsvCommand { get; }

        public MainViewModel()
        {
            var connectionString = "Host=localhost;Database=WarehouseDB;Username=postgres;Password=2110";
            _dbService = new DatabaseService(connectionString);

            AddCommand = new RelayCommand(_ => OpenAddEditWindow(null));
            EditCommand = new RelayCommand(param => OpenAddEditWindow(param as ProductWithSupplier));
            DeleteCommand = new RelayCommand(async param => await DeleteProduct(param as ProductWithSupplier));
            SearchCommand = new RelayCommand(_ => LoadProductsAsync());
            NextPageCommand = new RelayCommand(_ => { if (CurrentPage < TotalPages) { CurrentPage++; LoadProductsAsync(); } });
            PrevPageCommand = new RelayCommand(_ => { if (CurrentPage > 1) { CurrentPage--; LoadProductsAsync(); } });
            ExportCsvCommand = new RelayCommand(_ => ExportToCsv());

            LoadProductsAsync();
        }

        private async void LoadProductsAsync()
        {
            try
            {
                var (items, totalCount) = await _dbService.GetProductsPageAsync(
                    CurrentPage, _pageSize, SearchText, SelectedSortField, SortAscending);
                Products = new ObservableCollection<ProductWithSupplier>(items);
                TotalItems = totalCount;
                TotalPages = (int)Math.Ceiling((double)totalCount / _pageSize);
                if (CurrentPage > TotalPages && TotalPages > 0) CurrentPage = TotalPages;
                if (TotalPages == 0) TotalPages = 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private async Task DeleteProduct(ProductWithSupplier product)
        {
            if (product == null) return;
            if (MessageBox.Show($"Удалить товар '{product.Name}'?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                await _dbService.DeleteProductAsync(product.Article);
                LoadProductsAsync();
            }
        }

        private void OpenAddEditWindow(ProductWithSupplier product)
        {
            var vm = new AddEditProductViewModel(product, _dbService);
            var window = new AddEditProductWindow { DataContext = vm, Owner = Application.Current.MainWindow };
            if (window.ShowDialog() == true)
            {
                LoadProductsAsync();
            }
        }

        private void ExportToCsv()
        {
            if (Products == null || Products.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта.");
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                DefaultExt = ".csv",
                FileName = $"Товары_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using var writer = new System.IO.StreamWriter(dialog.FileName, false, System.Text.Encoding.UTF8);
                    writer.WriteLine("Артикул;Название;Количество;Поставщик");
                    foreach (var p in Products)
                        writer.WriteLine($"{p.Article};{p.Name};{p.Quantity};{p.SupplierName}");
                    MessageBox.Show("Экспорт завершён.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка экспорта: {ex.Message}");
                }
            }
        }

        public int TotalItems
        {
            get => _totalItems;
            set { _totalItems = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}