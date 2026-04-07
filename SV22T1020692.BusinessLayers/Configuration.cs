
namespace SV22T1020692.BusinessLayers
    // lớp lưu giữ các thông tin cấu hình sử dụng trong BusinessLayer
{
    public static class Configuration
    {
        private static  string _connectionString = "";
        public static void Initialize( string connectionString)
        {
            _connectionString = connectionString;
        }
        // lấy chuỗi tham số kết nối đến CSDL
        public static string ConnectionString => _connectionString;
    }
}
