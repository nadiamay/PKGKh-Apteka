using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PKGKh_Apteka.DataAccess;
using PKGKh_Apteka.Models;
using PKGKh_Apteka.Services;

namespace PKGKh_Apteka
{
    public partial class MainWindow : Window
    {
        private readonly DatabaseController _db;
        private readonly PharmacyService _pharmacyService;
        private User? _currentUser;

        public MainWindow()
        {
            InitializeComponent();
            _db = new DatabaseController("Server=localhost;Database=apteka_db;Uid=root;Pwd=root;");
            _pharmacyService = new PharmacyService();
        }
        private void OnLoginClick(object? sender, RoutedEventArgs e)
        {
            try
            {
                string login = LoginBox.Text?.Trim() ?? string.Empty;
                string password = PasswordBox.Text ?? string.Empty;

                var user = _db.Authenticate(login, password);
                if (user == null)
                {
                    UserStatusText.Text = "Неверный логин или пароль!";
                    return;
                }

                _currentUser = user;
                string roleRu = user.IsManager ? "Заведующий (Админ)" : "Фармацевт";
                UserStatusText.Text = $"{roleRu}: {user.FullName}";
                ManagerTab.IsVisible = user.IsManager;
            }
            catch (Exception ex)
            {
                UserStatusText.Text = $"Ошибка БД: {ex.Message}";
            }
        }

        private void OnSearchClick(object? sender, RoutedEventArgs e)
        {
            try
            {
                string query = SearchBox.Text ?? string.Empty;
                string category = (CategoryBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Все категории";
                bool onlyInStock = InStockCheck.IsChecked ?? true;
                MedicinesGrid.ItemsSource = _db.SearchMedicines(query, category, onlyInStock);
            }
            catch (Exception ex)
            {
                TotalCostText.Text = $"Ошибка БД: {ex.Message}";
            }
        }

        private void OnSellClick(object? sender, RoutedEventArgs e)
        {
            if (MedicinesGrid.SelectedItem is not MedicineInfo selectedMedicine)
            {
                TotalCostText.Text = "Выберите препарат в таблице!";
                return;
            }

            int quantity = (int)(QuantityInput.Value ?? 1);
            string discountType = (DiscountBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "None";
            bool withBag = BagCheck.IsChecked ?? false;
            string? prescriptionNumber = PrescriptionBox.Text;

            try
            {
                _pharmacyService.ValidateSaleRules(selectedMedicine, quantity, prescriptionNumber);
                decimal totalCost = _pharmacyService.CalculateTotalCost(selectedMedicine.Price, quantity, discountType, withBag);
                string receiptCode = _pharmacyService.GenerateReceiptCode();

                _db.CreateSaleTransaction(selectedMedicine.Id, _currentUser?.Id ?? 1, quantity, discountType, withBag, totalCost, prescriptionNumber, receiptCode);
                File.WriteAllText($"Receipt_{receiptCode}.txt", $"КАССОВЫЙ ЧЕК {receiptCode}\nПрепарат: {selectedMedicine.TradeName}\nКоличество: {quantity} уп.\nИтого: {totalCost:F2} руб.\nДата: {DateTime.Now}");
                TotalCostText.Text = $"Чек {receiptCode}: {totalCost:F2} ₽";
                OnSearchClick(null, new RoutedEventArgs());
            }
            catch (ValidationException ex)
            {
                TotalCostText.Text = ex.Message;
            }
            catch (Exception ex)
            {
                TotalCostText.Text = $"Ошибка: {ex.Message}";
            }
        }
    }
}
