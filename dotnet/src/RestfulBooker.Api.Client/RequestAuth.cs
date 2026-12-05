using System.Net.Http.Headers;
using System.Text;

namespace RestfulBooker.Api.Client;

/// <summary>How a write request proves who it is. The API accepts a token cookie or Basic auth.</summary>
public abstract record RequestAuth
{
    public static RequestAuth None { get; } = new NoAuthorization();

    public static RequestAuth Token(string token) => new TokenAuthorization(token);

    public static RequestAuth Basic(string username, string password) => new BasicAuthorization(username, password);

    internal abstract void Apply(HttpRequestMessage request);

    private sealed record NoAuthorization : RequestAuth
    {
        internal override void Apply(HttpRequestMessage request) { }

        public override string ToString() => "no auth";
    }

    private sealed record TokenAuthorization(string Value) : RequestAuth
    {
        internal override void Apply(HttpRequestMessage request) =>
            request.Headers.Add("Cookie", $"token={Value}");

        public override string ToString() => "token cookie";
    }

    private sealed record BasicAuthorization(string Username, string Password) : RequestAuth
    {
        internal override void Apply(HttpRequestMessage request) =>
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Username}:{Password}")));

        public override string ToString() => "basic auth";
    }
}
