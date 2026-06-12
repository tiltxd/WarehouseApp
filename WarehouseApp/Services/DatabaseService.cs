using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(string connectionString)
        {
            _connectionString = connectionString;
        }

        private async Task<NpgsqlConnection> GetConnectionAsync()
        {
            var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            return conn;
        }

        // Получение страницы товаров с поиском, сортировкой и пагинацией
        public async Task<(List<ProductWithSupplier> Items, int TotalCount)> GetProductsPageAsync(
            int pageNumber, int pageSize, string searchTerm = null, string sortBy = null, bool ascending = true)
        {
            var result = new List<ProductWithSupplier>();
            int totalCount = 0;

            using var conn = await GetConnectionAsync();

            string whereClause = "";
            if (!string.IsNullOrWhiteSpace(searchTerm))
                whereClause = "WHERE p.Article ILIKE @search OR p.Name ILIKE @search OR s.Name ILIKE @search";

            string orderByField = sortBy?.ToLower() switch
            {
                "article" => "p.Article",
                "name" => "p.Name",
                "quantity" => "p.Quantity",
                "supplier" => "s.Name",
                _ => "p.Article"
            };
            string sortDirection = ascending ? "ASC" : "DESC";

            string sql = $@"
                SELECT COUNT(*) OVER() as TotalCount,
                       p.Article, p.Name, p.Quantity, p.SupplierId,
                       s.Name AS SupplierName
                FROM Products p
                INNER JOIN Suppliers s ON p.SupplierId = s.Id
                {whereClause}
                ORDER BY {orderByField} {sortDirection}
                OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@offset", (pageNumber - 1) * pageSize);
            cmd.Parameters.AddWithValue("@pageSize", pageSize);
            if (!string.IsNullOrWhiteSpace(searchTerm))
                cmd.Parameters.AddWithValue("@search", $"%{searchTerm}%");

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                totalCount = reader.GetInt32(reader.GetOrdinal("TotalCount"));
                result.Add(new ProductWithSupplier
                {
                    Article = reader.GetString(reader.GetOrdinal("Article")),
                    Name = reader.GetString(reader.GetOrdinal("Name")),
                    Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
                    SupplierId = reader.GetInt32(reader.GetOrdinal("SupplierId")),
                    SupplierName = reader.GetString(reader.GetOrdinal("SupplierName"))
                });
            }
            return (result, totalCount);
        }

        // Получить всех поставщиков для выпадающего списка
        public async Task<List<Supplier>> GetAllSuppliersAsync()
        {
            var suppliers = new List<Supplier>();
            using var conn = await GetConnectionAsync();
            const string sql = "SELECT Id, Name, Contacts FROM Suppliers ORDER BY Name";
            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                suppliers.Add(new Supplier
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Contacts = reader.IsDBNull(2) ? null : reader.GetString(2)
                });
            }
            return suppliers;
        }

        // Найти поставщика по точному имени (предотвращение дублей)
        public async Task<Supplier> FindSupplierByNameAsync(string name)
        {
            using var conn = await GetConnectionAsync();
            const string sql = "SELECT Id, Name, Contacts FROM Suppliers WHERE Name = @name";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@name", name);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new Supplier
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Contacts = reader.IsDBNull(2) ? null : reader.GetString(2)
                };
            }
            return null;
        }

        // Добавить нового поставщика, вернуть его Id
        public async Task<int> AddSupplierAsync(string name, string contacts)
        {
            using var conn = await GetConnectionAsync();
            const string sql = "INSERT INTO Suppliers (Name, Contacts) VALUES (@name, @contacts) RETURNING Id";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@contacts", (object)contacts ?? DBNull.Value);
            return (int)await cmd.ExecuteScalarAsync();
        }

        // Добавить товар
        public async Task AddProductAsync(Product product)
        {
            using var conn = await GetConnectionAsync();
            const string sql = "INSERT INTO Products (Article, Name, Quantity, SupplierId) VALUES (@article, @name, @quantity, @supplierId)";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@article", product.Article);
            cmd.Parameters.AddWithValue("@name", product.Name);
            cmd.Parameters.AddWithValue("@quantity", product.Quantity);
            cmd.Parameters.AddWithValue("@supplierId", product.SupplierId);
            await cmd.ExecuteNonQueryAsync();
        }

        // Обновить товар
        public async Task UpdateProductAsync(Product product)
        {
            using var conn = await GetConnectionAsync();
            const string sql = "UPDATE Products SET Name = @name, Quantity = @quantity, SupplierId = @supplierId WHERE Article = @article";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@name", product.Name);
            cmd.Parameters.AddWithValue("@quantity", product.Quantity);
            cmd.Parameters.AddWithValue("@supplierId", product.SupplierId);
            cmd.Parameters.AddWithValue("@article", product.Article);
            await cmd.ExecuteNonQueryAsync();
        }

        // Удалить товар
        public async Task DeleteProductAsync(string article)
        {
            using var conn = await GetConnectionAsync();
            const string sql = "DELETE FROM Products WHERE Article = @article";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@article", article);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}