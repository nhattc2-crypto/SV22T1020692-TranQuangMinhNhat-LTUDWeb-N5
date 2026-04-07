using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.Models.Common;
using SV22T1020692.Models.HR;
using System.Data;

namespace SV22T1020692.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực thi các thao tác dữ liệu trên bảng Employees
    /// sử dụng SQL Server và thư viện Dapper
    /// </summary>
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến CSDL
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối SQL Server</param>
        public EmployeeRepository(string connectionString)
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
        /// Truy vấn danh sách nhân viên có phân trang và tìm kiếm
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả danh sách nhân viên</returns>
        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = OpenConnection();

            string searchValue = $"%{input.SearchValue}%";

            string countSql = @"
                SELECT COUNT(*)
                FROM Employees
                WHERE FullName LIKE @SearchValue
                   OR Phone LIKE @SearchValue
                   OR Email LIKE @SearchValue
            ";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql,
                new { SearchValue = searchValue });

            string dataSql = @"
                SELECT EmployeeID, FullName, BirthDate, Address,
                       Phone, Email, Photo, IsWorking
                FROM Employees
                WHERE FullName LIKE @SearchValue
                   OR Phone LIKE @SearchValue
                   OR Email LIKE @SearchValue
                ORDER BY FullName
                OFFSET @Offset ROWS
                FETCH NEXT @PageSize ROWS ONLY
            ";

            var data = await connection.QueryAsync<Employee>(dataSql,
                new
                {
                    SearchValue = searchValue,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });

            return new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data.ToList()
            };
        }

        /// <summary>
        /// Lấy thông tin một nhân viên theo mã
        /// </summary>
        /// <param name="id">Mã nhân viên</param>
        /// <returns>Thông tin nhân viên hoặc null nếu không tồn tại</returns>
        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = OpenConnection();

            string sql = @"
                SELECT EmployeeID, FullName, BirthDate, Address,
                       Phone, Email, Photo, IsWorking
                FROM Employees
                WHERE EmployeeID = @id
            ";

            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { id });
        }

        /// <summary>
        /// Thêm mới một nhân viên
        /// </summary>
        /// <param name="data">Thông tin nhân viên</param>
        /// <returns>Mã EmployeeID vừa được tạo</returns>
        public async Task<int> AddAsync(Employee data)
        {
            using var connection = OpenConnection();

            string sql = @"
                INSERT INTO Employees(FullName, BirthDate, Address,
                                      Phone, Email, Photo, IsWorking)
                VALUES (@FullName, @BirthDate, @Address,
                        @Phone, @Email, @Photo, @IsWorking);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
            ";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin nhân viên
        /// </summary>
        /// <param name="data">Thông tin cần cập nhật</param>
        /// <returns>true nếu cập nhật thành công</returns>
        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = OpenConnection();

            string sql = @"
                UPDATE Employees
                SET FullName = @FullName,
                    BirthDate = @BirthDate,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    Photo = @Photo,
                    IsWorking = @IsWorking
                WHERE EmployeeID = @EmployeeID
            ";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }

        /// <summary>
        /// Xóa nhân viên theo mã
        /// </summary>
        /// <param name="id">Mã nhân viên</param>
        /// <returns>true nếu xóa thành công</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = OpenConnection();

            string sql = @"DELETE FROM Employees WHERE EmployeeID = @id";

            int rows = await connection.ExecuteAsync(sql, new { id });

            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra nhân viên có được sử dụng trong bảng Orders hay không
        /// </summary>
        /// <param name="id">Mã nhân viên</param>
        /// <returns>true nếu đang được sử dụng</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = OpenConnection();

            string sql = @"
                SELECT COUNT(*)
                FROM Orders
                WHERE EmployeeID = @id
            ";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { id });

            return count > 0;
        }

        /// <summary>
        /// Kiểm tra email của nhân viên có hợp lệ hay không (không trùng)
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// id = 0: kiểm tra email cho nhân viên mới  
        /// id <> 0: kiểm tra email khi cập nhật nhân viên
        /// </param>
        /// <returns>true nếu email hợp lệ</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = OpenConnection();

            string sql;

            if (id == 0)
            {
                sql = @"SELECT COUNT(*) FROM Employees WHERE Email = @email";
                int count = await connection.ExecuteScalarAsync<int>(sql, new { email });
                return count == 0;
            }
            else
            {
                sql = @"SELECT COUNT(*) 
                        FROM Employees 
                        WHERE Email = @email AND EmployeeID <> @id";

                int count = await connection.ExecuteScalarAsync<int>(sql, new { email, id });
                return count == 0;
            }
        }
    }
}