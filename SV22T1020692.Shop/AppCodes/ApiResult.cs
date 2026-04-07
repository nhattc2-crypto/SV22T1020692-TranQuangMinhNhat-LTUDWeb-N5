namespace SV22T1020692.Shop

{
    /// <summary>
    /// Biểu diễn dữ liệu trả về của các API
    /// </summary>
    public class ApiResult
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="code"></param>
        /// <param name="message"></param>
        public ApiResult(int code, string message = "")
        {
            Code = Code;
            Message = Message;
        }

        /// <summary>
        /// Mã kết quả trả về (quy ước 0 tức là lỗi hoặc không thành công)
        /// </summary>
        public int Code { get; set; }
        /// <summary>
        /// Thông báo lỗi(nếu có)
        /// </summary>
        public string Message { get; set; } = "";
    }
}
