using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.Models.Common;
using SV22T1020692.Models.Sales;

namespace SV22T1020692.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các chức năng xử lý dữ liệu cho đơn hàng sử dụng SQL Server và Dapper
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối cơ sở dữ liệu
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối SQL Server</param>
        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Bổ sung đơn hàng mới
        /// </summary>
        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                INSERT INTO Orders(CustomerID,OrderTime,DeliveryProvince,DeliveryAddress,
                                   EmployeeID,AcceptTime,ShipperID,ShippedTime,FinishedTime,Status)
                VALUES(@CustomerID,@OrderTime,@DeliveryProvince,@DeliveryAddress,
                       @EmployeeID,@AcceptTime,@ShipperID,@ShippedTime,@FinishedTime,@Status);
                SELECT SCOPE_IDENTITY();";

            var result = await connection.ExecuteScalarAsync<decimal>(sql, data);
            return (int)result;
        }

        /// <summary>
        /// Cập nhật thông tin đơn hàng
        /// </summary>
        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                UPDATE Orders
                SET CustomerID=@CustomerID,
                    DeliveryProvince=@DeliveryProvince,
                    DeliveryAddress=@DeliveryAddress,
                    EmployeeID=@EmployeeID,
                    AcceptTime=@AcceptTime,
                    ShipperID=@ShipperID,
                    ShippedTime=@ShippedTime,
                    FinishedTime=@FinishedTime,
                    Status=@Status
                WHERE OrderID=@OrderID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
            DELETE FROM OrderDetails WHERE OrderID = @orderID;
            DELETE FROM Orders WHERE OrderID = @orderID;
        ";

            int rows = await connection.ExecuteAsync(sql, new { orderID });
            return rows > 0;
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một đơn hàng
        /// </summary>
        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                SELECT o.*,
                       e.FullName AS EmployeeName,
                       c.CustomerName,
                       c.ContactName AS CustomerContactName,
                       c.Email AS CustomerEmail,
                       c.Phone AS CustomerPhone,
                       c.Address AS CustomerAddress,
                       s.ShipperName,
                       s.Phone AS ShipperPhone
                FROM Orders o
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE o.OrderID = @orderID";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách đơn hàng có phân trang
        /// </summary>
        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var parameters = new
            {
                input.SearchValue,
                input.Status,
                input.DateFrom,
                input.DateTo,
                input.PageSize,
                input.Offset,
                input.CustomerID
            };

            string sqlCount = @"
                SELECT COUNT(*)
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                WHERE (@SearchValue='' OR c.CustomerName LIKE '%' + @SearchValue + '%')
                AND (@Status=0 OR o.Status=@Status)
                AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                AND (@DateTo IS NULL OR o.OrderTime <= @DateTo)
                AND (@CustomerID IS NULL OR o.CustomerID = @CustomerID)";

            string sqlData = @"
                SELECT o.*,
                       e.FullName AS EmployeeName,
                       c.CustomerName,
                       c.ContactName AS CustomerContactName,
                       c.Email AS CustomerEmail,
                       c.Phone AS CustomerPhone,
                       c.Address AS CustomerAddress,
                       s.ShipperName,
                       s.Phone AS ShipperPhone,

                ISNULL((
                SELECT SUM(d.Quantity * d.SalePrice)
                FROM OrderDetails d
                WHERE d.OrderID = o.OrderID
                ), 0) AS TotalPrice



                FROM Orders o
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE (@SearchValue='' OR c.CustomerName LIKE '%' + @SearchValue + '%')
                AND (@Status=0 OR o.Status=@Status)
                AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                AND (@DateTo IS NULL OR o.OrderTime <= @DateTo)
                AND (@CustomerID IS NULL OR o.CustomerID = @CustomerID)
                ORDER BY o.OrderTime DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

            var data = (await connection.QueryAsync<OrderViewInfo>(sqlData, parameters)).ToList();

            return new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        /// <summary>
        /// Lấy danh sách mặt hàng trong đơn hàng
        /// </summary>
        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                SELECT d.*, p.ProductName, p.Unit, p.Photo
                FROM OrderDetails d
                JOIN Products p ON d.ProductID = p.ProductID
                WHERE d.OrderID=@orderID";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID });

            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một mặt hàng trong đơn hàng
        /// </summary>
        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                SELECT d.*, p.ProductName, p.Unit, p.Photo
                FROM OrderDetails d
                JOIN Products p ON d.ProductID = p.ProductID
                WHERE d.OrderID=@orderID AND d.ProductID=@productID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(
                sql, new { orderID, productID });
        }

        /// <summary>
        /// Thêm mặt hàng vào đơn hàng
        /// </summary>
        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                INSERT INTO OrderDetails(OrderID,ProductID,Quantity,SalePrice)
                VALUES(@OrderID,@ProductID,@Quantity,@SalePrice)";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }

        /// <summary>
        /// Cập nhật số lượng và giá bán của mặt hàng trong đơn hàng
        /// </summary>
        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                UPDATE OrderDetails
                SET Quantity=@Quantity,
                    SalePrice=@SalePrice
                WHERE OrderID=@OrderID AND ProductID=@ProductID";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }

        /// <summary>
        /// Xóa mặt hàng khỏi đơn hàng
        /// </summary>
        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM OrderDetails 
                           WHERE OrderID=@orderID AND ProductID=@productID";

            int rows = await connection.ExecuteAsync(sql, new { orderID, productID });

            return rows > 0;
        }
    }
}