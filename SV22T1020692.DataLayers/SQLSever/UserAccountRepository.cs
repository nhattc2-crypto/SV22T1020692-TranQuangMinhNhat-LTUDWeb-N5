using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.Models.Security;

namespace SV22T1020692.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các chức năng xử lý dữ liệu liên quan đến tài khoản người dùng
    /// sử dụng SQL Server và thư viện Dapper
    /// </summary>
    public class UserAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối cơ sở dữ liệu
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối SQL Server</param>
        public UserAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Kiểm tra thông tin đăng nhập của người dùng
        /// </summary>
        /// <param name="userName">Tên đăng nhập</param>
        /// <param name="password">Mật khẩu</param>
        /// <returns>
        /// Trả về thông tin tài khoản nếu đăng nhập hợp lệ, ngược lại trả về null
        /// </returns>
        public async Task<UserAccount?> AuthenticateAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                        SELECT 
                            EmployeeID AS UserId,
                            Email AS UserName,
                            FullName AS DisplayName,
                            Email,
                            Photo,
                            'admin, sales' AS RoleNames
                        FROM Employees
                        WHERE Email = @userName 
                          AND Password = @password";

            var data = await connection.QueryFirstOrDefaultAsync<UserAccount>(
                sql,
                new
                {
                    userName,
                    password
                });

            return data;
        }

        /// <summary>
        /// Đổi mật khẩu của tài khoản người dùng
        /// </summary>
        /// <param name="userName">Tên đăng nhập</param>
        /// <param name="password">Mật khẩu mới</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                        UPDATE Employees
                        SET Password = @password
                        WHERE Email = @userName";

            int rows = await connection.ExecuteAsync(
                sql,
                new
                {
                    userName,
                    password
                });

            return rows > 0;
        }
    }
}