using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.Models.Common;
using SV22T1020692.Models.Partner;
using System.Data;

namespace SV22T1020692.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực thi các thao tác dữ liệu trên bảng Customers
    /// sử dụng SQL Server và thư viện Dapper
    /// </summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến CSDL
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối SQL Server</param>
        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Mở kết nối đến SQL Server
        /// </summary>
        private IDbConnection OpenConnection()
        {
            return new SqlConnection(_connectionString);
        }

        /// <summary>
        /// Truy vấn danh sách khách hàng có phân trang và tìm kiếm
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả danh sách khách hàng</returns>
        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = OpenConnection();

            string searchValue = $"%{input.SearchValue}%";

            string countSql = @"
                SELECT COUNT(*)
                FROM Customers
                WHERE CustomerName LIKE @SearchValue
                   OR ContactName LIKE @SearchValue
                   OR Phone LIKE @SearchValue
                   OR Email LIKE @SearchValue
            ";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql,
                new { SearchValue = searchValue });

            string dataSql = @"
                SELECT CustomerID, CustomerName, ContactName, Province,
                       Address, Phone, Email, IsLocked
                FROM Customers
                WHERE CustomerName LIKE @SearchValue
                   OR ContactName LIKE @SearchValue
                   OR Phone LIKE @SearchValue
                   OR Email LIKE @SearchValue
                ORDER BY CustomerName
                OFFSET @Offset ROWS
                FETCH NEXT @PageSize ROWS ONLY
            ";

            var data = await connection.QueryAsync<Customer>(dataSql,
                new
                {
                    SearchValue = searchValue,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });

            return new PagedResult<Customer>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data.ToList()
            };
        }

        /// <summary>
        /// Lấy thông tin khách hàng theo mã
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>Thông tin khách hàng hoặc null nếu không tồn tại</returns>
        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = OpenConnection();

            string sql = @"
                SELECT CustomerID, CustomerName, ContactName, Province,
                       Address, Phone, Email, IsLocked
                FROM Customers
                WHERE CustomerID = @id
            ";

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
        }

        /// <summary>
        /// Thêm mới khách hàng
        /// </summary>
        /// <param name="data">Thông tin khách hàng</param>
        /// <returns>Mã CustomerID vừa tạo</returns>
        public async Task<int> AddAsync(Customer data)
        {
            using var connection = OpenConnection();

            string sql = @"
                INSERT INTO Customers(CustomerName, ContactName, Province,
                                      Address, Phone, Email, IsLocked)
                VALUES (@CustomerName, @ContactName, @Province,
                        @Address, @Phone, @Email, @IsLocked);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
            ";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng
        /// </summary>
        /// <param name="data">Thông tin khách hàng cần cập nhật</param>
        /// <returns>true nếu cập nhật thành công</returns>
        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = OpenConnection();

            string sql = @"
                UPDATE Customers
                SET CustomerName = @CustomerName,
                    ContactName = @ContactName,
                    Province = @Province,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    IsLocked = @IsLocked
                WHERE CustomerID = @CustomerID
            ";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }

        /// <summary>
        /// Xóa khách hàng theo mã
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>true nếu xóa thành công</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = OpenConnection();

            string sql = @"DELETE FROM Customers WHERE CustomerID = @id";

            int rows = await connection.ExecuteAsync(sql, new { id });

            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra khách hàng có đang được sử dụng trong bảng Orders hay không
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>true nếu đang được sử dụng</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = OpenConnection();

            string sql = @"
                SELECT COUNT(*)
                FROM Orders
                WHERE CustomerID = @id
            ";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { id });

            return count > 0;
        }

        /// <summary>
        /// Kiểm tra email có hợp lệ hay không (không trùng với khách hàng khác)
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// id = 0: kiểm tra email cho khách hàng mới  
        /// id <> 0: kiểm tra email khi cập nhật khách hàng
        /// </param>
        /// <returns>true nếu email hợp lệ</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = OpenConnection();

            string sql;

            if (id == 0)
            {
                sql = @"SELECT COUNT(*) FROM Customers WHERE Email = @email";
                int count = await connection.ExecuteScalarAsync<int>(sql, new { email });
                return count == 0;
            }
            else
            {
                sql = @"SELECT COUNT(*) 
                        FROM Customers 
                        WHERE Email = @email AND CustomerID <> @id";

                int count = await connection.ExecuteScalarAsync<int>(sql, new { email, id });
                return count == 0;
            }
        }

        public int Add(Customer data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var sql = @"
        INSERT INTO Customers(CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
        VALUES(@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @Password, 0)";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@CustomerName", data.CustomerName);
                    command.Parameters.AddWithValue("@ContactName", data.ContactName);
                    command.Parameters.AddWithValue("@Province", data.Province ?? "");
                    command.Parameters.AddWithValue("@Address", data.Address ?? "");
                    command.Parameters.AddWithValue("@Phone", data.Phone ?? "");
                    command.Parameters.AddWithValue("@Email", data.Email);
                    command.Parameters.AddWithValue("@Password", data.Password);

                    return command.ExecuteNonQuery();
                }
            }
        }



        public Customer? GetByEmail(string email)
        {
            Customer? data = null;

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var sql = @"SELECT * FROM Customers WHERE Email = @email";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@email", email);

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            data = new Customer()
                            {
                                CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                CustomerName = reader["CustomerName"].ToString() ?? "",
                                ContactName = reader["ContactName"].ToString() ?? "",
                                Province = reader["Province"]?.ToString(),
                                Address = reader["Address"]?.ToString(),
                                Phone = reader["Phone"]?.ToString(),
                                Email = reader["Email"].ToString() ?? "",
                                Password = reader["Password"].ToString() ?? "",
                                IsLocked = Convert.ToBoolean(reader["IsLocked"])
                            };
                        }
                    }
                }
            }

            return data;
        }

        public Customer? Authorize(string email, string password)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var sql = @"
        SELECT * FROM Customers
        WHERE Email = @email AND Password = @password";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@email", email);
                    command.Parameters.AddWithValue("@password", password);

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Customer()
                            {
                                CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                CustomerName = reader["CustomerName"].ToString() ?? "",
                                Email = reader["Email"].ToString() ?? "",
                                Password = reader["Password"].ToString() ?? ""
                            };
                        }
                    }
                }
            }
            return null;
        }


        public Customer? GetById(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var sql = "SELECT * FROM Customers WHERE CustomerID = @id";

                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@id", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Customer()
                            {
                                CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                CustomerName = reader["CustomerName"].ToString() ?? "",
                                ContactName = reader["ContactName"].ToString() ?? "",
                                Email = reader["Email"].ToString() ?? "",
                                Phone = reader["Phone"].ToString() ?? "",
                                Address = reader["Address"].ToString() ?? "",
                                Province = reader["Province"].ToString()
                            };
                        }
                    }
                }
            }
            return null;
        }






        public int Update(Customer data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var sql = @"
                            UPDATE Customers
                            SET CustomerName=@CustomerName,
                                ContactName=@ContactName,
                                Phone=@Phone,
                                Address=@Address,
                                Province=@Province
                            WHERE CustomerID=@CustomerID";

                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", data.CustomerID);
                    cmd.Parameters.AddWithValue("@CustomerName", data.CustomerName);
                    cmd.Parameters.AddWithValue("@ContactName", data.ContactName);
                    cmd.Parameters.AddWithValue("@Phone", data.Phone ?? "");
                    cmd.Parameters.AddWithValue("@Address", data.Address ?? "");
                    cmd.Parameters.AddWithValue("@Province", data.Province ?? "");

                    return cmd.ExecuteNonQuery();
                }
            }
        }




        public int ChangePassword(int id, string newPassword)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var sql = "UPDATE Customers SET Password = @Password WHERE CustomerID = @id";

                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@Password", newPassword);
                    cmd.Parameters.AddWithValue("@id", id);

                    return cmd.ExecuteNonQuery();
                }
            }
        }










    }


}