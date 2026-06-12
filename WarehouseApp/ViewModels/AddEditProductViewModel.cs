using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.ViewModels
{
    public class AddEditProductViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _dbService;
        private readonly bool _isEdit;

        public Product Product { get; set; }

        private ObservableCollection<Supplier> _suppliers;
        public ObservableCollection<Supplier> Suppliers
        {
            get => _suppliers;
            set { _suppliers = value; OnPropertyChanged(); }
        }

        private Supplier _selectedSupplier;
        public Supplier SelectedSupplier
        {
            get => _selectedSupplier;
            set { _selectedSupplier = value; OnPropertyChanged(); }
        }

        private bool _isAddingNewSupplier;
        public bool IsAddingNewSupplier
        {
            get => _isAddingNewSupplier;
            set { _isAddingNewSupplier = value; OnPropertyChanged(); }
        }

        public string NewSupplierName { get; set; }
        public string NewSupplierContacts { get; set; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand AddSupplierCommand { get; }

        public AddEditProductViewModel(ProductWithSupplier existingProduct, DatabaseService dbService)
        {
            _dbService = dbService;
            _isEdit = existingProduct != null;

            Product = new Product
            {
                Article = _isEdit ? existingProduct.Article : "",
                Name = _isEdit ? existingProduct.Name : "",
                Quantity = _isEdit ? existingProduct.Quantity : 0,
                SupplierId = _isEdit ? existingProduct.SupplierId : 0
            };

            SaveCommand = new RelayCommand(async _ => await SaveAsync());
            CancelCommand = new RelayCommand(_ => CloseWindow(false));
            AddSupplierCommand = new RelayCommand(_ =>
            {
                IsAddingNewSupplier = true;
                SelectedSupplier = null;
                OnPropertyChanged(nameof(NewSupplierName));
                OnPropertyChanged(nameof(NewSupplierContacts));
            });

            Suppliers = new ObservableCollection<Supplier>();
            // Загружаем поставщиков асинхронно, но не блокируем UI
            _ = LoadSuppliersAsync();
        }

        private async Task LoadSuppliersAsync()
        {
            try
            {
                var list = await _dbService.GetAllSuppliersAsync();
                Suppliers.Clear();
                foreach (var sup in list)
                    Suppliers.Add(sup);

                if (_isEdit && Product.SupplierId > 0)
                    SelectedSupplier = Suppliers.FirstOrDefault(s => s.Id == Product.SupplierId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить список поставщиков: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task SaveAsync()
        {
            try
            {
                // Валидация
                if (string.IsNullOrWhiteSpace(Product.Article))
                {
                    MessageBox.Show("Артикул товара не может быть пустым.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (string.IsNullOrWhiteSpace(Product.Name))
                {
                    MessageBox.Show("Название товара не может быть пустым.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (Product.Quantity < 0)
                {
                    MessageBox.Show("Количество не может быть отрицательным.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int finalSupplierId;

                // Логика связанной таблицы (поставщик)
                if (IsAddingNewSupplier && !string.IsNullOrWhiteSpace(NewSupplierName))
                {
                    // Ищем существующего поставщика с таким именем
                    var existing = await _dbService.FindSupplierByNameAsync(NewSupplierName);
                    if (existing != null)
                    {
                        finalSupplierId = existing.Id;
                        MessageBox.Show($"Поставщик '{NewSupplierName}' уже существует. Будет использован существующий.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        finalSupplierId = await _dbService.AddSupplierAsync(NewSupplierName, NewSupplierContacts);
                    }
                }
                else if (SelectedSupplier != null)
                {
                    finalSupplierId = SelectedSupplier.Id;
                }
                else
                {
                    MessageBox.Show("Необходимо выбрать поставщика или добавить нового.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Product.SupplierId = finalSupplierId;

                // Сохраняем товар
                if (_isEdit)
                    await _dbService.UpdateProductAsync(Product);
                else
                    await _dbService.AddProductAsync(Product);

                // Закрываем окно с положительным результатом
                CloseWindow(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CloseWindow(bool result)
        {
            foreach (var window in Application.Current.Windows)
                if (window is Views.AddEditProductWindow w && w.DataContext == this)
                {
                    w.DialogResult = result;
                    w.Close();
                    break;
                }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}