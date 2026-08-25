using System.Net;

namespace APIGeneradoresLiverpool.Wrapper
{
    public class ResponseWrapper<T>
    {
        public T Data { get; set; }
        public HttpStatusCode Code { get; set; }
        public string Message { get; set; }
    }
}
