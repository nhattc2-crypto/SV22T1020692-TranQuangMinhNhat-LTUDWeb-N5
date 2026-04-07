using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.Models.DataDictionary;

namespace SV22T1020692.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu liên quan đến tỉnh/thành trên SQL Server
    /// </summary>
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        /// <summary>
        /// Lấy toàn bộ danh sách tỉnh/thành sắp xếp theo tên
        /// </summary>
        public async Task<List<Province>> ListAsync()
        {
            using var connection = GetConnection();
            await connection.OpenAsync(); // 🔥 bắt buộc thêm

            var sql = "SELECT ProvinceName FROM Provinces ORDER BY ProvinceName";
            var data = await connection.QueryAsync<Province>(sql);
            return data.ToList();
        }
    }
}