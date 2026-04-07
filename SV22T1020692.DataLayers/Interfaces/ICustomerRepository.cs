using SV22T1020692.Models.Partner;

namespace SV22T1020692.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu trên Customer
    /// </summary>
    public interface ICustomerRepository : IGenericRepository<Customer>
    {
        /// <summary>
        /// Kiểm tra xem một địa chỉ email có hợp lệ hay không?
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// Nếu id = 0: Kiểm tra email của khách hàng mới.
        /// Nếu id <> 0: Kiểm tra email đối với khách hàng đã tồn tại
        /// </param>
        /// <returns></returns>
        Task<bool> ValidateEmailAsync(string email, int id = 0);

        int Add(Customer data); // đăng ký
        Customer? GetByEmail(string email); // check trùng
        Customer? Authorize(string email, string password);

        Customer? GetById(int id);
        int Update(Customer data);
        int ChangePassword(int id, string newPass);
    }
}
