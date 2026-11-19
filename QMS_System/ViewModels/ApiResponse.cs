namespace QMS_System.ViewModels
{
    public class ApiResponse<T>
    {
        public int Status { get; set; }
        public string Message { get; set; } = default!;
        public T? Data { get; set; }

        public static ApiResponse<T> Ok(T? data, string message = "Thành công", int status = StatusCodes.Status200OK)
            => new() { Status = status, Message = message, Data = data };

        public static ApiResponse<T> Error(int status, string message)
            => new() { Status = status, Message = message };
    }
}
