using System;
using System.Collections.Generic;
using MySqlConnector;
using PKGKh_Apteka.Models;

namespace PKGKh_Apteka.DataAccess
{
    public class DatabaseController
    {
        private readonly string _connectionString;

        public DatabaseController(string connectionString)
        {
            _connectionString = connectionString;
        }

        public User? Authenticate(string login, string password)
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            const string sql = @"SELECT id, login, full_name, role 
                                 FROM users 
                                 WHERE login = @login AND password_hash = @password LIMIT 1;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@login", login);
            cmd.Parameters.AddWithValue("@password", password);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new User
                {
                    Id = reader.GetInt32("id"),
                    Login = reader.GetString("login"),
                    FullName = reader.GetString("full_name"),
                    Role = reader.GetString("role")
                };
            }

            return null;
        }

        public List<MedicineInfo> SearchMedicines(string searchQuery, string categoryFilter, bool onlyInStock)
        {
            var result = new List<MedicineInfo>();
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            string sql = @"SELECT m.id, m.article, m.trade_name, m.inn_name, c.name AS category_name,
                                  m.dosage_form, m.manufacturer, m.price, m.stock_quantity,
                                  m.requires_prescription, m.expiry_date
                           FROM medicines m
                           JOIN categories c ON m.category_id = c.id
                           WHERE (m.trade_name LIKE @query OR m.inn_name LIKE @query OR m.article LIKE @query)";

            if (!string.IsNullOrWhiteSpace(categoryFilter) && categoryFilter != "Все категории")
            {
                sql += " AND c.name = @category";
            }

            if (onlyInStock)
            {
                sql += " AND m.stock_quantity > 0";
            }

            sql += " ORDER BY m.trade_name ASC;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@query", $"%{searchQuery}%");
            if (!string.IsNullOrWhiteSpace(categoryFilter) && categoryFilter != "Все категории")
            {
                cmd.Parameters.AddWithValue("@category", categoryFilter);
            }

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new MedicineInfo
                {
                    Id = reader.GetInt32("id"),
                    Article = reader.GetString("article"),
                    TradeName = reader.GetString("trade_name"),
                    InnName = reader.GetString("inn_name"),
                    CategoryName = reader.GetString("category_name"),
                    DosageForm = reader.GetString("dosage_form"),
                    Manufacturer = reader.GetString("manufacturer"),
                    Price = reader.GetDecimal("price"),
                    StockQuantity = reader.GetInt32("stock_quantity"),
                    RequiresPrescription = reader.GetBoolean("requires_prescription"),
                    ExpiryDate = reader.GetDateTime("expiry_date")
                });
            }

            return result;
        }

        public void CreateSaleTransaction(int medicineId, int userId, int quantity, string discountType,
                                          bool withBag, decimal totalCost, string? prescriptionNumber, string receiptCode)
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();
            using var transaction = conn.BeginTransaction();

            try
            {
                const string lockSql = "SELECT stock_quantity, expiry_date FROM medicines WHERE id = @id FOR UPDATE;";
                using var lockCmd = new MySqlCommand(lockSql, conn, transaction);
                lockCmd.Parameters.AddWithValue("@id", medicineId);

                int currentStock;
                DateTime expiryDate;
                using (var reader = lockCmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        throw new ValidationException("Выбранный препарат не найден в базе данных.");
                    }
                    currentStock = reader.GetInt32("stock_quantity");
                    expiryDate = reader.GetDateTime("expiry_date");
                }

                if (expiryDate.Date <= DateTime.Today)
                {
                    throw new ValidationException("Срок годности выбранной партии истёк.");
                }

                if (currentStock < quantity)
                {
                    throw new ValidationException($"Недостаточно упаковок на складе (осталось {currentStock}).");
                }

                const string updateSql = "UPDATE medicines SET stock_quantity = stock_quantity - @qty WHERE id = @id;";
                using var updateCmd = new MySqlCommand(updateSql, conn, transaction);
                updateCmd.Parameters.AddWithValue("@qty", quantity);
                updateCmd.Parameters.AddWithValue("@id", medicineId);
                updateCmd.ExecuteNonQuery();

                const string insertSql = @"INSERT INTO sales (receipt_code, medicine_id, user_id, quantity, discount_type,
                                                              with_bag, total_cost, prescription_number, status)
                                           VALUES (@code, @medId, @userId, @qty, @discount, @bag, @total, @rx, 'Completed');";
                using var insertCmd = new MySqlCommand(insertSql, conn, transaction);
                insertCmd.Parameters.AddWithValue("@code", receiptCode);
                insertCmd.Parameters.AddWithValue("@medId", medicineId);
                insertCmd.Parameters.AddWithValue("@userId", userId);
                insertCmd.Parameters.AddWithValue("@qty", quantity);
                insertCmd.Parameters.AddWithValue("@discount", discountType);
                insertCmd.Parameters.AddWithValue("@bag", withBag ? 1 : 0);
                insertCmd.Parameters.AddWithValue("@total", totalCost);
                insertCmd.Parameters.AddWithValue("@rx", (object?)prescriptionNumber ?? DBNull.Value);
                insertCmd.ExecuteNonQuery();

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
