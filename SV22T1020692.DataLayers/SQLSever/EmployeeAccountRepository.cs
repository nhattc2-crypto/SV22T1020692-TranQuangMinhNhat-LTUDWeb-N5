using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.Models.Security;

namespace SV22T1020692.DataLayers.SQLServer
{
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public EmployeeAccountRepository(string connectionString)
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

            var sql = @"SELECT CAST(EmployeeID AS nvarchar(20)) AS UserId,
                               Email AS UserName,
                               FullName AS DisplayName,
                               Email,
                               ISNULL(Photo, N'') AS Photo,
                               ISNULL(RoleNames, N'') AS RoleNames
                        FROM Employees
                        WHERE Email = @userName
                          AND Password = @password
                          AND IsWorking = 1";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = GetConnection();

            var sql = "UPDATE Employees SET Password = @password WHERE Email = @userName";
            int rows = await connection.ExecuteAsync(sql, new { userName, password });

            return rows > 0;
        }
    }
}