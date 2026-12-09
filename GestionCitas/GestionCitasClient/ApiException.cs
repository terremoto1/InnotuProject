using System.Net;

namespace GestionCitasClient;

/// <summary>Error devuelto por la API. Message ya está en español y es apto para mostrar al usuario.</summary>
public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApiException(HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}
