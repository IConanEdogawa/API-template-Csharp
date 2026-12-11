namespace App.Domain.Entities.Models
{
    public class ResponseModel
    {
        public string Message { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public bool IsSuccess { get; set; }
    }
}
