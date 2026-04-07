using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.Models.Security;

namespace SV22T1020692.DataLayers.SQLServer
{
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        public async Task<UserAccount?> AuthenticateAsync(string userName, string password)
        {
            using var connection = GetConnection();

            var sql = @"SELECT CAST(CustomerID AS nvarchar(20)) AS UserId,
                               Email AS UserName,
                               CustomerName AS DisplayName,
                               Email,
                               N'' AS Photo,
                               N'' AS RoleNames
                        FROM Customers
                        WHERE Email = @userName
                          AND Password = @password
                          AND IsLocked = 0";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = GetConnection();

            var sql = "UPDATE Customers SET Password = @password WHERE Email = @userName";
            int rows = await connection.ExecuteAsync(sql, new { userName, password });

            return rows > 0;
        }
    }
}