namespace Cozinema.Api.Http;

internal static class Writes
{
    /// <summary>False only for the methods that never change anything.</summary>
    public static bool Is(HttpRequest request) =>
        !HttpMethods.IsGet(request.Method)
        && !HttpMethods.IsHead(request.Method)
        && !HttpMethods.IsOptions(request.Method);
}
